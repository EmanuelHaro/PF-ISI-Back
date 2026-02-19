using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using InfoTrack.Aplicacion.Contrato;
using InfoTrack.Dominio.Models;
using InfoTrack.Services.Contrato;
using Microsoft.IdentityModel.Tokens;
using IConfiguration = Microsoft.Extensions.Configuration.IConfiguration;

namespace InfoTrack.Presentacion.Services;

public class JwtService : IJwtService
{
    private readonly string _secretKey;
    private readonly IUsuarioServicio _usuarioServicio;
    private readonly IUsuarioRepository _usuarioRepository;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly int _accessTokenMinutes;
    private readonly int _refreshTokenDays;

    public JwtService(
        IUsuarioServicio usuarioServicio,
        IUsuarioRepository usuarioRepository,
        IRefreshTokenRepository refreshTokenRepository,
        IConfiguration config)
    {
        var configuredKey = config["JwtConfig:key"];
        if (string.IsNullOrWhiteSpace(configuredKey))
        {
            throw new InvalidOperationException("Missing required configuration: JwtConfig:key");
        }

        _secretKey = configuredKey;
        _usuarioServicio = usuarioServicio;
        _usuarioRepository = usuarioRepository;
        _refreshTokenRepository = refreshTokenRepository;
        _accessTokenMinutes = config.GetValue<int?>("JwtConfig:AccessTokenMinutes") ?? 30;
        _refreshTokenDays = config.GetValue<int?>("JwtConfig:RefreshTokenDays") ?? 7;
    }

    public async Task<AuthTokens> LogIn(Usuario request)
    {
        var validUser = await _usuarioServicio.Buscar(request.User, request.Password);
        if (!validUser)
        {
            throw new TaskCanceledException("Credenciales inválidas.");
        }

        var cred = await _usuarioRepository.ObtenerCredencialesPorUsernameAsync(request.User);
        if (cred == null)
        {
            throw new TaskCanceledException("Credenciales inválidas.");
        }

        var accessToken = BuildAccessToken(cred.Username, cred.IdUsuario);
        var refreshToken = await CreateAndStoreRefreshTokenAsync(cred.IdUsuario);

        return new AuthTokens
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
        };
    }

    public async Task<AuthTokens?> Refresh(string refreshToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken)) return null;

        var tokenHash = HashToken(refreshToken);
        var record = await _refreshTokenRepository.ObtenerActivoPorHashAsync(tokenHash);
        if (record == null) return null;

        var cred = await _usuarioRepository.ObtenerCredencialesPorIdAsync(record.IdUsuario);

        if (cred == null || cred.IdUsuario != record.IdUsuario)
        {
            await _refreshTokenRepository.RevocarAsync(record.IdRefreshToken, DateTime.UtcNow, "Usuario no resuelto.");
            return null;
        }

        await _refreshTokenRepository.RevocarAsync(record.IdRefreshToken, DateTime.UtcNow, "Refresh rotado.");

        var newAccessToken = BuildAccessToken(cred.Username, cred.IdUsuario);
        var newRefreshToken = await CreateAndStoreRefreshTokenAsync(cred.IdUsuario);

        return new AuthTokens
        {
            AccessToken = newAccessToken,
            RefreshToken = newRefreshToken,
        };
    }

    public async Task<bool> Logout(string username)
    {
        if (string.IsNullOrWhiteSpace(username)) return false;
        var cred = await _usuarioRepository.ObtenerCredencialesPorUsernameAsync(username);
        if (cred == null) return false;

        await _refreshTokenRepository.RevocarTodosPorUsuarioAsync(cred.IdUsuario, DateTime.UtcNow, "Logout explícito.");
        return true;
    }

    public Task<bool> ValidarToken(string token)
    {
        var tokenHandler = new JwtSecurityTokenHandler();
        var keyBytes = Encoding.ASCII.GetBytes(_secretKey);

        try
        {
            tokenHandler.ValidateToken(token, new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(keyBytes),
                ValidateIssuer = false,
                ValidateAudience = false,
                ClockSkew = TimeSpan.Zero,
            }, out _);

            return Task.FromResult(true);
        }
        catch
        {
            return Task.FromResult(false);
        }
    }

    private string BuildAccessToken(string username, int userId)
    {
        var keyBytes = Encoding.ASCII.GetBytes(_secretKey);
        var claims = new ClaimsIdentity();
        claims.AddClaim(new Claim(ClaimTypes.NameIdentifier, username));
        claims.AddClaim(new Claim("uid", userId.ToString()));

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = claims,
            Expires = DateTime.UtcNow.AddMinutes(_accessTokenMinutes),
            SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(keyBytes), SecurityAlgorithms.HmacSha256Signature),
        };

        var tokenHandler = new JwtSecurityTokenHandler();
        var tokenConfig = tokenHandler.CreateToken(tokenDescriptor);
        return tokenHandler.WriteToken(tokenConfig);
    }

    private async Task<string> CreateAndStoreRefreshTokenAsync(int userId)
    {
        var refreshToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        var record = new RefreshTokenRecord
        {
            IdUsuario = userId,
            TokenHash = HashToken(refreshToken),
            CreatedAtUtc = DateTime.UtcNow,
            ExpiresAtUtc = DateTime.UtcNow.AddDays(_refreshTokenDays),
        };

        await _refreshTokenRepository.CrearAsync(record);
        return refreshToken;
    }

    private static string HashToken(string token)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(token));
        return Convert.ToHexString(bytes);
    }

}
