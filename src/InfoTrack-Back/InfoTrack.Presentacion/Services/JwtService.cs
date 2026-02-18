using InfoTrack.Aplicacion.Contrato;
using InfoTrack.Dominio.Models;
using InfoTrack.Services.Contrato;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using IConfiguration = Microsoft.Extensions.Configuration.IConfiguration;

namespace InfoTrack.Presentacion.Services;

public class JwtService : IJwtService
{
    private readonly string secretKey;
    private readonly IUsuarioServicio _usuarioServicio;

    public JwtService(IUsuarioServicio usuarioServicio, IConfiguration config)
    {
        var configuredKey = config["JwtConfig:key"];
        var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Production";
        var isDevelopment = string.Equals(environment, "Development", StringComparison.OrdinalIgnoreCase);

        if (string.IsNullOrWhiteSpace(configuredKey))
        {
            if (!isDevelopment)
            {
                throw new InvalidOperationException("Missing required configuration: JwtConfig:key");
            }

            configuredKey = "dev-super-secret-key-change-me-please-change-this-key";
        }

        secretKey = configuredKey;
        _usuarioServicio = usuarioServicio;
    }

    public async Task<string> LogIn(Usuario request)
    {
        var dbUsuario = await _usuarioServicio.Buscar(request.User, request.Password);
        if (!dbUsuario)
        {
            throw new TaskCanceledException("No se encontro el usuario");
        }

        var keyBytes = Encoding.ASCII.GetBytes(secretKey);

        var claims = new ClaimsIdentity();
        claims.AddClaim(new Claim(ClaimTypes.NameIdentifier, request.User));

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = claims,
            Expires = DateTime.UtcNow.AddHours(8),
            SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(keyBytes), SecurityAlgorithms.HmacSha256Signature)
        };

        var tokenHandler = new JwtSecurityTokenHandler();
        var tokenConfig = tokenHandler.CreateToken(tokenDescriptor);

        return tokenHandler.WriteToken(tokenConfig);
    }

    public Task<bool> ValidarToken(string token)
    {
        var tokenHandler = new JwtSecurityTokenHandler();
        var keyBytes = Encoding.ASCII.GetBytes(secretKey);

        try
        {
            tokenHandler.ValidateToken(token, new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(keyBytes),
                ValidateIssuer = false,
                ValidateAudience = false,
                ClockSkew = TimeSpan.Zero
            }, out _);

            return Task.FromResult(true);
        }
        catch
        {
            return Task.FromResult(false);
        }
    }
}
