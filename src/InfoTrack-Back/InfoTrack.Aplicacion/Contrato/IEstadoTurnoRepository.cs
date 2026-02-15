using InfoTrack.Dominio.Models;

namespace InfoTrack.Aplicacion.Contrato;

public interface IEstadoTurnoRepository
{
    Task<List<EstadoTurno>> ListarAsync();
    Task<EstadoTurno?> ObtenerPorIdAsync(int idEstadoTurno);
}

