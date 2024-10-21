using InfoTrack.Services.Contrato;
using InfoTrack.Dominio.Models;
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

        [HttpPost]
        public async Task<IActionResult> AgregarTurno(double legajo, int tramite)
        {
            try
            {
                var respuesta = await _turnoServicio.AgregarTurno(legajo, tramite);
                return Ok(respuesta);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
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
                return BadRequest(ex.Message);
            }
        }

        [HttpPut("{numTurno}/{estadoTurno}/atender")]
        public async Task<IActionResult> AtenderTurno(string numTurno,int estadoTurno)
        {
            await _turnoServicio.CambiarEstadoDeTurno(numTurno,estadoTurno);
            return Ok();
        }

        [HttpGet("ObtenerTurnoByID")]
        public async Task<IActionResult> ObtenerTurnoById(string nombre)
        {
            try
            {
                var respuesta = await _turnoServicio.ObtenerTurnoById(nombre);
                return Ok(respuesta);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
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
                return BadRequest(ex.Message);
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
                return BadRequest(ex.Message);
            }
        }

        [HttpGet("ObtenerCantidadDePersonasAdelante")]
        public async Task<IActionResult> CantidadPersonasAdelante(string numeroTurno)
        {
            try
            {
                var respuesta = await _turnoServicio.CantidadPersonasAdelanteAsync(numeroTurno);
                return Ok(respuesta);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }
    }
}
