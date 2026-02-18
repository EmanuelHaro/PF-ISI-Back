using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using InfoTrack.Infraestructura.Persistence;
using InfoTrack.Infraestructura.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Testcontainers.MsSql;
using Xunit;

namespace InfoTrack.Presentacion.Tests;

public sealed class ApiFixture : IAsyncLifetime
{
    private readonly MsSqlContainer _db = new MsSqlBuilder()
        .WithImage("mcr.microsoft.com/mssql/server:2022-latest")
        .WithPassword(TestCredentials.SqlSaPassword)
        .Build();

    public WebApplicationFactory<Program> Factory { get; private set; } = default!;

    public HttpClient CreateClient() => Factory.CreateClient();

    public async Task InitializeAsync()
    {
        await _db.StartAsync();

        Factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureAppConfiguration((_, cfg) =>
                {
                    cfg.AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        ["ConnectionStrings:InfoTrackConnection"] = _db.GetConnectionString() + ";TrustServerCertificate=True;Encrypt=False;",
                        ["JwtConfig:key"] = TestCredentials.JwtSecretKey,
                        ["Database:RunMigrationsOnStartup"] = "true",
                        ["SeedAdmin:Enabled"] = "true",
                        ["SeedAdmin:Username"] = TestCredentials.AdminUser,
                        ["SeedAdmin:Password"] = TestCredentials.AdminPassword,
                        ["ASPNETCORE_ENVIRONMENT"] = "Development",
                    });
                });
            });

        // Force app startup so Program.cs runs migrations and seeds admin user.
        using var client = Factory.CreateClient();
        _ = await client.GetAsync("/");

        await EnsureLookupTablesAsync();
    }

    public async Task DisposeAsync()
    {
        Factory?.Dispose();
        await _db.DisposeAsync();
    }

    public async Task ResetDomainDataAsync()
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DBInfotrackContext>();

        // Keep lookup tables (EstadoTurno/Tramite) and admin user; clear mutable domain data.
        await db.Notificaciones.ExecuteDeleteAsync();
        await db.FilasVirtuales.ExecuteDeleteAsync();
        await db.Turnos.ExecuteDeleteAsync();
    }

    public int TramiteId { get; private set; }

    private async Task EnsureLookupTablesAsync()
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DBInfotrackContext>();

        // EstadoTurno lookup
        if (!await db.EstadoTurnos.AnyAsync())
        {
            // IdEstadoTurno is an IDENTITY column; we need stable IDs 1..4 to match enum semantics.
            await db.Database.ExecuteSqlRawAsync(@"
                SET IDENTITY_INSERT [EstadoTurno] ON;
                INSERT INTO [EstadoTurno] ([IdEstadoTurno], [Descripcion]) VALUES (1, N'Pendiente');
                INSERT INTO [EstadoTurno] ([IdEstadoTurno], [Descripcion]) VALUES (2, N'Atendiendo');
                INSERT INTO [EstadoTurno] ([IdEstadoTurno], [Descripcion]) VALUES (3, N'Atendido');
                INSERT INTO [EstadoTurno] ([IdEstadoTurno], [Descripcion]) VALUES (4, N'Cancelado');
                SET IDENTITY_INSERT [EstadoTurno] OFF;
            ");
        }

        // Tramite lookup: keep one stable Tramite for tests.
        var tramite = await db.Tramites.FirstOrDefaultAsync(t => t.Descripcion == "Consulta general");
        if (tramite is null)
        {
            tramite = new TramiteDTO { Descripcion = "Consulta general" };
            db.Tramites.Add(tramite);
            await db.SaveChangesAsync();
        }

        TramiteId = tramite.IdTramite;
    }

    public async Task<string?> GetTurnoTelefonoAsync(int idTurno)
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DBInfotrackContext>();
        return await db.Turnos.Where(t => t.IdTurno == idTurno).Select(t => t.Telefono).FirstOrDefaultAsync();
    }

    public static async Task<string> LoginAndGetTokenAsync(HttpClient client, string user, string password)
    {
        var payload = JsonSerializer.Serialize(new { User = user, Password = password });
        using var resp = await client.PostAsync("/api/Autenticacion/LogIn", new StringContent(payload, Encoding.UTF8, "application/json"));
        resp.EnsureSuccessStatusCode();

        var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
        return doc.RootElement.GetProperty("token").GetString()!;
    }

    public static void SetBearer(HttpClient client, string token)
    {
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }
}
