using InfoTrack.Aplicacion.Contrato;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace InfoTrack.Presentacion.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class TramiteController : ControllerBase
    {
        private readonly ITramiteServicio _tramiteServicio;
        public TramiteController(ITramiteServicio tramiteServicio)
        {
            _tramiteServicio = tramiteServicio;
        }

        [HttpGet]
        public async Task<IActionResult> ListarTramites()
        {
            try
            {
                var respuesta = await _tramiteServicio.ListarTramites();
                return Ok(respuesta);
            }
            catch (Exception ex)
            {
                return BadRequestProblem(ex.Message);
            }
        }

        private IActionResult BadRequestProblem(string detail) =>
            Problem(statusCode: StatusCodes.Status400BadRequest, title: "Bad Request", detail: detail);
    }
}
