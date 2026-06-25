using System.Security.Claims;
using GigaCommesse.Data.Repositories;
using GigaCommesse.Services;

namespace GigaCommesse.Api.Auth;

/// <summary>
/// IPrincipalProvider per l'Api: l'identita' arriva dal JWT validato (HttpContext.User), ma i permessi
/// NON viaggiano nel token. Li carica FRESCHI da GetSessioneAsync (stessa sorgente del Web, filtrata
/// lato SQL su vPermessoOperatore) e li innesta come claim "perm", cosi' CurrentOperatoreFromClaims
/// funziona identico. Memoizzato per-richiesta (Scoped): una sola lettura sessione per richiesta.
/// </summary>
public sealed class TokenPrincipalProvider : IPrincipalProvider
{
    private readonly IHttpContextAccessor _http;
    private readonly IAuthRepository      _authRepo;
    private ClaimsPrincipal? _arricchito;   // memo per-richiesta (il provider e' Scoped)

    public TokenPrincipalProvider(IHttpContextAccessor http, IAuthRepository authRepo)
    {
        _http     = http;
        _authRepo = authRepo;
    }

    public ClaimsPrincipal? GetCurrent()
    {
        if (_arricchito is not null) return _arricchito;

        var baseUser = _http.HttpContext?.User;
        if (baseUser?.Identity?.IsAuthenticated != true) return baseUser;

        // Il token di sessione viaggia nel claim giga-token: e' la chiave per i permessi freschi.
        var tokenSessione = baseUser.FindFirst("giga-token")?.Value;
        if (string.IsNullOrEmpty(tokenSessione))
        {
            _arricchito = baseUser;
            return _arricchito;
        }

        // Carica sessione+permessi FRESCHI (stessa sorgente del Web). La sessione e' gia' nei claim
        // del JWT: ci servono solo i permessi correnti da vPermessoOperatore.
        var (_, permessi) = _authRepo.GetSessioneAsync(tokenSessione).GetAwaiter().GetResult();

        var claims = new List<Claim>(baseUser.Claims);
        foreach (var p in permessi)
        {
            if (string.IsNullOrEmpty(p.Area)) continue;
            var area = p.Area.Trim().ToLowerInvariant();
            var perm = p.Permesso?.Trim().ToUpperInvariant() ?? "";
            claims.Add(new Claim("perm", $"{area}:{perm}"));
            if (perm == "W")
                claims.Add(new Claim("perm", $"{area}:R"));   // W implica R (identico al Web)
        }

        var identity = new ClaimsIdentity(claims, baseUser.Identity.AuthenticationType);
        _arricchito = new ClaimsPrincipal(identity);
        return _arricchito;
    }
}
