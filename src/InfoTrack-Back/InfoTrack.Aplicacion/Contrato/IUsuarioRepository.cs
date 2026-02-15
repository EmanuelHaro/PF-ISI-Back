namespace InfoTrack.Aplicacion.Contrato;

public interface IUsuarioRepository
{
    Task<UsuarioCredencial?> ObtenerCredencialesPorUsernameAsync(string username);
    Task<bool> ActualizarPasswordHashAsync(int idUsuario, string passwordHash);
}

public record UsuarioCredencial(int IdUsuario, string Username, string PasswordHash);

