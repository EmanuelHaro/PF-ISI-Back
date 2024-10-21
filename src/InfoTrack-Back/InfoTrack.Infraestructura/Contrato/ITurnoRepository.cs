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
        Task<int> CantidadPersonasAdelanteAsync(string numeroTurno);
        Task ActualizarEstadoTurnoAsync(string nombreTurno, int nuevoEstado);
        Task CrearTurnoAsync(TurnoDTO turno);
    }
}
