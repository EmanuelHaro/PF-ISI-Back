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


app.MapGet("/api/mock-siu/alumnos/{legajo}", (string legajo) =>
{
    var baseDeDatosMock = new[]
    {
        // --- INGENIERÍA EN SISTEMAS (K) ---
        new {
            legajo = "32150",
            persona = new { nombres = "Juan Ignacio", apellidos = "Pérez", email = "jperez@alumnos.utn.edu.ar" },
            carrera = new { codigo = "ISI", nombre = "Ingeniería en Sistemas de Información" },
            estado = new { regularidad = "Regular", anio_ingreso = 2023 },
            inscripciones_activas = new[] {
                new { materia = "Análisis Matemático I", comision = "1K2" },
                new { materia = "Álgebra y Geometría Analítica", comision = "1K2" },
                new { materia = "Sistemas y Organizaciones", comision = "1K2" }, // Mayoría: 1K2 (3)
                new { materia = "Física I", comision = "1K3" },
                new { materia = "Ingeniería y Sociedad", comision = "1K3" }
            }
        },
        new {
            legajo = "35822",
            persona = new { nombres = "María Laura", apellidos = "Gómez", email = "mgomez@alumnos.utn.edu.ar" },
            carrera = new { codigo = "ISI", nombre = "Ingeniería en Sistemas de Información" },
            estado = new { regularidad = "Regular", anio_ingreso = 2022 },
            inscripciones_activas = new[] {
                new { materia = "Análisis Matemático II", comision = "2K1" },
                new { materia = "Sintaxis y Semántica", comision = "2K1" },
                new { materia = "Paradigmas de Programación", comision = "2K1" },
                new { materia = "Sistemas Operativos", comision = "2K1" }, // Mayoría: 2K1 (4)
                new { materia = "Física II", comision = "2K4" }
            }
        },
        new {
            legajo = "48201",
            persona = new { nombres = "Carlos", apellidos = "Ruiz", email = "cruiz@alumnos.utn.edu.ar" },
            carrera = new { codigo = "ISI", nombre = "Ingeniería en Sistemas de Información" },
            estado = new { regularidad = "Regular", anio_ingreso = 2021 },
            inscripciones_activas = new[] {
                new { materia = "Diseño de Sistemas", comision = "3K3" },
                new { materia = "Gestión de Datos", comision = "3K3" },
                new { materia = "Matemática Superior", comision = "3K3" }, // Mayoría: 3K3 (3)
                new { materia = "Economía", comision = "3K1" },
                new { materia = "Redes de Información", comision = "4K1" }
            }
        },
        new {
            legajo = "51300",
            persona = new { nombres = "Sofía", apellidos = "Díaz", email = "sdiaz@alumnos.utn.edu.ar" },
            carrera = new { codigo = "ISI", nombre = "Ingeniería en Sistemas de Información" },
            estado = new { regularidad = "Regular", anio_ingreso = 2019 },
            inscripciones_activas = new[] {
                new { materia = "Ingeniería de Software", comision = "4K2" },
                new { materia = "Legislación", comision = "4K2" },
                new { materia = "Teoría de Control", comision = "4K2" }, // Mayoría: 4K2 (3)
                new { materia = "Proyecto Final", comision = "5K1" },
                new { materia = "Inteligencia Artificial", comision = "5K1" }
            }
        },
        new { 
            legajo = "33440",
            persona = new { nombres = "Lucas", apellidos = "Benítez", email = "lbenitez@alumnos.utn.edu.ar" },
            carrera = new { codigo = "ISI", nombre = "Ingeniería en Sistemas de Información" },
            estado = new { regularidad = "Regular", anio_ingreso = 2024 },
            inscripciones_activas = new[] {
                new { materia = "Algoritmos", comision = "1K1" },
                new { materia = "Arquitectura", comision = "1K1" },
                new { materia = "Sistemas", comision = "1K1" }
            }
        },
        new { 
            legajo = "55120",
            persona = new { nombres = "Julieta", apellidos = "Sánchez", email = "jsanchez@alumnos.utn.edu.ar" },
            carrera = new { codigo = "ISI", nombre = "Ingeniería en Sistemas de Información" },
            estado = new { regularidad = "Regular", anio_ingreso = 2020 },
            inscripciones_activas = new[] {
                new { materia = "Simulación", comision = "4K4" },
                new { materia = "Investigación Operativa", comision = "4K4" },
                new { materia = "Comunicaciones", comision = "4K4" }
            }
        },
        new {
            legajo = "33500",
            persona = new { nombres = "Franco", apellidos = "Sosa", email = "fsosa@alumnos.utn.edu.ar" },
            carrera = new { codigo = "ISI", nombre = "Ingeniería en Sistemas de Información" },
            estado = new { regularidad = "Regular", anio_ingreso = 2024 },
            inscripciones_activas = new[] {
                new { materia = "Algoritmos y Estructuras de Datos", comision = "1K1" },
                new { materia = "Arquitectura de Computadores", comision = "1K1" },
                new { materia = "Sistemas y Organizaciones", comision = "1K1" }
            }
        },
        new {
            legajo = "33600",
            persona = new { nombres = "Camila", apellidos = "Vera", email = "cvera@alumnos.utn.edu.ar" },
            carrera = new { codigo = "ISI", nombre = "Ingeniería en Sistemas de Información" },
            estado = new { regularidad = "Regular", anio_ingreso = 2024 },
            inscripciones_activas = new[] {
                new { materia = "Análisis Matemático I", comision = "1K1" },
                new { materia = "Álgebra y Geometría Analítica", comision = "1K1" },
                new { materia = "Ingeniería y Sociedad", comision = "1K1" }
            }
        },

        new {
            legajo = "52432",
            persona = new { nombres = "Lucas Dante", apellidos = "Depetris", email = "lucasdepetris@alumnos.utn.edu.ar" },
            carrera = new { codigo = "ISI", nombre = "Ingeniería en Sistemas de Información" },
            estado = new { regularidad = "Regular", anio_ingreso = 2024 },
            inscripciones_activas = new[] {
                new { materia = "Proyecto Final", comision = "5K1" },
                new { materia = "Inteligencia Artificial", comision = "5K1" },
                new { materia = "Sistemas de Gestión", comision = "5K1" }
            }
        },

        new {
            legajo = "48223",
            persona = new { nombres = "Daniela", apellidos = "Diaz", email = "danidiaz@alumnos.utn.edu.ar" },
            carrera = new { codigo = "ISI", nombre = "Ingeniería en Sistemas de Información" },
            estado = new { regularidad = "Regular", anio_ingreso = 2024 },
            inscripciones_activas = new[] {
                new { materia = "Proyecto Final", comision = "5K1" },
                new { materia = "Inteligencia Artificial", comision = "5K1" },
                new { materia = "Sistemas de Gestión", comision = "5K1" }
            }
        },

        new {
            legajo = "50439",
            persona = new { nombres = "Emanuel", apellidos = "Haro", email = "emanuelharo@alumnos.utn.edu.ar" },
            carrera = new { codigo = "ISI", nombre = "Ingeniería en Sistemas de Información" },
            estado = new { regularidad = "Regular", anio_ingreso = 2024 },
            inscripciones_activas = new[] {
                new { materia = "Proyecto Final", comision = "5K1" },
                new { materia = "Inteligencia Artificial", comision = "5K1" },
                new { materia = "Sistemas de Gestión", comision = "5K1" }
            }
        },

        new {
            legajo = "50067",
            persona = new { nombres = "Maribel", apellidos = "Masucci", email = "emanuelharo@alumnos.utn.edu.ar" },
            carrera = new { codigo = "ISI", nombre = "Ingeniería en Sistemas de Información" },
            estado = new { regularidad = "Regular", anio_ingreso = 2024 },
            inscripciones_activas = new[] {
                new { materia = "Proyecto Final", comision = "5K1" },
                new { materia = "Inteligencia Artificial", comision = "5K1" },
                new { materia = "Sistemas de Gestión", comision = "5K1" }
            }
        },

        new {
            legajo = "17271",
            persona = new { nombres = "Victor Fabian", apellidos = "Cobos", email = "fabiancobos@alumnos.utn.edu.ar" },
            carrera = new { codigo = "ISI", nombre = "Ingeniería en Sistemas de Información" },
            estado = new { regularidad = "Regular", anio_ingreso = 2024 },
            inscripciones_activas = new[] {
                new { materia = "Proyecto Final", comision = "5K1" },
                new { materia = "Inteligencia Artificial", comision = "5K1" },
                new { materia = "Sistemas de Gestión", comision = "5K1" }
            }
        },


        // --- INGENIERÍA ELÉCTRICA (Q) ---
        new {
            legajo = "39055",
            persona = new { nombres = "Martín", apellidos = "López", email = "mlopez@alumnos.utn.edu.ar" },
            carrera = new { codigo = "IE", nombre = "Ingeniería Eléctrica" },
            estado = new { regularidad = "Regular", anio_ingreso = 2024 },
            inscripciones_activas = new[] {
                new { materia = "Análisis Matemático I", comision = "1Q1" },
                new { materia = "Álgebra", comision = "1Q1" },
                new { materia = "Física I", comision = "1Q1" }, // Mayoría: 1Q1 (3)
                new { materia = "Química", comision = "1Q2" },
                new { materia = "Fundamentos de Informática", comision = "1Q2" }
            }
        },
        new {
            legajo = "44810",
            persona = new { nombres = "Lucía", apellidos = "Fernández", email = "lfernandez@alumnos.utn.edu.ar" },
            carrera = new { codigo = "IE", nombre = "Ingeniería Eléctrica" },
            estado = new { regularidad = "Regular", anio_ingreso = 2021 },
            inscripciones_activas = new[] {
                new { materia = "Electrotecnia I", comision = "3Q2" },
                new { materia = "Máquinas Eléctricas I", comision = "3Q2" },
                new { materia = "Termodinámica", comision = "3Q2" },
                new { materia = "Mecánica", comision = "3Q2" }, // Mayoría: 3Q2 (4)
                new { materia = "Cálculo Numérico", comision = "2Q1" }
            }
        },
        new {
            legajo = "50105",
            persona = new { nombres = "Diego", apellidos = "Herrera", email = "dherrera@alumnos.utn.edu.ar" },
            carrera = new { codigo = "IE", nombre = "Ingeniería Eléctrica" },
            estado = new { regularidad = "Regular", anio_ingreso = 2020 },
            inscripciones_activas = new[] {
                new { materia = "Sistemas de Potencia", comision = "4Q1" },
                new { materia = "Electrónica de Potencia", comision = "4Q1" },
                new { materia = "Protecciones Eléctricas", comision = "4Q1" }, // Mayoría: 4Q1 (3)
                new { materia = "Economía", comision = "4Q2" },
                new { materia = "Organización Industrial", comision = "4Q2" }
            }
        },
        new { 
            legajo = "42100",
            persona = new { nombres = "Facundo", apellidos = "Ortega", email = "fortega@alumnos.utn.edu.ar" },
            carrera = new { codigo = "IE", nombre = "Ingeniería Eléctrica" },
            estado = new { regularidad = "Regular", anio_ingreso = 2022 },
            inscripciones_activas = new[] {
                new { materia = "Medidas Eléctricas", comision = "2Q2" },
                new { materia = "Electrotecnia II", comision = "2Q2" }
            }
        },
        new {
            legajo = "53210",
            persona = new { nombres = "Camila", apellidos = "Luna", email = "cluna@alumnos.utn.edu.ar" },
            carrera = new { codigo = "IE", nombre = "Ingeniería Eléctrica" },
            estado = new { regularidad = "Regular", anio_ingreso = 2018 },
            inscripciones_activas = new[] {
                new { materia = "Generación", comision = "5Q1" },
                new { materia = "Transmisión", comision = "5Q1" },
                new { materia = "Distribución", comision = "5Q1" }
            }
        },
        new { 
            legajo = "44900",
            persona = new { nombres = "Esteban", apellidos = "Quito", email = "equito@alumnos.utn.edu.ar" },
            carrera = new { codigo = "IE", nombre = "Ingeniería Eléctrica" },
            estado = new { regularidad = "Regular", anio_ingreso = 2021 },
            inscripciones_activas = new[] {
                new { materia = "Materia A", comision = "4Q1" },
                new { materia = "Materia B", comision = "4Q1" },
                new { materia = "Materia C", comision = "3Q1" },
                new { materia = "Materia D", comision = "3Q1" },
                new { materia = "Materia E", comision = "2Q1" }
            }
        },

        // --- INGENIERÍA MECÁNICA (S) ---
        new {
            legajo = "35600",
            persona = new { nombres = "Ana", apellidos = "Martínez", email = "amartinez@alumnos.utn.edu.ar" },
            carrera = new { codigo = "IM", nombre = "Ingeniería Mecánica" },
            estado = new { regularidad = "Regular", anio_ingreso = 2023 },
            inscripciones_activas = new[] {
                new { materia = "Análisis Matemático II", comision = "2S1" },
                new { materia = "Física II", comision = "2S1" },
                new { materia = "Estabilidad I", comision = "2S1" }, // Mayoría: 2S1 (3)
                new { materia = "Materiales Metálicos", comision = "2S2" },
                new { materia = "Diseño Mecánico", comision = "2S2" }
            }
        },
        new {
            legajo = "47450",
            persona = new { nombres = "Pedro", apellidos = "Castro", email = "pcastro@alumnos.utn.edu.ar" },
            carrera = new { codigo = "IM", nombre = "Ingeniería Mecánica" },
            estado = new { regularidad = "Regular", anio_ingreso = 2022 },
            inscripciones_activas = new[] {
                new { materia = "Mecanismos", comision = "3S3" },
                new { materia = "Termodinámica", comision = "3S3" },
                new { materia = "Mecánica de los Fluidos", comision = "3S3" },
                new { materia = "Elementos de Máquinas", comision = "3S3" }, // Mayoría: 3S3 (4)
                new { materia = "Electrotecnia", comision = "3S1" }
            }
        },
        new {
            legajo = "51380",
            persona = new { nombres = "Valentina", apellidos = "Ríos", email = "vrios@alumnos.utn.edu.ar" },
            carrera = new { codigo = "IM", nombre = "Ingeniería Mecánica" },
            estado = new { regularidad = "Regular", anio_ingreso = 2019 },
            inscripciones_activas = new[] {
                new { materia = "Mantenimiento", comision = "5S1" },
                new { materia = "Instalaciones Industriales", comision = "5S1" },
                new { materia = "Proyecto Final", comision = "5S1" }, // Mayoría: 5S1 (3)
                new { materia = "Máquinas Térmicas", comision = "4S2" },
                new { materia = "Tecnología del Calor", comision = "4S2" }
            }
        },
        new { 
            legajo = "31002",
            persona = new { nombres = "Rodrigo", apellidos = "Sosa", email = "rsosa@alumnos.utn.edu.ar" },
            carrera = new { codigo = "IM", nombre = "Ingeniería Mecánica" },
            estado = new { regularidad = "Regular", anio_ingreso = 2024 },
            inscripciones_activas = new[] {
                new { materia = "Sistemas Graficos", comision = "1S2" },
                new { materia = "Ingenieria Mecanica I", comision = "1S2" }
            }
        },
        new { 
            legajo = "48990",
            persona = new { nombres = "Florencia", apellidos = "Méndez", email = "fmendez@alumnos.utn.edu.ar" },
            carrera = new { codigo = "IM", nombre = "Ingeniería Mecánica" },
            estado = new { regularidad = "Regular", anio_ingreso = 2021 },
            inscripciones_activas = new[] {
                new { materia = "Metalurgia", comision = "4S1" },
                new { materia = "Estabilidad III", comision = "4S1" }
            }
        },
        new { 
            legajo = "52400",
            persona = new { nombres = "Ignacio", apellidos = "Torres", email = "itorres@alumnos.utn.edu.ar" },
            carrera = new { codigo = "IM", nombre = "Ingeniería Mecánica" },
            estado = new { regularidad = "Regular", anio_ingreso = 2020 },
            inscripciones_activas = new[] {
                new { materia = "Automotores", comision = "5S2" },
                new { materia = "Aire Acondicionado", comision = "5S2" }
            }
        },
        new { 
            legajo = "41550",
            persona = new { nombres = "Bautista", apellidos = "García", email = "bgarcia@alumnos.utn.edu.ar" },
            carrera = new { codigo = "IM", nombre = "Ingeniería Mecánica" },
            estado = new { regularidad = "Regular", anio_ingreso = 2022 },
            inscripciones_activas = new[] {
                new { materia = "Ensayo de Materiales", comision = "3S2" },
                new { materia = "Metrologia", comision = "3S2" }
            }
        },
        new {
            legajo = "44111",
            persona = new { nombres = "Damián", apellidos = "Salas", email = "dsalas@alumnos.utn.edu.ar" },
            carrera = new { codigo = "ISI", nombre = "Ingeniería en Sistemas de Información" },
            estado = new { regularidad = "Regular", anio_ingreso = 2021 },
            inscripciones_activas = new[] {
                new { materia = "Materia 1", comision = "4K1" },
                new { materia = "Materia 2", comision = "3K2" }
            }
        }

    };

    var alumno = baseDeDatosMock.FirstOrDefault(a => a.legajo == legajo);

    if (alumno == null)
    {
        return Results.NotFound(new { mensaje = "Legajo no encontrado en el sistema académico." });
    }

    return Results.Content(
        System.Text.Json.JsonSerializer.Serialize(alumno),
        "application/json; charset=utf-8"
    );
});


app.MapControllers();
app.Run();

public partial class Program { }
