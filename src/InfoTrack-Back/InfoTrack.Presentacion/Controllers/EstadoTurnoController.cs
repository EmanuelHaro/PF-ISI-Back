using InfoTrack.Services.Contrato;
using InfoTrack.Dominio;
using InfoTrack.Dominio.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InfoTrack.Server.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class EstadoTurnoController : ControllerBase
    {
        private readonly IEstadoTurnoServicio _estadoTServicio;

        public EstadoTurnoController(IEstadoTurnoServicio servicio) 
        {
            _estadoTServicio = servicio;
        }

        [HttpGet]
        [Route("{IdCodigo}")]
        public async Task<ActionResult> ObtenerEstadoTurno(int idEstadoTurno)
        {
            var responseApi = new ResponseAPI<EstadoTurno>();

            try
            {
                var dbEstadoTurno = await _estadoTServicio.ObtenerEstadoTurno(idEstadoTurno);

                if (dbEstadoTurno != null)
                {
                    responseApi.EsCorrecto = true;
                    responseApi.Valor = dbEstadoTurno;
                }
                else
                {
                    responseApi.EsCorrecto = false;
                    responseApi.Mensaje = "EstadoTurno no encontrado";
                }
            }
            catch (Exception ex)
            {

                responseApi.EsCorrecto = false;
                responseApi.Mensaje = ex.Message;
            }

            return Ok(responseApi.Valor);
        }

        [HttpGet]
        public async Task<IActionResult> ListarEstadoTurnos()
        {
            var responseApi = new ResponseAPI<List<EstadoTurno>>();
            try
            {
                var lista = await _estadoTServicio.ListarEstadoTurnos();

                responseApi.EsCorrecto = true;
                responseApi.Valor = lista;
            }
            catch (Exception ex)
            {
                responseApi.EsCorrecto = false;
                responseApi.Mensaje = ex.Message;
            }

            return Ok(responseApi);
        }


        [HttpPost]
        public async Task<ActionResult> AgregarEstadoTurno(EstadoTurno EstadoTurno)
        {
            var responseApi = new ResponseAPI<bool>();
            try
            {
                var EstadoTurnoCreado = await _estadoTServicio.AgregarEstadoTurno(EstadoTurno);

                if (EstadoTurnoCreado)
                {
                    responseApi.EsCorrecto = true;
                    responseApi.Valor = EstadoTurnoCreado;
                }
                else
                {
                    responseApi.EsCorrecto = false;
                    responseApi.Mensaje = "No se pudo guardar al EstadoTurno";
                }
            }
            catch (Exception ex)
            {
                responseApi.EsCorrecto = false;
                responseApi.Mensaje = ex.Message;
            }

            return Ok(responseApi);
        }

        [HttpPut("{IdCodigo}")]
        public async Task<ActionResult> ModificarEstadoTurno(int idEstadoTurno, EstadoTurno EstadoTurno)
        {
            var responseApi = new ResponseAPI<bool>();

            try
            {
                var EstadoTurnoModificado = await _estadoTServicio.ModificarEstadoTurno(idEstadoTurno, EstadoTurno);
                if (EstadoTurnoModificado)
                {
                    responseApi.EsCorrecto = true;
                    responseApi.Valor = EstadoTurnoModificado;
                }

            }
            catch (DbUpdateConcurrencyException ex)
            {
                // Manejar la excepción específica de concurrencia aquí
                // Puedes agregar el código necesario para manejar esta situación
                responseApi.EsCorrecto = false;
                responseApi.Mensaje = "Error de concurrencia al intentar modificar el EstadoTurno. No se suministraron las claves primarias correctamente.";
                return StatusCode(500, responseApi);
            }
            catch (Exception ex)
            {
                responseApi.EsCorrecto = false;
                responseApi.Mensaje = ex.Message;
                return StatusCode(500, responseApi); // Internal Server Error
            }

            return Ok(responseApi);
        }

        [HttpDelete]
        [Route("{idEstadoTurno}")]
        public async Task<IActionResult> EliminarEstadoTurno(int idEstadoTurno)
        {
            var responseApi = new ResponseAPI<bool>();

            try
            {
                var EstadoTurnoEliminado = await _estadoTServicio.EliminarEstadoTurno(idEstadoTurno);
                if (EstadoTurnoEliminado)
                {
                    responseApi.Valor = EstadoTurnoEliminado;
                    responseApi.EsCorrecto = true;
                }
                else
                {
                    responseApi.EsCorrecto = false;
                    responseApi.Mensaje = "EstadoTurno no encontrado";
                }
            }
            catch (Exception ex)
            {
                responseApi.EsCorrecto = false;
                responseApi.Mensaje = ex.Message;
            }

            return Ok(responseApi);
        }
    }
}
