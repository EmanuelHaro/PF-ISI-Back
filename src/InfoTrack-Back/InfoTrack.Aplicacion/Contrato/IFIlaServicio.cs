using InfoTrack.Dominio.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InfoTrack.Aplicacion.Contrato
{
    public interface IFilaServicio
    {
        Task<Turno> AgregarTurnoAFila(double? legajo, int tipoDeTramite, string? deviceId, string? nombreAlumno = null, string? carreraAlumno = null, string? comisionAlumno = null);

        Task<List<FilaVirtual>> ObtenerFila();

        Task<bool> EliminarTurnoDeFila(int IdfilaVirtual);

        Task<Turno> AtenderTurno(int idTurno);
        Task<Turno?> ObtenerTurnoEnVentanilla();
        Task<Turno> FinalizarAtencion();
        Task<Turno> CancelarTurno(int idTurno, string? motivoCancelacion);
        Task<Turno> CancelarTurnoPorPublicToken(string publicToken, string? motivoCancelacion = null);
        Task<int> CantidadPersonasAdelanteAsync(int idTurno);
        Task<int> CantidadPersonasAdelantePorPublicTokenAsync(string publicToken);

        Task<int> ObtenerEstadoTurno(int idTurno);

        Task<bool> ActualizarTelefonoTurno(int idTurno, string? telefono);
        Task<bool> ActualizarTelefonoTurnoPorPublicToken(string publicToken, string? telefono);
        Task<bool> LegajoDisponibleAsync(double legajo);
    }
}
