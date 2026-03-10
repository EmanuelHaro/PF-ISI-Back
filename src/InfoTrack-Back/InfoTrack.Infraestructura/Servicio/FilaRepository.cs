using InfoTrack.Aplicacion.Contrato;
using InfoTrack.Dominio.Models;
using InfoTrack.Infraestructura.Persistence;
using InfoTrack.Infraestructura.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace InfoTrack.Infraestructura.Servicio;

public class FilaRepository : IFilaRepository
{
    private readonly DBInfotrackContext _dbContext;

    public FilaRepository(DBInfotrackContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<List<FilaVirtual>> ObtenerFilaAsync()
    {
        var entities = await _dbContext.FilasVirtuales
            .AsNoTracking()
            .Include(f => f.Turno!)
                .ThenInclude(t => t!.Tramite)
            .Include(f => f.Turno!)
                .ThenInclude(t => t!.EstadoTurno)
            .ToListAsync();

        return entities.Select(Map).ToList();
    }

    public async Task<FilaVirtual?> ObtenerFilaEnAtencionAsync()
    {
        var entity = await _dbContext.FilasVirtuales
            .AsNoTracking()
            .Include(f => f.Turno)
            .Where(f => f.Turno != null && f.Turno.IdEstadoTurno == (int)IdEstadoTurno.Atendiendo)
            .OrderByDescending(f => f.Turno!.FechaDeCreacion)
            .FirstOrDefaultAsync();

        return entity == null ? null : Map(entity);
    }

    public async Task<FilaVirtual?> ObtenerFilaPorLegajoAsync(double? legajo)
    {
        if (legajo == null) return null;

        var entity = await _dbContext.FilasVirtuales
            .AsNoTracking()
            .Include(f => f.Turno)
            .FirstOrDefaultAsync(f => f.Turno != null && f.Turno.Legajo == legajo);

        return entity == null ? null : Map(entity);
    }

    public async Task<FilaVirtual?> ObtenerFilaPorDeviceIdAsync(string deviceId)
    {
        if (string.IsNullOrWhiteSpace(deviceId)) return null;

        var entity = await _dbContext.FilasVirtuales
            .AsNoTracking()
            .Include(f => f.Turno)
            .FirstOrDefaultAsync(f => f.Turno != null && f.Turno.DeviceId == deviceId);

        return entity == null ? null : Map(entity);
    }

    public async Task<FilaVirtual?> ObtenerPorTurnoIdAsync(int idTurno)
    {
        var entity = await _dbContext.FilasVirtuales
            .AsNoTracking()
            .Include(f => f.Turno)
            .FirstOrDefaultAsync(f => f.IdTurno == idTurno);

        return entity == null ? null : Map(entity);
    }

    public async Task<FilaVirtual> CrearAsync(int idTurno)
    {
        var entity = new FilaVirtualDTO { IdTurno = idTurno };
        _dbContext.FilasVirtuales.Add(entity);
        await _dbContext.SaveChangesAsync();

        return new FilaVirtual { IdFilaVirtual = entity.IdFilaVirtual, IdTurno = entity.IdTurno };
    }

    public async Task<bool> EliminarAsync(int idFilaVirtual)
    {
        var entity = await _dbContext.FilasVirtuales.FindAsync(idFilaVirtual);
        if (entity == null) return false;

        _dbContext.FilasVirtuales.Remove(entity);
        await _dbContext.SaveChangesAsync();
        return true;
    }

    private static FilaVirtual Map(FilaVirtualDTO dto)
    {
        return new FilaVirtual
        {
            IdFilaVirtual = dto.IdFilaVirtual,
            IdTurno = dto.IdTurno,
            Turno = dto.Turno == null ? null : Map(dto.Turno),
        };
    }

    private static Turno Map(TurnoDTO dto)
    {
        return new Turno
        {
            IdTurno = dto.IdTurno,
            NombreTurno = dto.NombreTurno,
            PublicToken = dto.PublicToken,
            DeviceId = dto.DeviceId,
            Legajo = dto.Legajo,
            FechaDeCreacion = dto.FechaDeCreacion,
            FechaUltimaModificacion = dto.FechaUltimaModificacion,
            FechaInicioAtencion = dto.FechaInicioAtencion,
            MotivoCancelacion = dto.MotivoCancelacion,
            IdEstadoTurno = dto.IdEstadoTurno,
            IdTramite = dto.IdTramite,
            Telefono = dto.Telefono,
            Tramite = dto.Tramite == null ? null : new Tramite { IdTramite = dto.Tramite.IdTramite, Descripcion = dto.Tramite.Descripcion },
            EstadoTurno = dto.EstadoTurno == null ? null : new EstadoTurno { IdEstadoTurno = (IdEstadoTurno)dto.EstadoTurno.IdEstadoTurno, Descripcion = dto.EstadoTurno.Descripcion },
        };
    }
}
