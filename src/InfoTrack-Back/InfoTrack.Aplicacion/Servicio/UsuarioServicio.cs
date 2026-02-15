using InfoTrack.Aplicacion.Contrato;
using InfoTrack.Services.Contrato;
using InfoTrack.Utilities;

namespace InfoTrack.Services.Servicio;

public class UsuarioServicio : IUsuarioServicio
{
    private readonly IUsuarioRepository _usuarioRepository;

    public UsuarioServicio(IUsuarioRepository usuarioRepository)
    {
        _usuarioRepository = usuarioRepository;
    }

    public async Task<bool> Buscar(string nombreUsuario, string Clave)
    {
        try
        {
            var cred = await _usuarioRepository.ObtenerCredencialesPorUsernameAsync(nombreUsuario);
            if (cred is null)
            {
                return false;
            }

            if (!PasswordHasher.VerifyAndMaybeUpgrade(cred.PasswordHash, Clave, out var upgradedHash))
            {
                return false;
            }

            if (!string.IsNullOrWhiteSpace(upgradedHash))
            {
                await _usuarioRepository.ActualizarPasswordHashAsync(cred.IdUsuario, upgradedHash);
            }

            return true;
        }
        catch
        {
            return false;
        }
    }
}

