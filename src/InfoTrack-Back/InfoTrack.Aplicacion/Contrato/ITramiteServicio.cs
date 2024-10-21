using InfoTrack.Dominio.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InfoTrack.Aplicacion.Contrato
{
    public interface ITramiteServicio
    {
        Task<List<Tramite>> ListarTramites();
    }
}
