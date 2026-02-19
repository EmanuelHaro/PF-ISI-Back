namespace InfoTrack.Aplicacion.Contrato;

public interface IRefreshTokenRepository
{
    Task<RefreshTokenRecord> CrearAsync(RefreshTokenRecord refreshToken);
    Task<RefreshTokenRecord?> ObtenerActivoPorHashAsync(string tokenHash);
    Task<bool> RevocarAsync(int idRefreshToken, DateTime revokedAtUtc, string? reason);
    Task<int> RevocarTodosPorUsuarioAsync(int idUsuario, DateTime revokedAtUtc, string? reason);
}

public class RefreshTokenRecord
{
    public int IdRefreshToken { get; set; }
    public int IdUsuario { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? RevokedAtUtc { get; set; }
    public string? RevocationReason { get; set; }
}
