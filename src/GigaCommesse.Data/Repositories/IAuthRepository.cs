using GigaCommesse.Domain.Dtos;

namespace GigaCommesse.Data.Repositories;

public interface IAuthRepository
{
    Task<OtpRispostaDto> RichiediOtpAsync(string email, string? ip);
    Task<VerificaOtpDto> VerificaOtpAsync(string email, string codice, string? ip);
    Task<(SessioneDto Sessione, IReadOnlyList<PermessoDto> Permessi)> GetSessioneAsync(string token);
    Task                 LogoutAsync(string token, string? ip);
    Task<PolicyAuthDto?> GetPolicyAuthAsync(int operatoreId);
}
