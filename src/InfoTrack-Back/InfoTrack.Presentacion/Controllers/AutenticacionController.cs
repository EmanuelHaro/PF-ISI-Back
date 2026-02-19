using InfoTrack.Aplicacion.Contrato;
using InfoTrack.Dominio.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace InfoTrack.Presentacion.Controllers;

[Route("api/[controller]")]
[ApiController]
public class AutenticacionController : ControllerBase
{
    private readonly IJwtService _jwtServicio;

    public AutenticacionController(IJwtService jwtService)
    {
        _jwtServicio = jwtService;
    }

    [HttpPost("LogIn")]
    public async Task<IActionResult> LogIn([FromBody] Usuario request)
    {
        try
        {
            if (request == null || string.IsNullOrWhiteSpace(request.User) || string.IsNullOrWhiteSpace(request.Password))
            {
                return BadRequestProblem("Body inválido: se requiere User y Password.", "AUTH_INVALID_BODY");
            }

            var tokens = await _jwtServicio.LogIn(request);
            return Ok(new { token = tokens.AccessToken, refreshToken = tokens.RefreshToken });
        }
        catch
        {
            return UnauthorizedProblem("Credenciales inválidas.", "AUTH_INVALID_CREDENTIALS");
        }
    }

    [HttpPost("Refresh")]
    public async Task<IActionResult> Refresh([FromBody] RefreshRequest request)
    {
        if (request == null || string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            return BadRequestProblem("RefreshToken es requerido.", "AUTH_REFRESH_REQUIRED");
        }

        var tokens = await _jwtServicio.Refresh(request.RefreshToken);
        if (tokens == null)
        {
            return UnauthorizedProblem("Refresh token inválido o expirado.", "AUTH_REFRESH_INVALID");
        }

        return Ok(new { token = tokens.AccessToken, refreshToken = tokens.RefreshToken });
    }

    [Authorize]
    [HttpPost("Logout")]
    public async Task<IActionResult> Logout()
    {
        var username = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(username))
        {
            return UnauthorizedProblem("Usuario no autenticado.", "AUTH_LOGOUT_UNAUTHORIZED");
        }

        await _jwtServicio.Logout(username);
        return Ok(new { ok = true });
    }

    [HttpPost("ValidarToken")]
    public async Task<IActionResult> ValidarToken([FromBody] string token)
    {
        var isValid = await _jwtServicio.ValidarToken(token);
        if (!isValid)
        {
            return Unauthorized(new { valid = false });
        }

        return Ok(new { valid = true });
    }

    private IActionResult BadRequestProblem(string detail, string errorCode)
    {
        var problem = new ProblemDetails
        {
            Title = "Bad Request",
            Detail = detail,
            Status = StatusCodes.Status400BadRequest,
            Type = "https://tools.ietf.org/html/rfc7231#section-6.5.1",
        };
        problem.Extensions["errorCode"] = errorCode;
        return BadRequest(problem);
    }

    private IActionResult UnauthorizedProblem(string detail, string errorCode)
    {
        var problem = new ProblemDetails
        {
            Title = "Unauthorized",
            Detail = detail,
            Status = StatusCodes.Status401Unauthorized,
            Type = "https://tools.ietf.org/html/rfc7235#section-3.1",
        };
        problem.Extensions["errorCode"] = errorCode;
        return Unauthorized(problem);
    }
}

public record RefreshRequest
{
    public string? RefreshToken { get; init; }
}
