using InfoTrack.Aplicacion.Contrato;
using InfoTrack.Dominio.Models;
using InfoTrack.Infraestructura.Persistence;
using InfoTrack.Infraestructura.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace InfoTrack.Infraestructura.Servicio;

public class TurnoRepository : ITurnoRepository
{
    private readonly DBInfotrackContext _dbContext;

    public TurnoRepository(DBInfotrackContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Turno> CrearAsync(Turno turno)
    {
        var entity = new TurnoDTO
        {
            NombreTurno = turno.NombreTurno,
            PublicToken = string.IsNullOrWhiteSpace(turno.PublicToken) ? Guid.NewGuid().ToString("N") : turno.PublicToken,
            DeviceId = turno.DeviceId,
            Legajo = turno.Legajo ?? 0,
            FechaDeCreacion = turno.FechaDeCreacion,
            FechaUltimaModificacion = turno.FechaUltimaModificacion,
            IdEstadoTurno = turno.IdEstadoTurno,
            IdTramite = turno.IdTramite,
            MotivoCancelacion = turno.MotivoCancelacion,
            Telefono = turno.Telefono,
            NombreCompletoAlumno = turno.NombreCompletoAlumno,
            CarreraAlumno = turno.CarreraAlumno,
            ComisionAlumno = turno.ComisionAlumno
        };

        _dbContext.Turnos.Add(entity);
        await _dbContext.SaveChangesAsync();

        // Return hydrated domain model (includes Tramite/EstadoTurno).
        var created = await _dbContext.Turnos
            .AsNoTracking()
            .Include(t => t.Tramite)
            .Include(t => t.EstadoTurno)
            .FirstAsync(t => t.IdTurno == entity.IdTurno);

        return Map(created);
    }

    public async Task<Turno?> ObtenerPorIdAsync(int idTurno)
    {
        var entity = await _dbContext.Turnos
            .AsNoTracking()
            .Include(t => t.Tramite)
            .Include(t => t.EstadoTurno)
            .FirstOrDefaultAsync(t => t.IdTurno == idTurno);

        return entity == null ? null : Map(entity);
    }

    public async Task<Turno?> ObtenerPorPublicTokenAsync(string publicToken)
    {
        if (string.IsNullOrWhiteSpace(publicToken)) return null;

        var entity = await _dbContext.Turnos
            .AsNoTracking()
            .Include(t => t.Tramite)
            .Include(t => t.EstadoTurno)
            .FirstOrDefaultAsync(t => t.PublicToken == publicToken);

        return entity == null ? null : Map(entity);
    }

    public async Task<List<Turno>> ObtenerTodosAsync()
    {
        var entities = await _dbContext.Turnos
            .AsNoTracking()
            .Include(t => t.Tramite)
            .Include(t => t.EstadoTurno)
            .ToListAsync();

        return entities.Select(Map).ToList();
    }

    public async Task<List<Turno>> ObtenerPendientesAsync()
    {
        var entities = await _dbContext.Turnos
            .AsNoTracking()
            .Where(t => t.IdEstadoTurno == (int)IdEstadoTurno.Pendiente)
            .Include(t => t.Tramite)
            .Include(t => t.EstadoTurno)
            .ToListAsync();

        return entities.Select(Map).ToList();
    }

    public async Task<Turno?> ObtenerProximoPendienteAsync()
    {
        var entity = await _dbContext.Turnos
            .AsNoTracking()
            .Where(t => t.IdEstadoTurno == (int)IdEstadoTurno.Pendiente)
            .OrderBy(t => t.FechaDeCreacion)
            .Include(t => t.Tramite)
            .Include(t => t.EstadoTurno)
            .FirstOrDefaultAsync();

        return entity == null ? null : Map(entity);
    }

    public async Task<Turno?> ObtenerUltimoTurnoEnRangoUtcAsync(DateTime inicioUtc, DateTime finUtcExclusivo)
    {
        var entity = await _dbContext.Turnos
            .AsNoTracking()
            .Where(t => t.FechaDeCreacion >= inicioUtc && t.FechaDeCreacion < finUtcExclusivo)
            // Only consider valid turno codes like "A01" to avoid crashing the generator when legacy/test
            // rows contain arbitrary strings (e.g. "UTCTEST").
            .Where(t => t.NombreTurno != null
                        && t.NombreTurno.Length == 3
                        && EF.Functions.Like(t.NombreTurno, "[A-Z][0-9][0-9]"))
            .OrderByDescending(t => t.FechaDeCreacion)
            .FirstOrDefaultAsync();

        return entity == null ? null : Map(entity);
    }

    public async Task<int> CantidadPersonasAdelanteAsync(int idTurno)
    {
        var turno = await _dbContext.Turnos.AsNoTracking().FirstOrDefaultAsync(t => t.IdTurno == idTurno);
        if (turno == null) return 0;

        return await _dbContext.Turnos
            .AsNoTracking()
            .Where(t => t.IdEstadoTurno == (int)IdEstadoTurno.Pendiente && t.FechaDeCreacion < turno.FechaDeCreacion)
            .CountAsync();
    }

    public async Task<int> CantidadPersonasAdelantePorPublicTokenAsync(string publicToken)
    {
        if (string.IsNullOrWhiteSpace(publicToken)) return 0;

        var turno = await _dbContext.Turnos
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.PublicToken == publicToken);

        if (turno == null) return 0;

        return await _dbContext.Turnos
            .AsNoTracking()
            .Where(t => t.IdEstadoTurno == (int)IdEstadoTurno.Pendiente && t.FechaDeCreacion < turno.FechaDeCreacion)
            .CountAsync();
    }

