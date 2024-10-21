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
        public async Task<IActionResult> AgregarTurno(double legajo, int tipoDeTramite)
        {
            try
            {
                var respuesta = await _turnoServicio.AgregarTurno(legajo, tipoDeTramite);
                return Ok(respuesta);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpGet]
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
        public async Task<IActionResult> AtenderTurno(string numTurno,string estadoTurno)
        {
            await _turnoServicio.CambiarEstadoDeTurno(numTurno,estadoTurno);
            return Ok();
        }

        //[HttpPut("{numTurno}/{estadoTurno}/atender")]
        //public async Task<IActionResult> CancelarTurno(string numTurno, string estadoTurno)
        //{
        //    await _turnoServicio.CambiarEstadoDeTurno(numTurno, estadoTurno);
        //    return Ok();
        //}


    }
}
