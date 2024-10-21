using InfoTrack.Services.Contrato;
using InfoTrack.Dominio;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace InfoTrack.Server.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UsuarioController : ControllerBase
    {
        private readonly IUsuarioServicio _usuarioServicio;

        public UsuarioController(IUsuarioServicio servicio)
        {
            _usuarioServicio = servicio;
        }

        [HttpGet]
        [Route("{nombreUsuario}/{Clave}")]
        public async Task<ActionResult> Buscar(string nombreUsuario, string Clave)
        {
            var responseApi = new ResponseAPI<bool>();

            try
            {
                var dbUsuario = await _usuarioServicio.Buscar(nombreUsuario, Clave);

                if (dbUsuario)
                {
                    responseApi.EsCorrecto = true;
                    responseApi.Valor = dbUsuario;
                }
                else
                {
                    responseApi.EsCorrecto = false;
                    responseApi.Mensaje = "Usuario no encontrado";
                }
            }
            catch (Exception ex)
            {
                responseApi.EsCorrecto = false;
                responseApi.Mensaje = ex.Message;
            }

            return Ok(responseApi.Valor);
        }
    }
}
