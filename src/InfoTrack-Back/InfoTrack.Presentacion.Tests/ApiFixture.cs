using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Testcontainers.MsSql;
using Xunit;
using Xunit.Sdk;

namespace InfoTrack.Presentacion.Tests;

public sealed class ApiFixture : IAsyncLifetime
{
    private readonly MsSqlContainer _db = new MsSqlBuilder()
        .WithImage("mcr.microsoft.com/mssql/server:2022-latest")
        .WithPassword("ChangeThis_123!")
        .Build();

    public WebApplicationFactory<Program> Factory { get; private set; } = default!;

    public HttpClient CreateClient() => Factory.CreateClient();

    public async Task InitializeAsync()
    {
        if (string.Equals(Environment.GetEnvironmentVariable("SKIP_DOCKER_TESTS"), "true", StringComparison.OrdinalIgnoreCase))
        {
            throw new SkipException("Skipping Docker-backed integration tests (SKIP_DOCKER_TESTS=true).");
        }

        await _db.StartAsync();

        Factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureAppConfiguration((_, cfg) =>
                {
                    cfg.AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        ["ConnectionStrings:InfoTrackConnection"] = _db.GetConnectionString() + ";TrustServerCertificate=True;Encrypt=False;",
                        ["JwtConfig:key"] = "dev-super-secret-key-change-me-please-change-this-key",
                        ["SeedAdmin:Username"] = "admin",
                        ["SeedAdmin:Password"] = "admin123",
                        ["ASPNETCORE_ENVIRONMENT"] = "Development",
                    });
                });
            });
    }

    public async Task DisposeAsync()
    {
        Factory?.Dispose();
        await _db.DisposeAsync();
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
