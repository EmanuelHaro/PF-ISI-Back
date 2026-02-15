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
        private readonly IJwtService _jwtService;
        public FilaController(IFilaServicio filaServicio, IJwtService jwtService)
        {
            _filaServicio = filaServicio;
            _jwtService = jwtService;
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
                    FechaDeCreacion = respuesta.FechaDeCreacion,
                    FechaUltimaModificacion = respuesta.FechaUltimaModificacion,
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
            var authorizationHeader = HttpContext.Request.Headers["Authorization"].ToString();
            if (string.IsNullOrEmpty(authorizationHeader))
            {
                return Unauthorized("Authorization header is missing.");
            }

            var token = authorizationHeader.StartsWith("Bearer ") ? authorizationHeader.Substring("Bearer ".Length).Trim() : authorizationHeader;

            try
            {
                var tokenValido = await _jwtService.ValidarToken(token);
                if (!tokenValido)
                {
                    return Unauthorized("Invalid token.");
                }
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
            var authorizationHeader = HttpContext.Request.Headers["Authorization"].ToString();
            if (string.IsNullOrEmpty(authorizationHeader))
            {
                return Unauthorized("Authorization header is missing.");
            }

            var token = authorizationHeader.StartsWith("Bearer ") ? authorizationHeader.Substring("Bearer ".Length).Trim() : authorizationHeader;

            try
            {
                var tokenValido = await _jwtService.ValidarToken(token);
                if (!tokenValido)
                {
                    return Unauthorized("Invalid token.");
                }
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
            var authorizationHeader = HttpContext.Request.Headers["Authorization"].ToString();
            if (string.IsNullOrEmpty(authorizationHeader))
            {
                return Unauthorized("Authorization header is missing.");
            }

            var token = authorizationHeader.StartsWith("Bearer ") ? authorizationHeader.Substring("Bearer ".Length).Trim() : authorizationHeader;

            try
            {
                var tokenValido = await _jwtService.ValidarToken(token);
                if (!tokenValido)
                {
                    return Unauthorized("Invalid token.");
                }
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

        [HttpPut]
        [Route("RegistrarTelefono")]
        public async Task<IActionResult> RegistrarTelefono([FromBody] RegistrarTelefonoRequest request)
        {
            try
            {
                if (request == null || request.IdTurno <= 0 || string.IsNullOrWhiteSpace(request.Telefono))
                {
                    return BadRequest("IdTurno y Telefono son requeridos.");
                }

                // Llamaremos a una función en el servicio que aún no creamos
                var resultado = await _filaServicio.ActualizarTelefonoTurno(request.IdTurno, request.Telefono);

                if (resultado)
                    return Ok(new { mensaje = "Teléfono registrado correctamente" });

                return BadRequest("No se pudo registrar el teléfono");
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

    }
    public record RegistrarTelefonoRequest
    {
        public int IdTurno { get; init; }
        public string? Telefono { get; init; }
    }



    public record IniciarTurnoRequest
    {
        //[Required]
        public double? Legajo { get; init; }
        public int IdTramite { get; init; }
    }

    public record TurnoResponse
    {
        public int IdTurno { get; set; }
        public string NombreTurno { get; set; }
        public double? Legajo { get; set; }
        public DateTime FechaDeCreacion { get; set; }
        public DateTime FechaUltimaModificacion { get; set; }
        public int IdEstadoTurno { get; set; }
        //public EstadoTurno? EstadoTurno { get; set; }
       // public int IdTramite { get; set; }
        public string? Tramite { get; set; }
    }
}
