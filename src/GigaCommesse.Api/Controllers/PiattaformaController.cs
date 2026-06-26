using GigaCommesse.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GigaCommesse.Api.Controllers;

[ApiController]
[Route("api/piattaforma")]
public sealed class PiattaformaController : ControllerBase
{
    private readonly ImpostazioneService _imp;
    private readonly VersioneService _ver;
    public PiattaformaController(ImpostazioneService imp, VersioneService ver)
        => (_imp, _ver) = (imp, ver);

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
}
