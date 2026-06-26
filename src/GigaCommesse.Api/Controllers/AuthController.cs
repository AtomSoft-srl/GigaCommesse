using GigaCommesse.Api.Services;
using GigaCommesse.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GigaCommesse.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly IAuthService _auth;
    private readonly IJwtService  _jwt;

    public AuthController(IAuthService auth, IJwtService jwt) { _auth = auth; _jwt = jwt; }

    public sealed record RichiediOtpRequest(string Email);
    public sealed record VerificaOtpRequest(string Email, string Codice);

    // IP reale dell'utente. Quando la chiamata arriva da una faccia separata (Web.Auth) o da un proxy noto
    // (Traefik), l'IP vero viaggia in X-Forwarded-For; server-to-server senza header -> RemoteIpAddress (127.0.0.1).
    // NOTA SICUREZZA (faro 1397, appuntamento deploy): in rete distribuita fidarsi di X-Forwarded-For SOLO da
    // sorgenti note (proxy/Web.Auth), mai da internet diretto. In dev co-locato si legge e basta.
    private string? IpUtente()
    {
        var fwd = Request.Headers["X-Forwarded-For"].ToString();
        if (!string.IsNullOrWhiteSpace(fwd))
            return fwd.Split(',')[0].Trim();   // primo hop = client originale
        return HttpContext.Connection.RemoteIpAddress?.ToString();
    }

    [HttpPost("richiedi-otp")]
    public async Task<IActionResult> RichiediOtp([FromBody] RichiediOtpRequest req)
    {
        var ip = IpUtente();
        var (ok, status, errore) = await _auth.RichiediOtpAsync(req.Email, ip);
        if (!ok)
            // 50029 = richiesta troppo ravvicinata. Il numero resta MURATO nell'Api: esponiamo il SIGNIFICATO.
            // Il client conosce l'intervallo dal branding (otp.intervallo_secondi) e ricostruisce il cooldown.
            return BadRequest(new { errore, cooldown = status == 50029 });
        return Ok(new { ok = true });
    }

    [HttpPost("verifica-otp")]
    public async Task<IActionResult> VerificaOtp([FromBody] VerificaOtpRequest req)
    {
        var ip = IpUtente();
        var (ok, errore, dati) = await _auth.VerificaOtpECaricaAsync(req.Email, req.Codice, ip);
        if (!ok || dati is null)
            return Unauthorized(new { errore });
        var jwt = _jwt.GeneraToken(dati.Sessione, dati.TokenSessione, ip, dati.AuthLevel);
        return Ok(new { token = jwt });
    }
}