    public Task<int> ObtenerEstadoTurnoAsync(int idTurno)
    {
        return _dbContext.Turnos
            .AsNoTracking()
            .Where(t => t.IdTurno == idTurno)
            .Select(t => t.IdEstadoTurno)
            .FirstOrDefaultAsync();
    }

    public async Task<bool> ActualizarEstadoAsync(int idTurno, int idEstadoTurno, DateTime fechaUltimaModificacionUtc, string? motivoCancelacion = null)
    {
        var entity = await _dbContext.Turnos.FirstOrDefaultAsync(t => t.IdTurno == idTurno);
        if (entity == null) return false;

        entity.IdEstadoTurno = idEstadoTurno;
        entity.FechaUltimaModificacion = fechaUltimaModificacionUtc;

        if (idEstadoTurno == (int)IdEstadoTurno.Atendiendo && entity.FechaInicioAtencion == null)
        {
            entity.FechaInicioAtencion = fechaUltimaModificacionUtc;
        }

        if (!string.IsNullOrWhiteSpace(motivoCancelacion))
        {
            entity.MotivoCancelacion = motivoCancelacion;
        }


        await _dbContext.SaveChangesAsync();
        return true;
    }

    public async Task<bool> ActualizarTelefonoAsync(int idTurno, string? telefono)
    {
        var entity = await _dbContext.Turnos.FirstOrDefaultAsync(t => t.IdTurno == idTurno);
        if (entity == null) return false;

        entity.Telefono = telefono;
        await _dbContext.SaveChangesAsync();
        return true;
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
            IdEstadoTurno = dto.IdEstadoTurno,
            IdTramite = dto.IdTramite,
            Telefono = dto.Telefono,
            MotivoCancelacion = dto.MotivoCancelacion,
            NombreCompletoAlumno = entity.NombreCompletoAlumno,
            CarreraAlumno = entity.CarreraAlumno,
            ComisionAlumno = entity.ComisionAlumno,
            EstadoTurno = dto.EstadoTurno == null
                ? null
                : new EstadoTurno
                {
                    IdEstadoTurno = (IdEstadoTurno)dto.EstadoTurno.IdEstadoTurno,
                    Descripcion = dto.EstadoTurno.Descripcion,
                },
            Tramite = dto.Tramite == null
                ? null
                : new Tramite
                {
                    IdTramite = dto.Tramite.IdTramite,
                    Descripcion = dto.Tramite.Descripcion,
                },
        };
    }
}
