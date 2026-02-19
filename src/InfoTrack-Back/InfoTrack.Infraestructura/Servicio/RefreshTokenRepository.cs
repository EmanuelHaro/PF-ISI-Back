using InfoTrack.Aplicacion.Contrato;
using InfoTrack.Infraestructura.Persistence;
using InfoTrack.Infraestructura.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace InfoTrack.Infraestructura.Servicio;

public class RefreshTokenRepository : IRefreshTokenRepository
{
    private readonly DBInfotrackContext _dbContext;

    public RefreshTokenRepository(DBInfotrackContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<RefreshTokenRecord> CrearAsync(RefreshTokenRecord refreshToken)
    {
        var entity = new RefreshTokenDTO
        {
            IdUsuario = refreshToken.IdUsuario,
            TokenHash = refreshToken.TokenHash,
            ExpiresAtUtc = refreshToken.ExpiresAtUtc,
            CreatedAtUtc = refreshToken.CreatedAtUtc,
            RevokedAtUtc = refreshToken.RevokedAtUtc,
            RevocationReason = refreshToken.RevocationReason,
        };

        _dbContext.Set<RefreshTokenDTO>().Add(entity);
        await _dbContext.SaveChangesAsync();

        refreshToken.IdRefreshToken = entity.IdRefreshToken;
        return refreshToken;
    }

    public async Task<RefreshTokenRecord?> ObtenerActivoPorHashAsync(string tokenHash)
    {
        var entity = await _dbContext.Set<RefreshTokenDTO>()
            .AsNoTracking()
            .FirstOrDefaultAsync(r =>
                r.TokenHash == tokenHash &&
                r.RevokedAtUtc == null &&
                r.ExpiresAtUtc > DateTime.UtcNow);

        if (entity == null) return null;

        return Map(entity);
    }

    public async Task<bool> RevocarAsync(int idRefreshToken, DateTime revokedAtUtc, string? reason)
    {
        var entity = await _dbContext.Set<RefreshTokenDTO>()
            .FirstOrDefaultAsync(r => r.IdRefreshToken == idRefreshToken);

        if (entity == null || entity.RevokedAtUtc != null) return false;

        entity.RevokedAtUtc = revokedAtUtc;
        entity.RevocationReason = reason;
        await _dbContext.SaveChangesAsync();
        return true;
    }

    public async Task<int> RevocarTodosPorUsuarioAsync(int idUsuario, DateTime revokedAtUtc, string? reason)
    {
        var entities = await _dbContext.Set<RefreshTokenDTO>()
            .Where(r => r.IdUsuario == idUsuario && r.RevokedAtUtc == null)
            .ToListAsync();

        if (entities.Count == 0) return 0;

        foreach (var entity in entities)
        {
            entity.RevokedAtUtc = revokedAtUtc;
            entity.RevocationReason = reason;
        }

        await _dbContext.SaveChangesAsync();
        return entities.Count;
    }

    private static RefreshTokenRecord Map(RefreshTokenDTO dto)
    {
        return new RefreshTokenRecord
        {
            IdRefreshToken = dto.IdRefreshToken,
            IdUsuario = dto.IdUsuario,
            TokenHash = dto.TokenHash,
            ExpiresAtUtc = dto.ExpiresAtUtc,
            CreatedAtUtc = dto.CreatedAtUtc,
            RevokedAtUtc = dto.RevokedAtUtc,
            RevocationReason = dto.RevocationReason,
        };
    }
}
