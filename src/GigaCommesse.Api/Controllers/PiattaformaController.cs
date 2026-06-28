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

    // Risolve il tenant SSO dall'host (door-check di Web.Auth, via HTTP — la faccia non tocca il DB).
    // Il query-param 'returnId' resta invariato (contratto con Web.Auth); il suo VALORE e' ora un host.
    // Wrapper su AUTH.sp_TenantDominio_Risolvi: rs DATI + rs STATO (Pattern A).
    // 50301 = host non ammesso → 404. Messaggio HTTP neutro (testo UX e' di Web.Auth).
    [HttpGet("sso-return")]
    [AllowAnonymous]
    public async Task<IActionResult> SsoReturn([FromQuery] string? returnId, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(returnId))
            return BadRequest(new { errore = "returnId richiesto" });

        TenantDominioDto? dest;
        try
        {
            // NON silent: voglio distinguere 50301 (atteso) da errori veri.
            dest = await _db.QueryMultipleAsync<TenantDominioDto?>(
                "AUTH.sp_TenantDominio_Risolvi",
                new { Host = returnId },                   // il valore di returnId E' l'host
                async grid =>
                {
                    var riga = await grid.ReadFirstOrDefaultAsync<TenantDominioDto>();
                    if (grid.IsConsumed)
                    {
                        // error-path: SP ha emesso solo il contract (1 RS).
                        // (Status/Messaggio popolati, Dominio/CallbackUrl vuoti). Rilancia.
                        throw new SpStatusException(riga?.Status ?? -1, riga?.Messaggio);
                    }
                    await _db.CheckContractAsync(grid);  // rs1 = contract; Status!=0 → SpStatusException
                    return riga;
                },
                ct: ct);
        }
        catch (SpStatusException ex) when (ex.Status == 50301)
        {
            // host non registrato o disattivato: caso ATTESO, non un errore tecnico.
            return NotFound(new { errore = "Destinazione SSO non ammessa" });
        }

        if (dest is null)
            return NotFound(new { errore = "Destinazione SSO non ammessa" });

        // CallbackUrl + TargetApp = consumati dal tubo SSO (Accesso.razor.RimbalzaAsync), INVARIATO.
        // TenantId + ContestoId = innesto AvviaSessione (prossimo pezzo).
        return Ok(new {
            returnId    = dest.Dominio,
            callbackUrl = dest.CallbackUrl,
            targetApp   = dest.TargetApp,
            tenantId    = dest.TenantId,
            contestoId  = dest.ContestoId,
        });
    }
}
