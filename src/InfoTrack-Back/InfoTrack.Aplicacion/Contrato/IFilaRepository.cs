using InfoTrack.Dominio.Models;

namespace InfoTrack.Aplicacion.Contrato;

public interface IFilaRepository
{
    Task<List<FilaVirtual>> ObtenerFilaAsync();
    Task<FilaVirtual?> ObtenerFilaEnAtencionAsync();
    Task<FilaVirtual?> ObtenerFilaPorLegajoAsync(double? legajo);
    Task<FilaVirtual?> ObtenerFilaPorDeviceIdAsync(string deviceId);
    Task<FilaVirtual?> ObtenerPorTurnoIdAsync(int idTurno);

    Task<FilaVirtual> CrearAsync(int idTurno);
    Task<bool> EliminarAsync(int idFilaVirtual);
}
