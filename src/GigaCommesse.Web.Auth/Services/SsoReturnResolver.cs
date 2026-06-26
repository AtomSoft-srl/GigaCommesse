namespace GigaCommesse.Web.Auth.Services;

public sealed class SsoReturn
{
    public string CallbackUrl { get; set; } = "";
    public string TargetApp   { get; set; } = "";
}

public sealed class SsoReturnResolver
{
    private readonly Dictionary<string, SsoReturn> _returns;

    public SsoReturnResolver(IConfiguration cfg)
    {
        var raw = cfg.GetSection("Sso:Returns").Get<Dictionary<string, SsoReturn>>()
                  ?? new Dictionary<string, SsoReturn>();
        _returns = new Dictionary<string, SsoReturn>(raw, StringComparer.OrdinalIgnoreCase);
    }

    public bool TryResolve(string? returnId, out SsoReturn dest)
    {
        dest = default!;
        return !string.IsNullOrWhiteSpace(returnId) && _returns.TryGetValue(returnId, out dest!);
    }
}
