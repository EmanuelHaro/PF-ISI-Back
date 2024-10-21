using InfoTrack.Dominio.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InfoTrack.Services.Contrato
{
    public interface IEstadoTurnoServicio
    {
        Task<List<EstadoTurno>> ListarEstadoTurnos();
        Task<EstadoTurno> ObtenerEstadoTurno(int idEstadoTurno);
        Task<bool> AgregarEstadoTurno(EstadoTurno EstadoTurno);
        Task<bool> ModificarEstadoTurno(int IdCodigo, EstadoTurno EstadoTurno);
        Task<bool> EliminarEstadoTurno(int idEstadoTurno);
    }
}
