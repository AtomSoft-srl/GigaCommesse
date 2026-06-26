using Dapper;
using GigaCommesse.Domain.Dtos;
using GigaCommesse.Domain.Exceptions;

namespace GigaCommesse.Data.Repositories;

public sealed class AuthRepository : IAuthRepository
{
    private readonly DbExecutor _exec;

    public AuthRepository(DbExecutor exec) => _exec = exec;

    public async Task<OtpRispostaDto> RichiediOtpAsync(string email, string? ip)
        => await _exec.SpSingletonAsync<OtpRispostaDto>(
               "AUTH.sp_Auth_RichiediOtp",
               new { Email = email, Ip = ip },
               silent: true)
           ?? throw new InvalidOperationException("sp_Auth_RichiediOtp: nessuna riga restituita.");

    public async Task<VerificaOtpDto> VerificaOtpAsync(string email, string codice, string? ip)
        => await _exec.SpSingletonAsync<VerificaOtpDto>(
               "AUTH.sp_Auth_VerificaOtp",
               new { Email = email, Codice = codice, Ip = ip },
               silent: true)
           ?? throw new InvalidOperationException("sp_Auth_VerificaOtp: nessuna riga restituita.");

    public Task<(SessioneDto Sessione, IReadOnlyList<PermessoDto> Permessi)> GetSessioneAsync(string token)
        => _exec.QueryMultipleAsync<(SessioneDto, IReadOnlyList<PermessoDto>)>(
               "AUTH.sp_Auth_Sessione",
               new { Token = token },
               async grid =>
               {
                   // RS0: dati sessione (happy path) OPPURE contract (error path → grid.IsConsumed)
                   var row = await grid.ReadFirstOrDefaultAsync<SessioneRow>();
                   if (grid.IsConsumed)
                       throw new SpStatusException(
                           row?.Status ?? -1,
                           row?.Messaggio ?? "Sessione non valida o scaduta");

                   var permessi = (await grid.ReadAsync<PermessoDto>()).AsList();
                   await _exec.CheckContractAsync(grid);

                   var sessione = new SessioneDto(
                       row!.OperatoreId, row.Email!, row.Nome!, row.Ruolo, row.Livello,
                       row.ScadenzaSessione, row.AnagraficaId, row.TenantId, row.IsMaster);
                   return (sessione, permessi);
               },
               silent: true);

    public async Task LogoutAsync(string token, string? ip)
        => await _exec.SpContractAsync(
               "AUTH.sp_Auth_Logout",
               new { Token = token, Ip = ip });

    public Task<PolicyAuthDto?> GetPolicyAuthAsync(int operatoreId)
        => _exec.QueryMultipleAsync<PolicyAuthDto?>(
               "AUTH.sp_Policy_AuthEffettivo",
               new { OperatoreId = operatoreId },
               async grid =>
               {
                   var policy = await grid.ReadFirstOrDefaultAsync<PolicyAuthDto>();
                   if (grid.IsConsumed) return null; // SP in error path: fallback al default
                   try { await _exec.CheckContractAsync(grid); }
                   catch (SpStatusException) { return null; }
                   return policy;
               },
               silent: true);
}

// Riga ambigua di sp_Auth_Sessione: in happy path contiene i dati sessione;
// in error path è l'unico RS ed è consumato dopo la prima Read (grid.IsConsumed).
file sealed class SessioneRow
{
    public int      OperatoreId      { get; init; }
    public string?  Email            { get; init; }
    public string?  Nome             { get; init; }
    public string?  Ruolo            { get; init; }
    public int      Livello          { get; init; }
    public DateTime ScadenzaSessione { get; init; }
    public int?     AnagraficaId     { get; init; }
    public int      TenantId         { get; init; }
    public bool     IsMaster         { get; init; }
    public int      Status           { get; init; }
    public string?  Messaggio        { get; init; }
}
