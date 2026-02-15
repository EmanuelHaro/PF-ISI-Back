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
using Microsoft.Extensions.Hosting;

namespace InfoTrack.Presentacion.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AutenticacionController : ControllerBase
    {
        private readonly IJwtService _jwtServicio;
        private readonly IHostEnvironment _env;

        public AutenticacionController(IJwtService jwtService, IHostEnvironment env)
        {
            _jwtServicio = jwtService;
            _env = env;
        }


        [HttpPost]
        [Route("LogIn")]
        public async Task<ActionResult> LogIn([FromBody] Usuario request)
        {
            var responseApi = new ResponseAPI<bool>();
            try
            {
                if (request == null || string.IsNullOrWhiteSpace(request.User) || string.IsNullOrWhiteSpace(request.Password))
                {
                    return StatusCode(StatusCodes.Status400BadRequest, new { error = "Body invalido: se requiere User y Password." });
                }

                var token = await _jwtServicio.LogIn(request);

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
                    return StatusCode(StatusCodes.Status401Unauthorized,
                        _env.IsDevelopment()
                            ? new { token = " ", error = responseApi.Mensaje }
                            : new { token = " " });
                }
            }
            catch (Exception ex)
            {
                responseApi.EsCorrecto = false;
                responseApi.Mensaje = ex.Message;
                return StatusCode(StatusCodes.Status401Unauthorized,
                    _env.IsDevelopment()
                        ? new { token = " ", error = responseApi.Mensaje }
                        : new { token = " " });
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
