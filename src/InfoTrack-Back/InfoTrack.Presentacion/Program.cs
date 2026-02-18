using Microsoft.EntityFrameworkCore;
using InfoTrack.Utilities;

using InfoTrack.Aplicacion.Contrato;
using InfoTrack.Infraestructura.Persistence;
using InfoTrack.Infraestructura.Servicio;
using InfoTrack.Aplicacion.Servicio;

using InfoTrack.Services.Contrato;
using InfoTrack.Services.Servicio;
using InfoTrack.Presentacion.Seed;
using InfoTrack.Presentacion.Services;

//Tokens
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;


var builder = WebApplication.CreateBuilder(args);

var secretKey = builder.Configuration.GetValue<string>("JwtConfig:key");
if (string.IsNullOrWhiteSpace(secretKey))
{
    if (builder.Environment.IsDevelopment())
    {
        secretKey = "dev-super-secret-key-change-me-please-change-this-key";
    }
    else
    {
        throw new InvalidOperationException("Missing required configuration: JwtConfig:key");
    }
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
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(keyBytes),
        ValidateIssuer = false,
        ValidateAudience = false,
    };
});

// Add services to the container.
builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();


builder.Services.AddScoped<ITramiteServicio, TramiteServicio>();
builder.Services.AddScoped<IEstadoTurnoServicio, EstadoTurnoServicio>();
builder.Services.AddScoped<IUsuarioServicio, UsuarioServicio>();
builder.Services.AddScoped<ITurnoServicio, TurnoServicio>();
builder.Services.AddScoped<IFilaServicio, FilaServicio>();
builder.Services.AddScoped<IJwtService,JwtService>();
builder.Services.AddHttpClient<IWhatsAppServicio, WhatsAppMetaServicio>();

builder.Services.AddScoped<ITurnoRepository, TurnoRepository>();
builder.Services.AddScoped<IFilaRepository, FilaRepository>();
builder.Services.AddScoped<ITramiteRepository, TramiteRepository>();
builder.Services.AddScoped<IEstadoTurnoRepository, EstadoTurnoRepository>();
builder.Services.AddScoped<IUsuarioRepository, UsuarioRepository>();

builder.Services.AddDbContext<DBInfotrackContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("InfoTrackConnection"),
        sql => sql.MigrationsAssembly("InfoTrack.Infraestructura")));

// --- CONFIGURACIÓN DE CORS INTELIGENTE ---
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
            app.WithOrigins("http://46.225.0.252", "http://46.225.0.252:19006")
               .AllowAnyHeader()
               .AllowAnyMethod();
        }
    });
});

var app = builder.Build();

using (var serviceScope = app.Services.CreateScope()) //DESCOMENTAR PARA HACER MIGRACIONES
{
    var services = serviceScope.ServiceProvider;
    var context = services.GetRequiredService<DBInfotrackContext>();
    DatabaseBootstrap.EnsureSqlServerDatabaseExists(builder.Configuration.GetConnectionString("InfoTrackConnection"));
    context.Database.Migrate();

    DbSeeder.SeedAdminUser(context, builder.Configuration, app.Environment);
}

// Configure the HTTP request pipeline.
app.UseCors("nuevaPolitica");

app.UseSwagger();
app.UseSwaggerUI();

app.UseAuthentication();
app.UseAuthorization();
// Health endpoint used by CI smoke checks and platform probes.
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.MapGet("/", () => Results.Redirect("/swagger"));

app.MapControllers();

app.Run();

public partial class Program { }
