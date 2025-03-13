using InfoTrack.Dominio.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InfoTrack.Services.Contrato
{
    public interface ITurnoServicio
    {
        Task<TurnoDTO> AgregarTurno(Turno turno);
        
        Task<Turno> ObtenerTurnoById(int idTurno);
        Task<IEnumerable<Turno>> ObtenerTurnos();

        Task<List<Turno>> ObtenerTurnosPendientesAsync();
        Task<int> CantidadPersonasAdelanteAsync(string numeroTurno);
        Task<Turno> ObtenerProximoTurnoAsync();


    }
}
