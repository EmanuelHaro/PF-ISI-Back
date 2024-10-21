using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InfoTrack.Services.Contrato
{
    public interface IUsuarioServicio
    {
        public Task<bool> Buscar(string nombreUsuario, string Clave);
    }
}
