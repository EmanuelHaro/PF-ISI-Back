using InfoTrack.Services.Contrato;
using InfoTrack.Dominio.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace InfoTrack.Server.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class TurnoController : ControllerBase
    {
        private readonly ITurnoServicio _turnoServicio;
        public TurnoController(ITurnoServicio turnoServicio)
        {
            _turnoServicio = turnoServicio;
        }

        [HttpGet("ObtenerTurnos")]
        public async Task<IActionResult> ObtenerTurnos()
        {
            try
            {
                var respuesta = await _turnoServicio.ObtenerTurnos();
                return Ok(respuesta);
            }
            catch (Exception ex)
            {
                return BadRequestProblem(ex.Message);
            }
        }

        

        [HttpGet("ObtenerTurnoByID")]
        [Authorize]
        public async Task<IActionResult> ObtenerTurnoById(int idTurno)
        {
            try
            {
                var respuesta = await _turnoServicio.ObtenerTurnoById(idTurno);
                return Ok(respuesta);
            }
            catch (Exception ex)
            {
                return BadRequestProblem(ex.Message);
            }
        }

        [HttpGet("ObtenerTurnoActivo")]
        public async Task<IActionResult> ObtenerTurnoActivo([FromQuery] string publicToken)
        {
            try
            {
                var respuesta = await _turnoServicio.ObtenerTurnoByPublicToken(publicToken);
                return Ok(respuesta);
            }
            catch (Exception ex)
            {
                return BadRequestProblem(ex.Message);
            }
        }

        [HttpGet("ObtenerTurnosPendientes")]
        public async Task<IActionResult> ObtenerTurnosPendientes()
        {
            try
            {
                var respuesta = await _turnoServicio.ObtenerTurnosPendientesAsync();
                return Ok(respuesta);
            }
            catch (Exception ex)
            {
                return BadRequestProblem(ex.Message);
            }
        }

        [HttpGet("ObtenerProximoTurno")]
        public async Task<IActionResult> ObtenerProximoTurno()
        {
            try
            {
                var respuesta = await _turnoServicio.ObtenerProximoTurnoAsync();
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
