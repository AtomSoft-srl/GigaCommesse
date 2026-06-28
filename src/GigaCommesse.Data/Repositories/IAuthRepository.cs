using GigaCommesse.Domain.Dtos;

namespace GigaCommesse.Data.Repositories;

public interface IAuthRepository
{
    Task<OtpRispostaDto> RichiediOtpAsync(string email, string? ip);
    Task<VerificaOtpDto> VerificaOtpAsync(string email, string codice, string? ip);
    Task<(SessioneDto Sessione, IReadOnlyList<PermessoDto> Permessi)> GetSessioneAsync(string token);
    Task                 LogoutAsync(string token, string? ip);
    Task<PolicyAuthDto?> GetPolicyAuthAsync(int identitaId);
    Task<CredenzialeDto> GetPerLoginAsync(string email);
    Task<string>         AccessoPasswordAsync(int identitaId, int? tenantId, string? ip);
    Task                 ImpostaPasswordAsync(int identitaId, string passwordHash, bool mustChange, string? ip, string? userAgent);
    Task                 EsitoLoginAsync(int identitaId, bool successo, int? operatoreId, string? ip, string? userAgent);
}
