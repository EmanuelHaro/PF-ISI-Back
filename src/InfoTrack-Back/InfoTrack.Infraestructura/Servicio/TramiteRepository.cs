using InfoTrack.Aplicacion.Contrato;
using InfoTrack.Dominio.Models;
using InfoTrack.Infraestructura.Persistence;
using Microsoft.EntityFrameworkCore;

namespace InfoTrack.Infraestructura.Servicio;

public class TramiteRepository : ITramiteRepository
{
    private readonly DBInfotrackContext _dbContext;

    public TramiteRepository(DBInfotrackContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<List<Tramite>> ListarAsync()
    {
        var entities = await _dbContext.Tramites.AsNoTracking().ToListAsync();
        return entities
            .Select(t => new Tramite { IdTramite = t.IdTramite, Descripcion = t.Descripcion })
            .ToList();
    }

    public async Task<Tramite?> ObtenerPorIdAsync(int idTramite)
    {
        var entity = await _dbContext.Tramites.AsNoTracking().FirstOrDefaultAsync(t => t.IdTramite == idTramite);
        return entity == null ? null : new Tramite { IdTramite = entity.IdTramite, Descripcion = entity.Descripcion };
    }
}

