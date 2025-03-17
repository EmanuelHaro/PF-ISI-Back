using InfoTrack.Aplicacion.Contrato;
using InfoTrack.Dominio.Models;
using InfoTrack.Services.Contrato;
using InfoTrack.Services.Servicio;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;
using Swashbuckle.AspNetCore;

namespace InfoTrack.Presentacion.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class FilaController : ControllerBase
    {
        private readonly IFilaServicio _filaServicio;
        public FilaController(IFilaServicio filaServicio)
        {
            _filaServicio = filaServicio;
        }

        [HttpPost("AgregarTurnoAFila")]
        
        public async Task<IActionResult> AgregarTurnoAFila(IniciarTurnoRequest request)
        {
            try
            {
                var respuesta = await _filaServicio.AgregarTurnoAFila(request.Legajo, request.IdTramite);
                var response = new TurnoResponse()
                {
                    Legajo = respuesta.Legajo,
                    IdEstadoTurno = respuesta.IdEstadoTurno,
                    //EstadoTurno = respuesta.EstadoTurno,
                    //IdTramite = respuesta.IdTramite,
                    Tramite = respuesta.Tramite.Descripcion,
                    //FechaDeCreacion = respuesta.FechaDeCreacion,
                    //FechaUltimaModificacion = respuesta.FechaUltimaModificacion,
                    NombreTurno = respuesta.NombreTurno,
                    IdTurno = respuesta.IdTurno,
                };
                return Ok(response);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpDelete("{IdfilaVirtual}")]
        public async Task<IActionResult> EliminarFila(int IdfilaVirtual)
        {
            try
            {
                await _filaServicio.EliminarTurnoDeFila(IdfilaVirtual);
                return Ok();
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpGet("ObtenerFila")]
        public async Task<IActionResult> ObtenerFila()
        {
            try
            {
                var respuesta = await _filaServicio.ObtenerFila();
                return Ok(respuesta);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpPut("{idTurno}/atender")]
        public async Task<IActionResult> AtenderTurno(int idTurno)
        {
            try
            {
                await _filaServicio.AtenderTurno(idTurno);
                return Ok();
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpPut("finalizarAtencion")]
        public async Task<IActionResult> FinalizarAtencion() //en un futuro ver de controlar que fila es
        {
            try
            {
                await _filaServicio.FinalizarAtencion();
                return Ok();
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpPut("{numTurno}/cancelar")]
        public async Task<IActionResult> CancelarTurno(int numTurno)
        {
            try
            {
                await _filaServicio.CancelarTurno(numTurno);
                return Ok();
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpGet("ObtenerCantidadDePersonasAdelante")]
        public async Task<IActionResult> CantidadPersonasAdelante(int idTurno)
        {
            try
            {
                var respuesta = await _filaServicio.CantidadPersonasAdelanteAsync(idTurno);
                return Ok(respuesta);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpGet("ObtenerEstadoTurno")]
        public async Task<IActionResult> ObtenerEstadoTurno(int idTurno)
        {
            try
            {
                var respuesta = await _filaServicio.ObtenerEstadoTurno(idTurno);
                return Ok(respuesta);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

    }



    public record IniciarTurnoRequest
    {
        [Required]
        public double Legajo { get; init; }
        public int IdTramite { get; init; }
    }

    public record TurnoResponse
    {
        public int IdTurno { get; set; }
        public string NombreTurno { get; set; }
        public double Legajo { get; set; }
        //public DateTime FechaDeCreacion { get; set; }
        //public DateTime FechaUltimaModificacion { get; set; }
        public int IdEstadoTurno { get; set; }
        //public EstadoTurno? EstadoTurno { get; set; }
       // public int IdTramite { get; set; }
        public string? Tramite { get; set; }
    }
}
