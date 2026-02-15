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
            secretKey = config["JwtConfig:key"] ?? "dev-super-secret-key-change-me-please-change-this-key";
            _usuarioServicio = usuarioServicio;
        }

        public async Task<string> LogIn(Usuario request)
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
                        Expires = DateTime.UtcNow.AddHours(8),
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
        public async Task<bool> ValidarToken(string token)
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            var keyBytes = Encoding.ASCII.GetBytes(secretKey);

            try
            {
                tokenHandler.ValidateToken(token, new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(keyBytes),
                    ValidateIssuer = false,
                    ValidateAudience = false,
                    ClockSkew = TimeSpan.Zero
                }, out SecurityToken validatedToken);

                return true;
            }
            catch
            {
                return false;
            }
        }


        
    }
}
