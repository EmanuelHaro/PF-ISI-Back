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
        Task<bool> AgregarTurno(double legajo, int tipoDeTramite);
        Task<bool> CambiarEstadoDeTurno(string nombre, string estadoTurno);
        Task<Turno> ObtenerTurnoById(string nombre);
        Task<IEnumerable<Turno>> ObtenerTurnos();

        Task<List<Turno>> ObtenerTurnosPendientesAsync();
        Task<int> CantidadPersonasAdelanteAsync(string numeroTurno);
        Task<Turno> ObtenerProximoTurnoAsync();
        Task ActualizarEstadoTurnoAsync(int turnoId, string nuevoEstado);


    }
}
