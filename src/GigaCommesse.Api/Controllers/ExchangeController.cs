using GigaCommesse.Api.Services;
using GigaCommesse.Data;
using GigaCommesse.Data.Repositories;
using GigaCommesse.Domain.Exceptions;
using GigaCommesse.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GigaCommesse.Api.Controllers;

[ApiController]
[Route("api/exchange")]
public sealed class ExchangeController : ControllerBase
{
    private readonly ImpostazioneService _imp;
    private readonly IAuthRepository     _authRepo;
    private readonly IJwtService         _jwt;
    private readonly DbExecutor          _db;

    public ExchangeController(ImpostazioneService imp, IAuthRepository authRepo,
                              IJwtService jwt, DbExecutor db)
        => (_imp, _authRepo, _jwt, _db) = (imp, authRepo, jwt, db);

    public sealed record GenerateRequest(string TargetApp);
    public sealed record ValidateRequest(string Code);

    // DTO di ritorno delle SP (1 RS con Status + payload).
    // Classi get/set: obbligatorio per la reflection di SpSingletonAsync.
    public sealed class ExchangeGeneraDto
    {
        public int       Status    { get; set; }
        public string?   Messaggio { get; set; }
        public string?   Code      { get; set; }
        public DateTime? Scadenza  { get; set; }
    }
    public sealed class ExchangeValidaDto
    {
        public int     Status      { get; set; }
        public string? Messaggio   { get; set; }
        public string? Token       { get; set; }
        public int?    OperatoreId { get; set; }
        public string? TargetApp   { get; set; }
    }

    // fallback se sso.code_durata_sec non e' configurato; non deve essere piu' permissivo del reale.
    private const int DurataDefaultSec = 60;

    // GENERATE — [Authorize]: la sessione viva chiede un code per rimbalzare verso TargetApp.
    [HttpPost("generate")]
    [Authorize]
    public async Task<IActionResult> Generate([FromBody] GenerateRequest req, CancellationToken ct)
    {
        var tokenSessione = HttpContext.User.FindFirst("giga-token")?.Value;
        if (string.IsNullOrWhiteSpace(tokenSessione))
            return Unauthorized(new { errore = "Sessione assente nel token" });

        // forma B: il C# risolve la durata nel contesto della sessione; la SP esegue.
        var durataRaw = await _imp.GetValoreAsync("sso.code_durata_sec", ct);
        var durataSec = int.TryParse(durataRaw, out var d) && d > 0 ? d : DurataDefaultSec;
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();

        try
        {
            var esito = await _db.SpSingletonAsync<ExchangeGeneraDto>(
                "AUTH.sp_Exchange_Genera",
                new { Token = tokenSessione, TargetApp = req.TargetApp, DurataSec = durataSec, Ip = ip },
                silent: true, ct: ct);

            if (esito?.Code is null)
                return StatusCode(500, new { errore = "Generazione code fallita" });

            return Ok(new { code = esito.Code, scadenza = esito.Scadenza });
        }
        catch (SpStatusException ex)
        {
            return BadRequest(new { errore = ex.Message });
        }
    }

    // VALIDATE — [AllowAnonymous]: la faccia non ha ancora un JWT; lo ottiene consumando il code (monouso).
    [HttpPost("validate")]
    [AllowAnonymous]
    public async Task<IActionResult> Validate([FromBody] ValidateRequest req, CancellationToken ct)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();

        // 1) valida il code (monouso atomico lato SP) → Token di sessione
        ExchangeValidaDto esito;
        try
        {
            esito = await _db.SpSingletonAsync<ExchangeValidaDto>(
                "AUTH.sp_Exchange_Valida",
                new { Code = req.Code, Ip = ip },
                silent: true, ct: ct)
                ?? throw new SpStatusException(-1, "Code non valido");
        }
        catch (SpStatusException)
        {
            return Unauthorized(new { errore = "Code non valido" });
        }

        if (esito.Token is null)
            return Unauthorized(new { errore = "Code non valido" });

        // 2) ricostruisci identita' + policy; i permessi non entrano nel JWT (TokenPrincipalProvider li ricarica)
        try
        {
            var (sessione, _) = await _authRepo.GetSessioneAsync(esito.Token);
            var policy        = sessione.IdentitaId.HasValue
                ? await _authRepo.GetPolicyAuthAsync(sessione.IdentitaId.Value)
                : null;
            var authLevel     = policy?.LivelloEffettivo ?? "otp";
            var jwt           = _jwt.GeneraToken(sessione, esito.Token, ip, authLevel);
            // gigatoken: session token grezzo (giga-token) per le facce IN-PROCESS co-locate con Api/DB (es. Web/atom in C1).
            // Le facce SEPARATE (solo HTTP+Bearer) NON lo usano: ricostruiscono l'identita' dal JWT. Affordance transitoria.
            return Ok(new { token = jwt, gigatoken = esito.Token });
        }
        catch (SpStatusException)
        {
            return Unauthorized(new { errore = "Sessione non valida" });
        }
    }
}
