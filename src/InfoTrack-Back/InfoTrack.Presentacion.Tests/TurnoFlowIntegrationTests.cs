using System.Net;
using System.Text;
using System.Text.Json;
using Xunit;

namespace InfoTrack.Presentacion.Tests;

[Trait("Category", "Integration")]
public class TurnoFlowIntegrationTests : IClassFixture<ApiFixture>
{
    private readonly ApiFixture _fx;
    private sealed record TurnoCreado(int IdTurno, string PublicToken);

    public TurnoFlowIntegrationTests(ApiFixture fx)
    {
        _fx = fx;
    }

    private static async Task<TurnoCreado> CreateTurnoAsync(HttpClient client, double legajo, int idTramite, string? deviceId = null)
    {
        var body = JsonSerializer.Serialize(new
        {
            Legajo = legajo,
            IdTramite = idTramite,
            DeviceId = deviceId ?? $"test-device-{Guid.NewGuid():N}",
        });
        using var resp = await client.PostAsync("/api/Fila/AgregarTurnoAFila", new StringContent(body, Encoding.UTF8, "application/json"));
        resp.EnsureSuccessStatusCode();

        var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
        var idTurno = doc.RootElement.GetProperty("idTurno").GetInt32();
        var publicToken = doc.RootElement.GetProperty("publicToken").GetString()!;
        return new TurnoCreado(idTurno, publicToken);
    }

    [Fact]
    public async Task CreateTurno_AddsToFila_AndShowsAsPending()
    {
        await _fx.ResetDomainDataAsync();
        using var client = _fx.CreateClient();

        var turnoCreado = await CreateTurnoAsync(client, legajo: 123, idTramite: _fx.TramiteId);
        Assert.True(turnoCreado.IdTurno > 0);
        Assert.False(string.IsNullOrWhiteSpace(turnoCreado.PublicToken));

        var token = await ApiFixture.LoginAndGetTokenAsync(client, TestCredentials.AdminUser, TestCredentials.AdminPassword);
        ApiFixture.SetBearer(client, token);

        // Fila requires auth.
        using var filaResp = await client.GetAsync("/api/Fila/ObtenerFila");
        filaResp.EnsureSuccessStatusCode();
        var filaJson = await filaResp.Content.ReadAsStringAsync();
        Assert.Contains($"\"idTurno\":{turnoCreado.IdTurno}", filaJson);

        // Turno endpoints are public.
        using var pend = await client.GetAsync("/api/Turno/ObtenerTurnosPendientes");
        pend.EnsureSuccessStatusCode();
        var pendJson = await pend.Content.ReadAsStringAsync();
        Assert.Contains($"\"idTurno\":{turnoCreado.IdTurno}", pendJson);

        using var prox = await client.GetAsync("/api/Turno/ObtenerProximoTurno");
        prox.EnsureSuccessStatusCode();
        var proxJson = await prox.Content.ReadAsStringAsync();
        Assert.Contains($"\"idTurno\":{turnoCreado.IdTurno}", proxJson);
    }

    [Fact]
    public async Task AtenderAndFinalizar_ChangesEstado_AndRemovesFromFila()
    {
        await _fx.ResetDomainDataAsync();
        using var client = _fx.CreateClient();

        var turnoCreado = await CreateTurnoAsync(client, legajo: 456, idTramite: _fx.TramiteId);

        var token = await ApiFixture.LoginAndGetTokenAsync(client, TestCredentials.AdminUser, TestCredentials.AdminPassword);
        ApiFixture.SetBearer(client, token);

        using (var atender = await client.PutAsync($"/api/Fila/{turnoCreado.IdTurno}/atender", content: null))
        {
            atender.EnsureSuccessStatusCode();
        }

        // Public endpoint: state should be 2 (Atendiendo).
        using (var estado = await client.GetAsync($"/api/Fila/ObtenerEstadoTurno?idTurno={turnoCreado.IdTurno}"))
        {
            estado.EnsureSuccessStatusCode();
            var value = int.Parse(await estado.Content.ReadAsStringAsync());
            Assert.Equal(2, value);
        }

        using (var fin = await client.PutAsync("/api/Fila/finalizarAtencion", content: null))
        {
            fin.EnsureSuccessStatusCode();
        }

        using (var estado2 = await client.GetAsync($"/api/Fila/ObtenerEstadoTurno?idTurno={turnoCreado.IdTurno}"))
        {
            estado2.EnsureSuccessStatusCode();
            var value = int.Parse(await estado2.Content.ReadAsStringAsync());
            Assert.Equal(3, value);
        }

        using (var filaResp = await client.GetAsync("/api/Fila/ObtenerFila"))
        {
            filaResp.EnsureSuccessStatusCode();
            var filaJson = await filaResp.Content.ReadAsStringAsync();
            Assert.DoesNotContain($"\"idTurno\":{turnoCreado.IdTurno}", filaJson);
        }
    }

