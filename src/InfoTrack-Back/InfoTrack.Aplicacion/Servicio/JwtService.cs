using AutoMapper.Configuration;
using InfoTrack.Aplicacion.Contrato;
using InfoTrack.Dominio;
using InfoTrack.Dominio.Models;
using InfoTrack.Services.Contrato;
using InfoTrack.Services.Servicio;
using Microsoft.IdentityModel.Tokens;
using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using IConfiguration = Microsoft.Extensions.Configuration.IConfiguration;

namespace InfoTrack.Aplicacion.Servicio
{
    public class JwtService : IJwtService
    {

        private readonly string secretKey;
        private readonly IUsuarioServicio _usuarioServicio;

        public JwtService(IUsuarioServicio usuarioServicio, IConfiguration config)
        {
            secretKey = config.GetSection("JwtConfig").GetSection("key").ToString();
            _usuarioServicio = usuarioServicio;
        }

        public async Task<string> Validar(Usuario request)
        {
            try
            {
                var dbUsuario = await _usuarioServicio.Buscar(request.User, request.Password);
                if(!dbUsuario)
                {
                    throw new TaskCanceledException("No se encontro el usuario");
                }
                if (dbUsuario)
                {

                    var keyBytes = Encoding.ASCII.GetBytes(secretKey);


                    var claims = new ClaimsIdentity();

                    claims.AddClaim(new Claim(ClaimTypes.NameIdentifier, request.User));

                    var tokenDescriptor = new SecurityTokenDescriptor
                    {
                        Subject = claims,
                        Expires = DateTime.UtcNow.AddMinutes(30),
                        SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(keyBytes), SecurityAlgorithms.HmacSha256Signature)
                    };

                    var tokenHandler = new JwtSecurityTokenHandler();
                    var tokenConfig = tokenHandler.CreateToken(tokenDescriptor);

                    string tokenCreado = tokenHandler.WriteToken(tokenConfig);
                    return tokenCreado;
                }
                else
                {
                    return "";
                }
            }
            catch (Exception)
            {
                throw;
            }


            
        }
    }
}
