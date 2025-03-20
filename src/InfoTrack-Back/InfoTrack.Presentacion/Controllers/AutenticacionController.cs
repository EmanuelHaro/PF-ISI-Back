using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

using System.Security.Claims;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Text;

using InfoTrack.Dominio.Models;
using InfoTrack.Services.Contrato;
using InfoTrack.Dominio;
using System.Numerics;
using InfoTrack.Aplicacion.Contrato;
using System.Security.Cryptography;

namespace InfoTrack.Presentacion.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AutenticacionController : ControllerBase
    {
        private readonly IJwtService _jwtServicio;
        public AutenticacionController(IJwtService jwtService)
        {
            _jwtServicio = jwtService;
        }


        [HttpPost]
        [Route("Validar")]
        public async Task<ActionResult> Validar([FromBody] Usuario request)
        {
            var responseApi = new ResponseAPI<bool>();
            try
            {
                var token = await _jwtServicio.Validar(request);

                if (token != "")
                {
                    responseApi.EsCorrecto = true;
                    //responseApi.Valor = token;
                    return StatusCode(StatusCodes.Status200OK, new { token = token });
                }
                else
                {
                    responseApi.EsCorrecto = false;
                    responseApi.Mensaje = "key no generada";
                    return StatusCode(StatusCodes.Status401Unauthorized, new { token = " " });
                }
            }
            catch (Exception ex)
            {
                responseApi.EsCorrecto = false;
                responseApi.Mensaje = ex.Message;
                return StatusCode(StatusCodes.Status401Unauthorized, new { token = " " });
            }


        }
        [HttpPost]
        [Route("ValidarToken")]
        public async Task<ActionResult> ValidarToken([FromBody] string token)
        {
            var responseApi = new ResponseAPI<bool>();
            try
            {
                var isValid = await _jwtServicio.ValidarToken(token);

                if (isValid)
                {
                    responseApi.EsCorrecto = true;
                    return StatusCode(StatusCodes.Status200OK, new { valid = true });
                }
                else
                {
                    responseApi.EsCorrecto = false;
                    responseApi.Mensaje = "Token no válido";
                    return StatusCode(StatusCodes.Status401Unauthorized, new { valid = false });
                }
            }
            catch (Exception ex)
            {
                responseApi.EsCorrecto = false;
                responseApi.Mensaje = ex.Message;
            }

            return StatusCode(StatusCodes.Status401Unauthorized, new { valid = false });
        }

        






    }
}