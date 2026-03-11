using InfoTrack.Aplicacion.Contrato;
using InfoTrack.Dominio.Models;
using InfoTrack.Services.Contrato;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;
using Swashbuckle.AspNetCore;

namespace InfoTrack.Presentacion.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class FilaController : ControllerBase
    {
        private static readonly JsonSerializerOptions SseJsonOptions = new(JsonSerializerDefaults.Web);
        private readonly IFilaServicio _filaServicio;

        public FilaController(IFilaServicio filaServicio)
        {
            _filaServicio = filaServicio;
        }


        [HttpPost("AgregarTurnoAFila")]
        public async Task<IActionResult> AgregarTurnoAFila(IniciarTurnoRequest request, [FromServices] IHttpClientFactory httpClientFactory)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(request.DeviceId))
                {
                    return BadRequestProblem("No se pudo validar la solicitud. Recargá la página e intentá nuevamente.");
                }

                string? nombreAlumno = null;
                string? carreraAlumno = null;
                string? comisionAlumno = null;

                try
                {
                    // Usamos la fábrica para crear el "teléfono"
                    // Convertí el double? a string sin decimales
                    var legajoStr = ((long)request.Legajo!.Value).ToString();
                    var urlExterna = $"{Request.Scheme}://{Request.Host}/api/mock-siu/alumnos/{legajoStr}";

                    var cliente = httpClientFactory.CreateClient();
                    var respuestaSiu = await cliente.GetAsync(urlExterna);

                    if (respuestaSiu.IsSuccessStatusCode)
                    {
                        var jsonString = await respuestaSiu.Content.ReadAsStringAsync();
                        Console.WriteLine("JSON del SIU: " + jsonString); // o usa _logger.LogDebug
                        using var document = System.Text.Json.JsonDocument.Parse(jsonString);
                        var root = document.RootElement;

                        var nombres = root.GetProperty("persona").GetProperty("nombres").GetString();
                        var apellidos = root.GetProperty("persona").GetProperty("apellidos").GetString();
                        nombreAlumno = $"{nombres} {apellidos}";

                        carreraAlumno = root.GetProperty("carrera").GetProperty("nombre").GetString();

                        var inscripciones = root.GetProperty("inscripciones_activas").EnumerateArray();
                        var conteoComisiones = new Dictionary<string, int>();

                        foreach (var insc in inscripciones)
                        {
                            var com = insc.GetProperty("comision").GetString();
                            if (!string.IsNullOrEmpty(com))
                            {
                                if (conteoComisiones.ContainsKey(com)) conteoComisiones[com]++;
                                else conteoComisiones[com] = 1;
                            }
                        }

                        if (conteoComisiones.Any())
                        {
                            comisionAlumno = conteoComisiones.OrderByDescending(c => c.Value).First().Key;
                        }
                    }
                    else
                    {
                        return BadRequestProblem($"El SIU rechazó la petición. Código HTTP: {(int)respuestaSiu.StatusCode} ({respuestaSiu.StatusCode}). URL: {urlExterna}");
                    }
                }
                catch (Exception ex)
                {
                    return BadRequestProblem($"Error de red llamando al SIU: {ex.Message} | URL Intentada: {Request.Scheme}://{Request.Host}/api/mock-siu/alumnos/{request.Legajo}");
                }

                // 👇 AHORA SÍ: Le pasamos los datos a tu servicio
                var respuesta = await _filaServicio.AgregarTurnoAFila(
                    request.Legajo,
                    request.IdTramite,
                    request.DeviceId,
                    nombreAlumno,
                    carreraAlumno,
                    comisionAlumno
                );

                var response = new TurnoResponse()
                {
                    PublicToken = respuesta.PublicToken,
                    Legajo = respuesta.Legajo,
                    IdEstadoTurno = respuesta.IdEstadoTurno,
                    Tramite = respuesta.Tramite?.Descripcion,
                    FechaDeCreacion = respuesta.FechaDeCreacion,
                    FechaUltimaModificacion = respuesta.FechaUltimaModificacion,
                    NombreTurno = respuesta.NombreTurno,
                    IdTurno = respuesta.IdTurno,
                };
                return Ok(response);
            }
            catch (Exception ex)
            {
                return BadRequestProblem(ex.Message);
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
                return BadRequestProblem(ex.Message);
            }
        }

        [HttpGet("ObtenerFila")]
        [Authorize]
        public async Task<IActionResult> ObtenerFila()
        {
            try
            {
                var respuesta = await _filaServicio.ObtenerFila();
                return Ok(respuesta);
            }
            catch (Exception ex)
            {
                return BadRequestProblem(ex.Message);
            }
        }

        [HttpGet("stream/admin")]
        [Authorize]
        public async Task StreamAdminFila(CancellationToken cancellationToken)
        {
            ConfigureSseResponse();

            try
            {
                while (!cancellationToken.IsCancellationRequested)
                {
                    // EF Core DbContext is scoped per request and not thread-safe:
                    // execute repository/service queries sequentially in this SSE loop.
                    var fila = await _filaServicio.ObtenerFila();
                    var turnoEnVentanilla = await _filaServicio.ObtenerTurnoEnVentanilla();

                    var payload = new
                    {
                        fila,
                        turnoEnVentanilla,
                        generatedAtUtc = DateTime.UtcNow,
                    };

                    await WriteSseEventAsync("fila.snapshot", payload, cancellationToken);
                    await Task.Delay(TimeSpan.FromSeconds(3), cancellationToken);
                }
            }
            catch (OperationCanceledException)
            {
                // Client disconnected.
            }
        }

        [HttpPut("{idTurno}/atender")]
        [Authorize]
        public async Task<IActionResult> AtenderTurno(int idTurno)
        {
            try
            {
                await _filaServicio.AtenderTurno(idTurno);
                return Ok();
            }
            catch (Exception ex)
            {
                return BadRequestProblem(ex.Message);
            }
        }

        [HttpPut("finalizarAtencion")]
        [Authorize]
        public async Task<IActionResult> FinalizarAtencion() //en un futuro ver de controlar que fila es
        {
            try
            {
                await _filaServicio.FinalizarAtencion();
                return Ok();
            }
            catch (Exception ex)
            {
                return BadRequestProblem(ex.Message);
            }
        }

        [HttpPut("{numTurno}/cancelar")]
        [Authorize]
        public async Task<IActionResult> CancelarTurno(int numTurno, [FromBody] CancelarTurnoRequest request)
        {
            try
            {
                await _filaServicio.CancelarTurno(numTurno, request?.Motivo);
                return Ok();
            }
            catch (Exception ex)
            {
                return BadRequestProblem(ex.Message);
            }
        }

        [HttpPut("cancelar-por-token")]
        public async Task<IActionResult> CancelarTurnoPorToken([FromBody] CancelarTurnoPublicoRequest request)
        {
            try
            {
                if (request == null || string.IsNullOrWhiteSpace(request.PublicToken))
                {
                    return BadRequestProblem("PublicToken es requerido.");
                }

                // 👇 LA MAGIA: Le pasamos el motivo al servicio
                await _filaServicio.CancelarTurnoPorPublicToken(request.PublicToken, request.Motivo);
                return Ok();
            }
            catch (Exception ex)
            {
                return BadRequestProblem(ex.Message);
            }
        }
        [HttpGet]
        [Route("TurnoEnVentanilla")]
        public async Task<IActionResult> GetTurnoEnVentanilla()
        {
            var resultado = await _filaServicio.ObtenerTurnoEnVentanilla();

            if (resultado == null) return NoContent();

            return Ok(resultado);
        }

        [HttpGet("ObtenerCantidadDePersonasAdelante")]
        [Authorize]
        public async Task<IActionResult> CantidadPersonasAdelante(int idTurno)
        {
            try
            {
                var respuesta = await _filaServicio.CantidadPersonasAdelanteAsync(idTurno);
                return Ok(respuesta);
            }
            catch (Exception ex)
            {
                return BadRequestProblem(ex.Message);
            }
        }

        [HttpGet("ObtenerCantidadDePersonasAdelantePorToken")]
        public async Task<IActionResult> CantidadPersonasAdelantePorToken([FromQuery] string publicToken)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(publicToken))
                {
                    return BadRequestProblem("PublicToken es requerido.");
                }

                var respuesta = await _filaServicio.CantidadPersonasAdelantePorPublicTokenAsync(publicToken);
                return Ok(respuesta);
            }
            catch (Exception ex)
            {
                return BadRequestProblem(ex.Message);
            }
        }

        [HttpGet("ValidarLegajoDisponible")]
        public async Task<IActionResult> ValidarLegajoDisponible([FromQuery] double legajo)
        {
            if (legajo <= 0)
            {
                return BadRequestProblem("Legajo inválido.");
            }

            var disponible = await _filaServicio.LegajoDisponibleAsync(legajo);
            return Ok(new
            {
                disponible,
                mensaje = disponible ? "Legajo disponible." : "El legajo ya se encuentra en la fila, no se puede sacar 2 turnos"
            });
        }

        [HttpGet("ObtenerEstadoTurno")]
        [Authorize]
        public async Task<IActionResult> ObtenerEstadoTurno(int idTurno)
        {
            try
            {
                var respuesta = await _filaServicio.ObtenerEstadoTurno(idTurno);
                return Ok(respuesta);
            }
            catch (Exception ex)
            {
                return BadRequestProblem(ex.Message);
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
                    if (string.IsNullOrWhiteSpace(request?.PublicToken) || string.IsNullOrWhiteSpace(request?.Telefono))
                    {
                        return BadRequestProblem("IdTurno o PublicToken junto con Telefono son requeridos.");
                    }
                }

                var resultado = request.IdTurno > 0
                    ? await _filaServicio.ActualizarTelefonoTurno(request.IdTurno, request.Telefono)
                    : await _filaServicio.ActualizarTelefonoTurnoPorPublicToken(request.PublicToken!, request.Telefono);

                if (resultado)
                    return Ok(new { mensaje = "Teléfono registrado correctamente" });

                return BadRequestProblem("No se pudo registrar el teléfono");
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
    public record RegistrarTelefonoRequest
    {
        public int IdTurno { get; init; }
        public string? PublicToken { get; init; }
        public string? Telefono { get; init; }
    }

    public record CancelarTurnoPublicoRequest
    {
        public string? PublicToken { get; init; }
        public string? Motivo { get; set; }
    }



    public record IniciarTurnoRequest
    {
        //[Required]
        public double? Legajo { get; init; }
        public int IdTramite { get; init; }
        public string? DeviceId { get; init; }
    }

    public record TurnoResponse
    {
        public int IdTurno { get; set; }
        public string NombreTurno { get; set; } = string.Empty;
        public string? PublicToken { get; set; }
        public double? Legajo { get; set; }
        public DateTime FechaDeCreacion { get; set; }
        public DateTime FechaUltimaModificacion { get; set; }
        public int IdEstadoTurno { get; set; }
        //public EstadoTurno? EstadoTurno { get; set; }
       // public int IdTramite { get; set; }
        public string? Tramite { get; set; }
    }

    public class CancelarTurnoRequest
    {
        public string? Motivo { get; set; }
    }

}
