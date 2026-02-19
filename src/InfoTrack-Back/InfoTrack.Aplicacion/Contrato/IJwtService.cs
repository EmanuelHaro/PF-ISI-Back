using InfoTrack.Dominio.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InfoTrack.Aplicacion.Contrato
{
    public interface IJwtService
    {
        Task<AuthTokens> LogIn(Usuario request);
        Task<AuthTokens?> Refresh(string refreshToken);
        Task<bool> Logout(string username);
        Task<bool> ValidarToken(string token);
    }

    public class AuthTokens
    {
        public string AccessToken { get; set; } = string.Empty;
        public string RefreshToken { get; set; } = string.Empty;
    }
}
