using GigaCommesse.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GigaCommesse.Api.Controllers;

[ApiController]
[Route("api/me")]
public sealed class MeController : ControllerBase
{
    private readonly ICurrentOperatore _me;

    public MeController(ICurrentOperatore me) => _me = me;

    private static readonly string[] AreeNote =
        { "catalogo", "fatturazione", "impostazioni", "magazzino", "operatori", "personale", "tecnica", "vendita" };

    /// <summary>
    /// Identita' corrente dal token validato. Protetto: senza JWT valido → 401.
    /// `areeLeggibili`/`areeScrivibili` provano che il TokenPrincipalProvider arricchisce coi perm freschi.
    /// </summary>
    [HttpGet]
    [Authorize]
    public IActionResult Get() => Ok(new
    {
        operatoreId             = _me.OperatoreId,
        nome                    = _me.Nome,
        email                   = _me.Email,
        anagraficaId            = _me.AnagraficaId,
        tenantId                = _me.TenantId,
        isMaster                = _me.IsMaster,
        ip                      = _me.Ip,
        puoLeggereImpostazioni  = _me.PuoLeggere("impostazioni"),
        puoScrivereImpostazioni = _me.PuoScrivere("impostazioni"),
        areeLeggibili           = AreeNote.Where(a => _me.PuoLeggere(a)).ToArray(),
        areeScrivibili          = AreeNote.Where(a => _me.PuoScrivere(a)).ToArray(),
    });

    /// <summary>Controprova: l'Api risponde anche senza token. Se /api/me da' 401 ma questo da' 200,
    /// e' la protezione a scattare, non l'Api morta.</summary>
    [HttpGet("ping")]
    [AllowAnonymous]
    public IActionResult Ping() => Ok(new { ok = true });
}
