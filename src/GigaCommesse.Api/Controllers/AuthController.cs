using GigaCommesse.Api.Services;
using GigaCommesse.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GigaCommesse.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly IAuthService      _auth;
    private readonly IJwtService       _jwt;
    private readonly ICurrentOperatore _me;

    public AuthController(IAuthService auth, IJwtService jwt, ICurrentOperatore me)
    {
        _auth = auth;
        _jwt  = jwt;
        _me   = me;
    }

    public sealed record RichiediOtpRequest(string Email);
    public sealed record VerificaOtpRequest(string Email, string Codice);
    public sealed class  VerificaPasswordRequest { public string Email    { get; set; } = ""; public string Password { get; set; } = ""; }
    public sealed class  ImpostaPasswordRequest  { public string Password { get; set; } = ""; }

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

    // Mirror esatto di verifica-otp: stessa forma, stessa risposta JWT.
    [HttpPost("verifica-password")]
    [AllowAnonymous]
    public async Task<IActionResult> VerificaPassword([FromBody] VerificaPasswordRequest req)
    {
        var ip = IpUtente();
        var (ok, errore, dati) = await _auth.VerificaPasswordECaricaAsync(req.Email, req.Password, ip);
        if (!ok || dati is null)
            return Unauthorized(new { errore });
        var jwt = _jwt.GeneraToken(dati.Sessione, dati.TokenSessione, ip, dati.AuthLevel);
        return Ok(new { token = jwt });
    }

    // Self-service: imposta la password dell'identità corrente (come MeController legge ICurrentOperatore).
    [HttpPost("imposta-password")]
    [Authorize]
    public async Task<IActionResult> ImpostaPassword([FromBody] ImpostaPasswordRequest req)
    {
        var identitaId = _me.IdentitaId;   // stesso pattern di MeController: _me.OperatoreId, _me.Nome, ecc.
        if (identitaId is null) return Unauthorized();
        var (ok, errore) = await _auth.ImpostaPasswordAsync(identitaId.Value, req.Password, IpUtente());
        if (!ok) return BadRequest(new { errore });
        return Ok(new { messaggio = "Password impostata." });
    }
}
