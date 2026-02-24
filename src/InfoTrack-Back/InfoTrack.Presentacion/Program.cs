using Microsoft.EntityFrameworkCore;
using InfoTrack.Aplicacion.Contrato;
using InfoTrack.Infraestructura.Persistence;
using InfoTrack.Infraestructura.Servicio;
using InfoTrack.Aplicacion.Servicio;
using InfoTrack.Services.Contrato;
using InfoTrack.Services.Servicio;
using InfoTrack.Presentacion.Seed;
using InfoTrack.Presentacion.Serialization;
using InfoTrack.Presentacion.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Microsoft.AspNetCore.Http;

var builder = WebApplication.CreateBuilder(args);

var secretKey = builder.Configuration.GetValue<string>("JwtConfig:key");
if (string.IsNullOrWhiteSpace(secretKey))
{
    throw new InvalidOperationException("Missing required configuration: JwtConfig:key");
}
var keyBytes = Encoding.UTF8.GetBytes(secretKey);

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
}).AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = false;
    options.SaveToken = true;
    options.Events = new JwtBearerEvents
    {
        OnMessageReceived = context =>
        {
            if (context.HttpContext.Request.Path.StartsWithSegments("/api/Fila/stream/admin"))
            {
                var token = context.Request.Query["access_token"];
                if (!string.IsNullOrWhiteSpace(token))
                {
                    context.Token = token;
                }
            }

            return Task.CompletedTask;
        }
    };
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(keyBytes),
        ValidateIssuer = false,
        ValidateAudience = false,
    };
});

builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new UtcDateTimeJsonConverter());
    });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddScoped<ITramiteServicio, TramiteServicio>();
builder.Services.AddScoped<IEstadoTurnoServicio, EstadoTurnoServicio>();
builder.Services.AddScoped<IUsuarioServicio, UsuarioServicio>();
builder.Services.AddScoped<ITurnoServicio, TurnoServicio>();
builder.Services.AddScoped<IFilaServicio, FilaServicio>();
builder.Services.AddScoped<IJwtService, JwtService>();
builder.Services.AddHttpClient<IWhatsAppServicio, WhatsAppMetaServicio>();

builder.Services.AddScoped<ITurnoRepository, TurnoRepository>();
builder.Services.AddScoped<IFilaRepository, FilaRepository>();
builder.Services.AddScoped<ITramiteRepository, TramiteRepository>();
builder.Services.AddScoped<IEstadoTurnoRepository, EstadoTurnoRepository>();
builder.Services.AddScoped<IUsuarioRepository, UsuarioRepository>();
builder.Services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();

builder.Services.AddDbContext<DBInfotrackContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("InfoTrackConnection"),
        sql => sql.MigrationsAssembly("InfoTrack.Infraestructura")));

var corsAllowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>()?
    .Where(origin => !string.IsNullOrWhiteSpace(origin))
    .ToArray() ?? Array.Empty<string>();

builder.Services.AddCors(opciones =>
{
    opciones.AddPolicy("nuevaPolitica", app =>
    {
        if (builder.Environment.IsDevelopment())
        {
            app.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod();
        }
        else
        {
            if (corsAllowedOrigins.Length > 0)
            {
                app.WithOrigins(corsAllowedOrigins)
                   .AllowAnyHeader()
                   .AllowAnyMethod();
            }
            else
            {
                // Keep production strict by default when origins are not configured.
                app.SetIsOriginAllowed(_ => false)
                   .AllowAnyHeader()
                   .AllowAnyMethod();
            }
        }
    });
});

var app = builder.Build();

var migrateOnly = args.Any(a => string.Equals(a, "--migrate-only", StringComparison.OrdinalIgnoreCase));
var migrateOnStartup = builder.Configuration.GetValue<bool?>("Database:RunMigrationsOnStartup") ?? false;

if (migrateOnly || migrateOnStartup)
{
    using var serviceScope = app.Services.CreateScope();
    var context = serviceScope.ServiceProvider.GetRequiredService<DBInfotrackContext>();
    context.Database.Migrate();

    DbSeeder.SeedAdminUser(context, builder.Configuration);
    DbSeeder.SeedTramites(context);
    DbSeeder.SeedEstadosTurno(context);
}

if (migrateOnly)
{
    return;
}

app.UseCors("nuevaPolitica");
app.UseSwagger();
app.UseSwaggerUI();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapGet("/", () => Results.Redirect("/swagger"));

app.MapControllers();
app.Run();

public partial class Program { }
