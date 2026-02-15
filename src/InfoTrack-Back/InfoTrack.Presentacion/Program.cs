using InfoTrack.Dominio.Models;
using Microsoft.EntityFrameworkCore;
using InfoTrack.Utilities;

using InfoTrack.Infraestructura.Contrato;
using InfoTrack.Infraestructura.Servicio;
using InfoTrack.Aplicacion.Contrato;
using InfoTrack.Aplicacion.Servicio;

using InfoTrack.Services.Contrato; //quedo nombre anterior pero anda
using InfoTrack.Services.Servicio;
using InfoTrack.Presentacion.Seed;

//Tokens
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;





var builder = WebApplication.CreateBuilder(args);

var secretKey = builder.Configuration.GetValue<string>("JwtConfig:key") ?? "dev-super-secret-key-change-me-please-change-this-key";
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


//builder.Services.AddAuthorization();

//builder.Services.AddMvc();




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
builder.Services.AddTransient(typeof(ICrudRepositorio<>), typeof(CrudRepositorio<>));



builder.Services.AddAutoMapper(typeof(AutoMapperProfiles));

builder.Services.AddDbContext<DBInfotrackContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("InfoTrackConnection")));



builder.Services.AddCors(opciones =>
{
    opciones.AddPolicy("nuevaPolitica", app =>
    {
        app.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod();
    });
});





var app = builder.Build();

using (var serviceScope = app.Services.CreateScope()) //DESCOMENTAR PARA HACER MIGRACIONES
{
    var services = serviceScope.ServiceProvider;
    var context = services.GetRequiredService<DBInfotrackContext>();
    context.Database.Migrate();

    DbSeeder.SeedAdminUser(context, builder.Configuration, app.Environment);
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthentication();
app.UseAuthorization();

app.UseCors("nuevaPolitica");

app.MapGet("/", () => Results.Redirect("/swagger"));

app.MapControllers();

app.Run();

public partial class Program { }
