using System.Collections.Generic;
using System.Threading.Tasks;
using InfoTrack.Aplicacion.Contrato;
using InfoTrack.Dominio.Models;
using InfoTrack.Presentacion.Controllers;
using InfoTrack.Server.Controllers;
using InfoTrack.Services.Contrato;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace InfoTrack.Presentacion.Tests;

public class ControllersUnitTests
{
    private sealed class FakeTurnoServicio : ITurnoServicio
    {
        public Task<Turno> AgregarTurno(Turno turno) => throw new System.NotImplementedException();
        public Task<Turno> ObtenerTurnoById(int idTurno) => throw new System.NotImplementedException();
        public Task<Turno> ObtenerTurnoByPublicToken(string publicToken) => throw new System.NotImplementedException();
        public Task<IEnumerable<Turno>> ObtenerTurnos() => Task.FromResult<IEnumerable<Turno>>(new List<Turno>());
        public Task<List<Turno>> ObtenerTurnosPendientesAsync() => Task.FromResult(new List<Turno>());
        public Task<int> CantidadPersonasAdelanteAsync(int idTurno) => Task.FromResult(0);
        public Task<int> CantidadPersonasAdelantePorPublicTokenAsync(string publicToken) => Task.FromResult(0);
        public Task<Turno> ObtenerProximoTurnoAsync() => Task.FromResult<Turno>(new Turno { IdTurno = 1, NombreTurno = "A01" });
    }

    private sealed class FakeTramiteServicio : ITramiteServicio
    {
        public Task<List<Tramite>> ListarTramites() =>
            Task.FromResult(new List<Tramite> { new Tramite { IdTramite = 1, Descripcion = "Consulta" } });
    }

    private sealed class FakeFilaServicio : IFilaServicio
    {
        public Task<Turno> AgregarTurnoAFila(double? legajo, int tipoDeTramite, string? deviceId, string? nombreAlumno = null, string? carreraAlumno = null, string? comisionAlumno = null) => throw new System.NotImplementedException();
        public Task<List<FilaVirtual>> ObtenerFila() => Task.FromResult(new List<FilaVirtual>());
        public Task<bool> EliminarTurnoDeFila(int IdfilaVirtual) => Task.FromResult(true);
        public Task<Turno> AtenderTurno(int idTurno) => throw new System.NotImplementedException();
        public Task<Turno?> ObtenerTurnoEnVentanilla() => Task.FromResult<Turno?>(null);
        public Task<Turno> FinalizarAtencion() => throw new System.NotImplementedException();
        public Task<Turno> CancelarTurno(int idTurno, string? motivoCancelacion = null) => throw new System.NotImplementedException();
        public Task<Turno> CancelarTurnoPorPublicToken(string publicToken, string? motivoCancelacion = null) => throw new System.NotImplementedException();
        public Task<int> CantidadPersonasAdelanteAsync(int idTurno) => Task.FromResult(0);
        public Task<int> CantidadPersonasAdelantePorPublicTokenAsync(string publicToken) => Task.FromResult(0);
        public Task<int> ObtenerEstadoTurno(int idTurno) => Task.FromResult(1);
        public Task<bool> ActualizarTelefonoTurno(int idTurno, string? telefono) => Task.FromResult(true);
        public Task<bool> ActualizarTelefonoTurnoPorPublicToken(string publicToken, string? telefono) => Task.FromResult(true);
        public Task<bool> LegajoDisponibleAsync(double legajo) => Task.FromResult(true);
    }

    private sealed class FakeJwtOk : IJwtService
    {
        public Task<AuthTokens> LogIn(Usuario request) => Task.FromResult(new AuthTokens
        {
            AccessToken = "token-123",
            RefreshToken = "refresh-123",
        });
        public Task<AuthTokens?> Refresh(string refreshToken) => Task.FromResult<AuthTokens?>(new AuthTokens
        {
            AccessToken = "token-456",
            RefreshToken = "refresh-456",
        });
        public Task<bool> Logout(string username) => Task.FromResult(true);
        public Task<bool> ValidarToken(string token) => Task.FromResult(true);
    }

    private sealed class FakeJwtFail : IJwtService
    {
        public Task<AuthTokens> LogIn(Usuario request) => throw new System.Exception("invalid credentials");
        public Task<AuthTokens?> Refresh(string refreshToken) => Task.FromResult<AuthTokens?>(null);
        public Task<bool> Logout(string username) => Task.FromResult(false);
        public Task<bool> ValidarToken(string token) => Task.FromResult(false);
    }

    [Fact]
    public async Task TurnoController_ObtenerProximoTurno_ReturnsOk()
    {
        var controller = new TurnoController(new FakeTurnoServicio(), new FakeFilaServicio());
        var result = await controller.ObtenerProximoTurno();
        Assert.IsType<OkObjectResult>(result);
    }

    [Fact]
    public async Task TramiteController_ListarTramites_ReturnsOk()
    {
        var controller = new TramiteController(new FakeTramiteServicio());
        var result = await controller.ListarTramites();
        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.NotNull(ok.Value);
    }

    [Fact]
    public async Task AutenticacionController_Login_Returns400_OnInvalidBody()
    {
        var controller = new AutenticacionController(new FakeJwtOk());
        controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };

        var res = await controller.LogIn(new Usuario { User = "", Password = "" });
        var obj = Assert.IsAssignableFrom<ObjectResult>(res);
        Assert.Equal(StatusCodes.Status400BadRequest, obj.StatusCode);
    }

    [Fact]
    public async Task AutenticacionController_Login_Returns200_OnToken()
    {
        var controller = new AutenticacionController(new FakeJwtOk());
        controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };

        var res = await controller.LogIn(new Usuario { User = TestCredentials.AdminUser, Password = TestCredentials.AdminPassword });
        var obj = Assert.IsAssignableFrom<ObjectResult>(res);
        Assert.Equal(StatusCodes.Status200OK, obj.StatusCode);
    }

    [Fact]
    public async Task AutenticacionController_Login_Returns401_OnEmptyToken()
    {
        var controller = new AutenticacionController(new FakeJwtFail());
        controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };

        var res = await controller.LogIn(new Usuario { User = TestCredentials.AdminUser, Password = "bad" });
        var obj = Assert.IsAssignableFrom<ObjectResult>(res);
        Assert.Equal(StatusCodes.Status401Unauthorized, obj.StatusCode);
    }

    [Fact]
    public async Task AutenticacionController_ValidarToken_Returns200_WhenValid()
    {
        var controller = new AutenticacionController(new FakeJwtOk());
        controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };

        var res = await controller.ValidarToken("token");
        var obj = Assert.IsAssignableFrom<ObjectResult>(res);
        Assert.Equal(StatusCodes.Status200OK, obj.StatusCode);
    }

    [Fact]
    public async Task AutenticacionController_ValidarToken_Returns401_WhenInvalid()
    {
        var controller = new AutenticacionController(new FakeJwtFail());
        controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };

        var res = await controller.ValidarToken("token");
        var obj = Assert.IsAssignableFrom<ObjectResult>(res);
        Assert.Equal(StatusCodes.Status401Unauthorized, obj.StatusCode);
    }
}
