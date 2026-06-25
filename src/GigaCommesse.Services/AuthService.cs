namespace GigaCommesse.Services;

using GigaCommesse.Data.Repositories;
using GigaCommesse.Domain.Dtos;
using GigaCommesse.Domain.Exceptions;

public sealed class AuthService : IAuthService
{
    private readonly IAuthRepository _authRepo;
    private readonly IMailService _mail;

    public AuthService(IAuthRepository authRepo, IMailService mail)
    {
        _authRepo = authRepo;
        _mail = mail;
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

        var policy = risposta.OperatoreId.HasValue
            ? await _authRepo.GetPolicyAuthAsync(risposta.OperatoreId.Value)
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
        var policy = await _authRepo.GetPolicyAuthAsync(sessione.OperatoreId);

        var dati = new SessioneFirmataDto
        {
            Sessione      = sessione,
            TokenSessione = risposta.Token,
            AuthLevel     = policy?.LivelloEffettivo ?? "otp",
        };
        return (true, null, dati);
    }
}
