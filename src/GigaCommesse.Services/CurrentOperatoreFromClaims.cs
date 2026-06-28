using System.Security.Claims;

namespace GigaCommesse.Services;

public sealed class CurrentOperatoreFromClaims : ICurrentOperatore
{
    private readonly IPrincipalProvider _principal;

    public CurrentOperatoreFromClaims(IPrincipalProvider principal) => _principal = principal;

    private ClaimsPrincipal? User => _principal.GetCurrent();

    public int OperatoreId
    {
        get
        {
            var v = User?.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier)?.Value;
            return int.TryParse(v, out var id) ? id : 0;
        }
    }

    public string? Ip           => User?.Claims.FirstOrDefault(c => c.Type == "giga-ip")?.Value;
    public string? Nome         => User?.Claims.FirstOrDefault(c => c.Type == ClaimTypes.Name)?.Value;
    public string? Email        => User?.Claims.FirstOrDefault(c => c.Type == ClaimTypes.Email)?.Value;
    public int?    AnagraficaId
    {
        get
        {
            var v = User?.Claims.FirstOrDefault(c => c.Type == "giga-anagrafica-id")?.Value;
            return int.TryParse(v, out var id) ? id : null;
        }
    }

    public int TenantId
    {
        get
        {
            var v = User?.Claims.FirstOrDefault(c => c.Type == "giga-tenant-id")?.Value;
            return int.TryParse(v, out var id) ? id : 2;   // 2=GigaSolar fallback
        }
    }

    public bool IsMaster
        => User?.Claims.FirstOrDefault(c => c.Type == "giga-is-master")?.Value == "1";

    public int? IdentitaId
    {
        get
        {
            var v = User?.Claims.FirstOrDefault(c => c.Type == "giga-identita-id")?.Value;
            return int.TryParse(v, out var id) ? id : null;
        }
    }

    public int Livello
    {
        get
        {
            var v = User?.Claims.FirstOrDefault(c => c.Type == "giga-livello")?.Value;
            return int.TryParse(v, out var id) ? id : 0;
        }
    }

    public string? AuthLevel => User?.Claims.FirstOrDefault(c => c.Type == "authlevel")?.Value;

    public bool PuoLeggere(string area) => HasPerm(area, 'R') || HasPerm(area, 'W');
    public bool PuoScrivere(string area) => HasPerm(area, 'W');

    private bool HasPerm(string area, char perm) =>
        User?.Claims.Any(c => c.Type == "perm" && c.Value == $"{area}:{perm}") ?? false;
}
