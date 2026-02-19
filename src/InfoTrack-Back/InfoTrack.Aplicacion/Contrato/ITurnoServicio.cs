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
        Task<Turno> AgregarTurno(Turno turno);
        
        Task<Turno> ObtenerTurnoById(int idTurno);
        Task<Turno> ObtenerTurnoByPublicToken(string publicToken);
        Task<IEnumerable<Turno>> ObtenerTurnos();

        Task<List<Turno>> ObtenerTurnosPendientesAsync();
        Task<int> CantidadPersonasAdelanteAsync(int idTurno);
        Task<int> CantidadPersonasAdelantePorPublicTokenAsync(string publicToken);
        Task<Turno> ObtenerProximoTurnoAsync();


    }
}
