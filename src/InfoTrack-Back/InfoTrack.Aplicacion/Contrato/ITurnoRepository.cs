using InfoTrack.Dominio.Models;

namespace InfoTrack.Aplicacion.Contrato;

public interface ITurnoRepository
{
    Task<Turno> CrearAsync(Turno turno);
    Task<Turno?> ObtenerPorIdAsync(int idTurno);
    Task<Turno?> ObtenerPorPublicTokenAsync(string publicToken);
    Task<List<Turno>> ObtenerTodosAsync();
    Task<List<Turno>> ObtenerPendientesAsync();
    Task<Turno?> ObtenerProximoPendienteAsync();
    Task<Turno?> ObtenerUltimoTurnoEnRangoUtcAsync(DateTime inicioUtc, DateTime finUtcExclusivo);

    Task<int> CantidadPersonasAdelanteAsync(int idTurno);
    Task<int> CantidadPersonasAdelantePorPublicTokenAsync(string publicToken);
    Task<int> ObtenerEstadoTurnoAsync(int idTurno);

    Task<bool> ActualizarEstadoAsync(int idTurno, int idEstadoTurno, DateTime fechaUltimaModificacionUtc, string? motivoCancelacion = null);
    Task<bool> ActualizarTelefonoAsync(int idTurno, string? telefono);
}
