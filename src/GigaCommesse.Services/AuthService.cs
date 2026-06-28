namespace GigaCommesse.Services;

using GigaCommesse.Data.Repositories;
using GigaCommesse.Domain.Dtos;
using GigaCommesse.Domain.Exceptions;

public sealed class AuthService : IAuthService
{
    private readonly IAuthRepository _authRepo;
    private readonly IMailService    _mail;
    private readonly IPasswordHasher _hasher;

    public AuthService(IAuthRepository authRepo, IMailService mail, IPasswordHasher hasher)
    {
        _authRepo = authRepo;
        _mail     = mail;
        _hasher   = hasher;
    }

    public async Task<(bool Ok, int Status, string? Errore)> RichiediOtpAsync(string email, string? ip)
    {
        // Il repo lancia SpStatusException su Status != 0 (es. 50029 richiesta troppo ravvicinata).
        // Convertiamo in tupla con Status: la pagina distingue i codici specifici (es. 50029).
        OtpRispostaDto risposta;
        try
        {
            risposta = await _authRepo.RichiediOtpAsync(email, ip);
        }
        catch (SpStatusException ex)
        {
            return (false, ex.Status, ex.Message);
        }

        var policy = risposta.IdentitaId.HasValue
            ? await _authRepo.GetPolicyAuthAsync(risposta.IdentitaId.Value)
            : null;

        var livello = policy?.LivelloEffettivo ?? "otp";
        if (livello is "otp" or "otp_password")
            await _mail.InviaOtpAsync(email, risposta.Nome ?? email, risposta.Codice!);

        return (true, 0, null);
    }

    public async Task<(bool Ok, string? Errore, string? Token)> VerificaOtpAsync(
        string email, string codice, string? ip)
    {
        // Stesso pattern: SpStatusException (codice errato, scaduto, …) → (false, messaggio SP).
        try
        {
            var risposta = await _authRepo.VerificaOtpAsync(email, codice, ip);
            return (true, null, risposta.Token);
        }
        catch (SpStatusException ex)
        {
            return (false, ex.Message, null);
        }
    }

    public async Task<(bool Ok, string? Errore, SessioneFirmataDto? Dati)> VerificaOtpECaricaAsync(
        string email, string codice, string? ip)
    {
        VerificaOtpDto risposta;
        try
        {
            risposta = await _authRepo.VerificaOtpAsync(email, codice, ip);
        }
        catch (SpStatusException ex)
        {
            return (false, ex.Message, null);
        }

        if (string.IsNullOrEmpty(risposta.Token))
            return (false, "Token di sessione assente.", null);

        // Carica sessione (scarto i permessi: NON vanno nel JWT) e policy per l'authlevel.
        var (sessione, _) = await _authRepo.GetSessioneAsync(risposta.Token);
        var policy = sessione.IdentitaId.HasValue
            ? await _authRepo.GetPolicyAuthAsync(sessione.IdentitaId.Value)
            : null;

        var dati = new SessioneFirmataDto
        {
            Sessione      = sessione,
            TokenSessione = risposta.Token,
            AuthLevel     = policy?.LivelloEffettivo ?? "otp",
        };
        return (true, null, dati);
    }

    public async Task<(bool Ok, string? Errore, SessioneFirmataDto? Dati)> VerificaPasswordECaricaAsync(
        string email, string password, string? ip)
    {
        CredenzialeDto cred;
        try { cred = await _authRepo.GetPerLoginAsync(email); }
        catch (SpStatusException) { return (false, "Credenziali non valide.", null); }

        // lockout: gate server-side, prima della verifica hash
        if (cred.BloccatoFino.HasValue && cred.BloccatoFino.Value > DateTime.Now)
            return (false, "Account temporaneamente bloccato. Riprova più tardi.", null);

        if (!_hasher.Verify(password, cred.PasswordHash))
        {
            try { await _authRepo.EsitoLoginAsync(cred.IdentitaId, false, null, ip, null); } catch { /* best-effort */ }
            return (false, "Credenziali non valide.", null);
        }

        // ok: AccessoPassword apre la sessione e registra l'esito positivo atomicamente
        string token;
        try { token = await _authRepo.AccessoPasswordAsync(cred.IdentitaId, null, ip); }
        catch (SpStatusException ex) { return (false, ex.Message, null); }
        if (string.IsNullOrEmpty(token)) return (false, "Token di sessione assente.", null);

        var (sessione, _) = await _authRepo.GetSessioneAsync(token);
        var policy = sessione.IdentitaId.HasValue
            ? await _authRepo.GetPolicyAuthAsync(sessione.IdentitaId.Value)
            : null;

        var dati = new SessioneFirmataDto
        {
            Sessione      = sessione,
            TokenSessione = token,
            AuthLevel     = policy?.LivelloEffettivo ?? "password",
        };
        return (true, null, dati);
    }

    public async Task<(bool Ok, string? Errore)> ImpostaPasswordAsync(int identitaId, string password, string? ip)
    {
        if (string.IsNullOrWhiteSpace(password) || password.Length < 8)
            return (false, "La password deve avere almeno 8 caratteri.");
        var hash = _hasher.Hash(password);
        try { await _authRepo.ImpostaPasswordAsync(identitaId, hash, false, ip, null); }
        catch (SpStatusException ex) { return (false, ex.Message); }
        return (true, null);
    }
}
