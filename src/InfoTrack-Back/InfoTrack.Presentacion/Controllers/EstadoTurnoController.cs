using InfoTrack.Services.Contrato;
using InfoTrack.Dominio;
using InfoTrack.Dominio.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;

namespace InfoTrack.Server.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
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
    }
}
