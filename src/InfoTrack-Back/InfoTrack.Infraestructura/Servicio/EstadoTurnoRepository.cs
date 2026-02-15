using InfoTrack.Aplicacion.Contrato;
using InfoTrack.Dominio.Models;
using InfoTrack.Infraestructura.Persistence;
using Microsoft.EntityFrameworkCore;

namespace InfoTrack.Infraestructura.Servicio;

public class EstadoTurnoRepository : IEstadoTurnoRepository
{
    private readonly DBInfotrackContext _dbContext;

    public EstadoTurnoRepository(DBInfotrackContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<List<EstadoTurno>> ListarAsync()
    {
        var entities = await _dbContext.EstadoTurnos.AsNoTracking().ToListAsync();
        return entities
            .Select(e => new EstadoTurno { IdEstadoTurno = (IdEstadoTurno)e.IdEstadoTurno, Descripcion = e.Descripcion })
            .ToList();
    }

    public async Task<EstadoTurno?> ObtenerPorIdAsync(int idEstadoTurno)
    {
        var entity = await _dbContext.EstadoTurnos.AsNoTracking().FirstOrDefaultAsync(e => e.IdEstadoTurno == idEstadoTurno);
        return entity == null ? null : new EstadoTurno { IdEstadoTurno = (IdEstadoTurno)entity.IdEstadoTurno, Descripcion = entity.Descripcion };
    }
}

