using InfoTrack.Dominio.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InfoTrack.Infraestructura.Contrato
{
    public interface IFilaRepository
    {
        Task<List<FilaVirtualDTO>> ObtenerFila();

        Task<FilaVirtualDTO> ObtenerFilaEnAtencion();

        Task<FilaVirtualDTO> ObtenerFilaPorLegajo(double? legajo);

        Task<int> CantidadPersonasAdelanteAsync(int idTurno);
    }
}
