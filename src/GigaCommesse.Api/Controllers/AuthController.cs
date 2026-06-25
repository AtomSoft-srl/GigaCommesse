using GigaCommesse.Api.Services;
using GigaCommesse.Services;
using Microsoft.AspNetCore.Mvc;

namespace GigaCommesse.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly IAuthService _auth;
    private readonly IJwtService  _jwt;

    public AuthController(IAuthService auth, IJwtService jwt)
    {
        _auth = auth;
        _jwt  = jwt;
    }

    public sealed record RichiediOtpRequest(string Email);
    public sealed record VerificaOtpRequest(string Email, string Codice);

    /// <summary>Passo 1 del login: invia l'OTP all'email.</summary>
    [HttpPost("richiedi-otp")]
    public async Task<IActionResult> RichiediOtp([FromBody] RichiediOtpRequest req)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        var (ok, _status, errore) = await _auth.RichiediOtpAsync(req.Email, ip);
        if (!ok)
            return BadRequest(new { errore });
        return Ok(new { ok = true });
    }

    /// <summary>Passo 2 del login: verifica l'OTP e, se valido, ritorna il JWT firmato.</summary>
    [HttpPost("verifica-otp")]
    public async Task<IActionResult> VerificaOtp([FromBody] VerificaOtpRequest req)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        var (ok, errore, dati) = await _auth.VerificaOtpECaricaAsync(req.Email, req.Codice, ip);
        if (!ok || dati is null)
            return Unauthorized(new { errore });

        var jwt = _jwt.GeneraToken(dati.Sessione, dati.TokenSessione, ip, dati.AuthLevel);
        return Ok(new { token = jwt });
    }
}
