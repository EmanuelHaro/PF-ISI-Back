using System.Collections.Generic;
using System.Threading.Tasks;
using InfoTrack.Aplicacion.Contrato;
using InfoTrack.Dominio.Models;
using InfoTrack.Presentacion.Controllers;
using InfoTrack.Server.Controllers;
using InfoTrack.Services.Contrato;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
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

    private sealed class FakeJwtOk : IJwtService
    {
        public Task<string> LogIn(Usuario request) => Task.FromResult("token-123");
        public Task<bool> ValidarToken(string token) => Task.FromResult(true);
    }

    private sealed class FakeJwtFail : IJwtService
    {
        public Task<string> LogIn(Usuario request) => Task.FromResult("");
        public Task<bool> ValidarToken(string token) => Task.FromResult(false);
    }

    private sealed class FakeEnv : IHostEnvironment
    {
        public FakeEnv(bool isDev)
        {
            EnvironmentName = isDev ? Environments.Development : Environments.Production;
        }

        public string EnvironmentName { get; set; }
        public string ApplicationName { get; set; } = "tests";
        public string ContentRootPath { get; set; } = ".";
        public IFileProvider ContentRootFileProvider { get; set; } = default!;
    }

    [Fact]
    public async Task TurnoController_ObtenerProximoTurno_ReturnsOk()
    {
        var controller = new TurnoController(new FakeTurnoServicio());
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
        var controller = new AutenticacionController(new FakeJwtOk(), new FakeEnv(isDev: true));
        controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };

        var res = await controller.LogIn(new Usuario { User = "", Password = "" });
        var obj = Assert.IsType<ObjectResult>(res);
        Assert.Equal(StatusCodes.Status400BadRequest, obj.StatusCode);
    }

    [Fact]
    public async Task AutenticacionController_Login_Returns200_OnToken()
    {
        var controller = new AutenticacionController(new FakeJwtOk(), new FakeEnv(isDev: true));
        controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };

        var res = await controller.LogIn(new Usuario { User = TestCredentials.AdminUser, Password = TestCredentials.AdminPassword });
        var obj = Assert.IsType<ObjectResult>(res);
        Assert.Equal(StatusCodes.Status200OK, obj.StatusCode);
    }

    [Fact]
    public async Task AutenticacionController_Login_Returns401_OnEmptyToken()
    {
        var controller = new AutenticacionController(new FakeJwtFail(), new FakeEnv(isDev: false));
        controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };

        var res = await controller.LogIn(new Usuario { User = TestCredentials.AdminUser, Password = "bad" });
        var obj = Assert.IsType<ObjectResult>(res);
        Assert.Equal(StatusCodes.Status401Unauthorized, obj.StatusCode);
    }

    [Fact]
    public async Task AutenticacionController_ValidarToken_Returns200_WhenValid()
    {
        var controller = new AutenticacionController(new FakeJwtOk(), new FakeEnv(isDev: true));
        controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };

        var res = await controller.ValidarToken("token");
        var obj = Assert.IsType<ObjectResult>(res);
        Assert.Equal(StatusCodes.Status200OK, obj.StatusCode);
    }

    [Fact]
    public async Task AutenticacionController_ValidarToken_Returns401_WhenInvalid()
    {
        var controller = new AutenticacionController(new FakeJwtFail(), new FakeEnv(isDev: true));
        controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };

        var res = await controller.ValidarToken("token");
        var obj = Assert.IsType<ObjectResult>(res);
        Assert.Equal(StatusCodes.Status401Unauthorized, obj.StatusCode);
    }
}
