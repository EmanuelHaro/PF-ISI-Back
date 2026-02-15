using InfoTrack.Dominio.Models;

namespace InfoTrack.Aplicacion.Contrato;

public interface ITramiteRepository
{
    Task<List<Tramite>> ListarAsync();
    Task<Tramite?> ObtenerPorIdAsync(int idTramite);
}