    [Fact]
    public async Task CancelarTurno_ChangesEstado_AndRemovesFromFila()
    {
        await _fx.ResetDomainDataAsync();
        using var client = _fx.CreateClient();

        var turnoCreado = await CreateTurnoAsync(client, legajo: 789, idTramite: _fx.TramiteId);

        var cancelBody = JsonSerializer.Serialize(new { PublicToken = turnoCreado.PublicToken });
        using (var cancel = await client.PutAsync("/api/Fila/cancelar-por-token", new StringContent(cancelBody, Encoding.UTF8, "application/json")))
        {
            cancel.EnsureSuccessStatusCode();
        }

        var token = await ApiFixture.LoginAndGetTokenAsync(client, TestCredentials.AdminUser, TestCredentials.AdminPassword);
        ApiFixture.SetBearer(client, token);
        using (var estado = await client.GetAsync($"/api/Fila/ObtenerEstadoTurno?idTurno={turnoCreado.IdTurno}"))
        {
            estado.EnsureSuccessStatusCode();
            var value = int.Parse(await estado.Content.ReadAsStringAsync());
            Assert.Equal(4, value);
        }

        using (var filaResp = await client.GetAsync("/api/Fila/ObtenerFila"))
        {
            filaResp.EnsureSuccessStatusCode();
            var filaJson = await filaResp.Content.ReadAsStringAsync();
            Assert.DoesNotContain($"\"idTurno\":{turnoCreado.IdTurno}", filaJson);
        }
    }

    [Fact]
    public async Task CantidadPersonasAdelante_WorksForSecondTurno()
    {
        await _fx.ResetDomainDataAsync();
        using var client = _fx.CreateClient();

        _ = await CreateTurnoAsync(client, legajo: 111, idTramite: _fx.TramiteId);
        await Task.Delay(25);
        var turno2 = await CreateTurnoAsync(client, legajo: 222, idTramite: _fx.TramiteId);

        using var resp = await client.GetAsync($"/api/Fila/ObtenerCantidadDePersonasAdelantePorToken?publicToken={turno2.PublicToken}");
        resp.EnsureSuccessStatusCode();
        var value = int.Parse(await resp.Content.ReadAsStringAsync());
        Assert.Equal(1, value);
    }

    [Fact]
    public async Task RegistrarTelefono_NormalizesAndPersists()
    {
        await _fx.ResetDomainDataAsync();
        using var client = _fx.CreateClient();

        var turnoCreado = await CreateTurnoAsync(client, legajo: 333, idTramite: _fx.TramiteId);

        var body = JsonSerializer.Serialize(new { PublicToken = turnoCreado.PublicToken, Telefono = "3816790844" });
        using var resp = await client.PutAsync("/api/Fila/RegistrarTelefono", new StringContent(body, Encoding.UTF8, "application/json"));
        resp.EnsureSuccessStatusCode();

        var stored = await _fx.GetTurnoTelefonoAsync(turnoCreado.IdTurno);
        Assert.Equal("5493816790844", stored);
    }

    [Fact]
    public async Task ObtenerTurnoById_ReturnsUtcTimestampWithOffset()
    {
        await _fx.ResetDomainDataAsync();
        using var client = _fx.CreateClient();

        var turnoCreado = await CreateTurnoAsync(client, legajo: 444, idTramite: _fx.TramiteId);

        using var resp = await client.GetAsync($"/api/Turno/ObtenerTurnoActivo?publicToken={turnoCreado.PublicToken}");
        resp.EnsureSuccessStatusCode();

        var body = await resp.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(body);
        var fechaRaw = doc.RootElement.GetProperty("fechaDeCreacion").GetString();

        Assert.False(string.IsNullOrWhiteSpace(fechaRaw));
        Assert.True(DateTimeOffset.TryParse(fechaRaw, out var fecha));
        Assert.Equal(TimeSpan.Zero, fecha.Offset);
    }
}
