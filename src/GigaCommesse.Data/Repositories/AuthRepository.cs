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
                       row.ScadenzaSessione, row.AnagraficaId, row.TenantId, row.IsMaster,
                       IdentitaId: row.IdentitaId);
                   return (sessione, permessi);
               },
               silent: true);

    public async Task LogoutAsync(string token, string? ip)
        => await _exec.SpContractAsync(
               "AUTH.sp_Auth_Logout",
               new { Token = token, Ip = ip });

    public Task<PolicyAuthDto?> GetPolicyAuthAsync(int identitaId)
        => _exec.QueryMultipleAsync<PolicyAuthDto?>(
               "AUTH.sp_Policy_AuthEffettivo",
               new { IdentitaId = identitaId },
               async grid =>
               {
                   var policy = await grid.ReadFirstOrDefaultAsync<PolicyAuthDto>();
                   if (grid.IsConsumed) return null; // SP in error path: fallback al default
                   try { await _exec.CheckContractAsync(grid); }
                   catch (SpStatusException) { return null; }
                   return policy;
               },
               silent: true);

    public Task<CredenzialeDto> GetPerLoginAsync(string email)
        => _exec.QueryMultipleAsync<CredenzialeDto>(
               "AUTH.sp_Credenziale_GetPerLogin",
               new { Email = email },
               async grid =>
               {
                   var row = await grid.ReadFirstOrDefaultAsync<CredenzialeRow>();
                   if (grid.IsConsumed)
                       throw new SpStatusException(row?.Status ?? -1, row?.Messaggio ?? "Credenziali non valide");
                   await _exec.CheckContractAsync(grid);
                   return new CredenzialeDto
                   {
                       IdentitaId         = row!.IdentitaId,
                       Email              = row.Email ?? "",
                       Nome               = row.Nome ?? "",
                       PasswordHash       = row.PasswordHash ?? "",
                       MustChangePassword = row.MustChangePassword,
                       BloccatoFino       = row.BloccatoFino,
                       TentativiFalliti   = row.TentativiFalliti,
                   };
               },
               silent: true);

    public Task<string> AccessoPasswordAsync(int identitaId, int? tenantId, string? ip)
        => _exec.QueryMultipleAsync<string>(
               "AUTH.sp_Auth_AccessoPassword",
               new { IdentitaId = identitaId, TenantId = tenantId, Ip = ip },
               async grid =>
               {
                   // L'orchestratore puo' emettere piu' result-set: i SELECT-contract delle
                   // sotto-SP (Pattern B) trapelano come griglie. Si scorrono tutte e si tiene
                   // quella che porta il Token (l'unica con i dati di sessione).
                   AccessoPasswordRow? esito = null;
                   while (!grid.IsConsumed)
                   {
                       foreach (var r in await grid.ReadAsync<AccessoPasswordRow>())
                           if (!string.IsNullOrEmpty(r.Token)) esito = r;
                   }
                   if (esito is null || string.IsNullOrEmpty(esito.Token))
                       throw new SpStatusException(esito?.Status ?? -1, esito?.Messaggio ?? "Accesso non riuscito.");
                   return esito.Token;
               },
               silent: true);

    public Task ImpostaPasswordAsync(int identitaId, string passwordHash, bool mustChange, string? ip, string? userAgent)
        => _exec.SpContractAsync(
               "AUTH.sp_Password_Imposta",
               new { IdentitaId = identitaId, PasswordHash = passwordHash, MustChange = mustChange, Ip = ip, UserAgent = userAgent });

    public Task EsitoLoginAsync(int identitaId, bool successo, int? operatoreId, string? ip, string? userAgent)
        => _exec.SpContractAsync(
               "AUTH.sp_Password_EsitoLogin",
               new { IdentitaId = identitaId, Successo = successo, OperatoreId = operatoreId, Ip = ip, UserAgent = userAgent });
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
    public int?     IdentitaId       { get; init; }
    public int      Status           { get; init; }
    public string?  Messaggio        { get; init; }
}

// rs0 di sp_Credenziale_GetPerLogin: dati credenziale (happy path) + Status/Messaggio (error path).
file sealed class CredenzialeRow
{
    public int       IdentitaId         { get; set; }
    public string?   Email              { get; set; }
    public string?   Nome               { get; set; }
    public string?   PasswordHash       { get; set; }
    public bool      MustChangePassword { get; set; }
    public DateTime? BloccatoFino       { get; set; }
    public int       TentativiFalliti   { get; set; }
    public int       Status             { get; set; }
    public string?   Messaggio          { get; set; }
}

// rs unico di sp_Auth_AccessoPassword.
file sealed class AccessoPasswordRow
{
    public int      Status           { get; set; }
    public string?  Messaggio        { get; set; }
    public string?  Token            { get; set; }
    public int      OperatoreId      { get; set; }
    public DateTime ScadenzaSessione { get; set; }
}
