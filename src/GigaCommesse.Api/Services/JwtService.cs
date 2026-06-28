using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using GigaCommesse.Domain.Dtos;
using Microsoft.IdentityModel.Tokens;

namespace GigaCommesse.Api.Services;

public sealed class JwtService : IJwtService
{
    private const string EnvChiave = "GIGA_JWT_SIGNING_KEY";
    public  const string Issuer    = "GigaCommesse";
    public  const string Audience  = "GigaCommesse";

    private readonly SymmetricSecurityKey _signingKey;

    public JwtService(IConfiguration config)
    {
        _signingKey = CostruisciChiave(config);
    }

    /// <summary>
    /// Costruisce la SymmetricSecurityKey dalla ENV. Usato sia in firma (istanza) sia in validazione
    /// (Program.cs). Stessa logica fail-fast: chiave assente/non valida = l'app non parte.
    /// </summary>
    public static SymmetricSecurityKey CostruisciChiave(IConfiguration config)
    {
        var raw = config[EnvChiave];
        if (string.IsNullOrWhiteSpace(raw))
            throw new InvalidOperationException(
                $"Variabile d'ambiente '{EnvChiave}' assente o vuota. La chiave di firma JWT e' obbligatoria.");
        byte[] keyBytes;
        try { keyBytes = Convert.FromBase64String(raw); }
        catch (FormatException)
        { throw new InvalidOperationException($"'{EnvChiave}' non e' Base64 valido."); }
        if (keyBytes.Length < 32)
            throw new InvalidOperationException($"'{EnvChiave}' troppo corta ({keyBytes.Length} byte): min 32.");
        return new SymmetricSecurityKey(keyBytes);
    }

    public string GeneraToken(SessioneDto s, string token, string? ip, string authLevel)
    {
        // Claim IDENTITA' — travaso IDENTICO dal cookie del Web (1350, 92–106). NIENTE permessi.
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, s.OperatoreId.ToString()),
            new(ClaimTypes.Name,           s.Nome),
            new(ClaimTypes.Email,          s.Email),
            new("giga-token",         token),
            new("giga-ip",            ip ?? ""),
            new("authlevel",          string.IsNullOrWhiteSpace(authLevel) ? "otp" : authLevel),
            new("giga-anagrafica-id", s.AnagraficaId?.ToString() ?? ""),
            new("giga-tenant-id",     s.TenantId.ToString()),
            new("giga-is-master",     s.IsMaster ? "1" : "0"),
            new("giga-identita-id",   s.IdentitaId?.ToString() ?? ""),
            new("giga-livello",       s.Livello.ToString()),
        };

        if (s.Ruolo is not null)
            claims.Add(new Claim(ClaimTypes.Role, s.Ruolo));

        var creds = new SigningCredentials(_signingKey, SecurityAlgorithms.HmacSha256);

        var jwt = new JwtSecurityToken(
            issuer:             Issuer,
            audience:           Audience,
            claims:             claims,
            notBefore:          DateTime.UtcNow,
            expires:            DateTime.SpecifyKind(s.ScadenzaSessione, DateTimeKind.Utc),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(jwt);
    }
}
