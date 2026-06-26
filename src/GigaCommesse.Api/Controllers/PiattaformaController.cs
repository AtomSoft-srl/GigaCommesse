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
        var logoUrl = await _imp.GetValorePiattaformaAsync("logo.login", ct);
        if (string.IsNullOrWhiteSpace(logoUrl))
            logoUrl = await _imp.GetValorePiattaformaAsync("logo.aziendale", ct);

        var otpIntervalloSecondi = await _imp.GetValorePiattaformaAsync("otp.intervallo_secondi", ct);
        var tema = await _imp.GetValorePiattaformaAsync("tema.default", ct); // risolto dalla radice via cascata
        var versione = await _ver.GetCorrenteAsync(ct);

        return Ok(new { logoUrl, otpIntervalloSecondi, tema, versione });
    }
}
