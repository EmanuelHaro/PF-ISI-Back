using InfoTrack.Dominio.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InfoTrack.Infraestructura.Contrato
{
    public interface ITurnoRepository
    {
        Task<TurnoDTO> ObtenerProximoTurnoAsync();
        Task<List<TurnoDTO>> ObtenerTurnosPendientesAsync();
        Task<int> CantidadPersonasAdelanteAsync(int idTurno);
        Task<bool> CrearTurnoAsync(TurnoDTO turno);
        Task<TurnoDTO> ObtenerUltimoTurnoDeHoy();

        Task<int> ObtenerEstadoTurno(int idTurno);


    }
}
