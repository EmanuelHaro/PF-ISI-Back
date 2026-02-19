using InfoTrack.Aplicacion.Contrato;
using InfoTrack.Services.Contrato;
using InfoTrack.Dominio.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace InfoTrack.Server.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class TurnoController : ControllerBase
    {
        private static readonly JsonSerializerOptions SseJsonOptions = new(JsonSerializerDefaults.Web);
        private readonly ITurnoServicio _turnoServicio;
        private readonly IFilaServicio _filaServicio;
        public TurnoController(ITurnoServicio turnoServicio, IFilaServicio filaServicio)
        {
            _turnoServicio = turnoServicio;
            _filaServicio = filaServicio;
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

        [HttpGet("stream/activo")]
        public async Task StreamTurnoActivo([FromQuery] string publicToken, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(publicToken))
            {
                Response.StatusCode = StatusCodes.Status400BadRequest;
                return;
            }

            ConfigureSseResponse();

            try
            {
                while (!cancellationToken.IsCancellationRequested)
                {
                    Turno? turno = null;
                    int? personasAdelante = null;
                    string? error = null;

                    try
                    {
                        turno = await _turnoServicio.ObtenerTurnoByPublicToken(publicToken);
                        personasAdelante = await _filaServicio.CantidadPersonasAdelantePorPublicTokenAsync(publicToken);
                    }
                    catch (Exception ex)
                    {
                        error = ex.Message;
                    }

                    var payload = new
                    {
                        turno,
                        personasAdelante,
                        error,
                        generatedAtUtc = DateTime.UtcNow,
                    };

                    await WriteSseEventAsync("turno.snapshot", payload, cancellationToken);
                    await Task.Delay(TimeSpan.FromSeconds(3), cancellationToken);
                }
            }
            catch (OperationCanceledException)
            {
                // Client disconnected.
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

        private void ConfigureSseResponse()
        {
            Response.Headers.CacheControl = "no-cache";
            Response.Headers.Append("X-Accel-Buffering", "no");
            Response.ContentType = "text/event-stream";
        }

        private async Task WriteSseEventAsync(string eventName, object payload, CancellationToken cancellationToken)
        {
            var json = JsonSerializer.Serialize(payload, SseJsonOptions);
            await Response.WriteAsync($"event: {eventName}\n", cancellationToken);
            await Response.WriteAsync($"data: {json}\n\n", cancellationToken);
            await Response.Body.FlushAsync(cancellationToken);
        }
    }
}
