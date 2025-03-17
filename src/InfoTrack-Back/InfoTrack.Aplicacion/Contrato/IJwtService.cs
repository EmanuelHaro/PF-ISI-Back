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
        Task<string> Validar(Usuario request);
        Task<bool> ValidarToken(string token);
    }
}
