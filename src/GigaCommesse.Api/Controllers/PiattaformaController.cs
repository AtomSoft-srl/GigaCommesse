using GigaCommesse.Data;
using GigaCommesse.Domain.Exceptions;
using GigaCommesse.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GigaCommesse.Api.Controllers;

[ApiController]
[Route("api/piattaforma")]
public sealed class PiattaformaController : ControllerBase
{
    private readonly ImpostazioneService _imp;
    private readonly VersioneService     _ver;
    private readonly DbExecutor          _db;
    public PiattaformaController(ImpostazioneService imp, VersioneService ver, DbExecutor db)
        => (_imp, _ver, _db) = (imp, ver, db);

    // BRANDING pre-login (pubblico). Stessa risoluzione che oggi fa Accesso.razor in-process,
    // ora esposta perche' le facce separate (Web.Auth, my, collaboratori) non hanno DB proprio.
    [HttpGet("branding")]
    [AllowAnonymous]
    public async Task<IActionResult> Branding(CancellationToken ct)
    {
        var voci  = await _imp.GetBrandingPubblicoAsync(ct);
        var dizio = voci.ToDictionary(v => v.Chiave, v => v.Valore, StringComparer.OrdinalIgnoreCase);

        string? Val(string k) => dizio.TryGetValue(k, out var v) ? v : null;

        // regola di business: logo.login ha precedenza; fallback logo.aziendale
        var logoUrl              = !string.IsNullOrWhiteSpace(Val("logo.login")) ? Val("logo.login") : Val("logo.aziendale");
        var otpIntervalloSecondi = Val("otp.intervallo_secondi");
        var tema                 = Val("tema.default");
        var versione             = await _ver.GetCorrenteAsync(ct);

        return Ok(new { logoUrl, otpIntervalloSecondi, tema, versione });
    }

    // Risolve la return-whitelist SSO (door-check di Web.Auth, via HTTP — la faccia non tocca il DB).
    // Wrapper su AUTH.sp_SsoReturn_Risolvi: rs DATI (0/1 riga) + rs STATO (Status/Messaggio).
    // 50301 = destinazione non ammessa → 404 (risorsa non trovata, NON 401/500). Messaggio HTTP neutro;
    // il testo UX "non ammessa" e' di Web.Auth (gerarchia di visibilita': una verita', N proiezioni).
    [HttpGet("sso-return")]
    [AllowAnonymous]
    public async Task<IActionResult> SsoReturn([FromQuery] string? returnId, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(returnId))
            return BadRequest(new { errore = "returnId richiesto" });

        SsoReturnDto? dest;
        try
        {
            // NON silent: voglio distinguere 50301 (atteso) da errori veri. silent appiattirebbe tutto a null.
            dest = await _db.QueryMultipleAsync<SsoReturnDto?>(
                "AUTH.sp_SsoReturn_Risolvi",
                new { ReturnId = returnId },
                async grid =>
                {
                    var riga = await grid.ReadFirstOrDefaultAsync<SsoReturnDto>();
                    if (grid.IsConsumed)
                    {
                        // error-path: SP ha emesso solo il contract (1 RS). Dapper lo ha mappato in riga
                        // (Status/Messaggio popolati, ReturnId/CallbackUrl/TargetApp vuoti). Rilancia.
                        throw new SpStatusException(riga?.Status ?? -1, riga?.Messaggio);
                    }
                    await _db.CheckContractAsync(grid);  // rs1 = contract; Status!=0 → SpStatusException
                    return riga;
                },
                ct: ct);
        }
        catch (SpStatusException ex) when (ex.Status == 50301)
        {
            // destinazione non in whitelist o disattivata: caso ATTESO, non un errore tecnico.
            return NotFound(new { errore = "Destinazione SSO non ammessa" });
        }
        // altri SpStatusException (es. 50001) emergono — non mascherati da 404.

        if (dest is null)
            return NotFound(new { errore = "Destinazione SSO non ammessa" });

        return Ok(new { returnId = dest.ReturnId, callbackUrl = dest.CallbackUrl, targetApp = dest.TargetApp });
    }
}
