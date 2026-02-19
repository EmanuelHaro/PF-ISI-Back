using InfoTrack.Aplicacion.Contrato;
using InfoTrack.Infraestructura.Persistence;
using Microsoft.EntityFrameworkCore;

namespace InfoTrack.Infraestructura.Servicio;

public class UsuarioRepository : IUsuarioRepository
{
    private readonly DBInfotrackContext _dbContext;

    public UsuarioRepository(DBInfotrackContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<UsuarioCredencial?> ObtenerCredencialesPorUsernameAsync(string username)
    {
        var entity = await _dbContext.Usuarios
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Username == username);

        return entity == null ? null : new UsuarioCredencial(entity.IdUsuario, entity.Username, entity.Contraseña);
    }

    public async Task<UsuarioCredencial?> ObtenerCredencialesPorIdAsync(int idUsuario)
    {
        var entity = await _dbContext.Usuarios
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.IdUsuario == idUsuario);

        return entity == null ? null : new UsuarioCredencial(entity.IdUsuario, entity.Username, entity.Contraseña);
    }

    public async Task<bool> ActualizarPasswordHashAsync(int idUsuario, string passwordHash)
    {
        var entity = await _dbContext.Usuarios.FirstOrDefaultAsync(u => u.IdUsuario == idUsuario);
        if (entity == null) return false;

        entity.Contraseña = passwordHash;
        await _dbContext.SaveChangesAsync();
        return true;
    }
}
