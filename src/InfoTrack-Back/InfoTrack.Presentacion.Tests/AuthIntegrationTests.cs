using System.Net;
using System.Text;
using System.Text.Json;
using Xunit;

namespace InfoTrack.Presentacion.Tests;

[Trait("Category", "Integration")]
public class AuthIntegrationTests : IClassFixture<ApiFixture>
{
    private readonly ApiFixture _fx;

    public AuthIntegrationTests(ApiFixture fx)
    {
        _fx = fx;
    }

    [Fact]
    public async Task Login_ReturnsJwtToken()
    {
        using var client = _fx.CreateClient();
        var token = await ApiFixture.LoginAndGetTokenAsync(client, TestCredentials.AdminUser, TestCredentials.AdminPassword);
        Assert.False(string.IsNullOrWhiteSpace(token));
    }

    [Fact]
    public async Task ValidateToken_ReturnsValidTrue()
    {
        using var client = _fx.CreateClient();
        var token = await ApiFixture.LoginAndGetTokenAsync(client, TestCredentials.AdminUser, TestCredentials.AdminPassword);

        using var resp = await client.PostAsync(
            "/api/Autenticacion/ValidarToken",
            new StringContent(JsonSerializer.Serialize(token), Encoding.UTF8, "application/json")
        );
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);

        var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
        Assert.True(doc.RootElement.GetProperty("valid").GetBoolean());
    }

    [Fact]
    public async Task ProtectedEndpoint_RejectsMissingToken()
    {
        using var client = _fx.CreateClient();
        var resp = await client.GetAsync("/api/Fila/ObtenerFila");
        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
    }

    [Fact]
    public async Task ProtectedEndpoint_AllowsBearerToken()
    {
        using var client = _fx.CreateClient();
        var token = await ApiFixture.LoginAndGetTokenAsync(client, TestCredentials.AdminUser, TestCredentials.AdminPassword);
        ApiFixture.SetBearer(client, token);

        var resp = await client.GetAsync("/api/Fila/ObtenerFila");
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
    }
}
