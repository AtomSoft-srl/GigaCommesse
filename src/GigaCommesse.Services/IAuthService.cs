using GigaCommesse.Domain.Dtos;

namespace GigaCommesse.Services;

public interface IAuthService
{
    Task<(bool Ok, int Status, string? Errore)> RichiediOtpAsync(string email, string? ip);
    Task<(bool Ok, string? Errore, string? Token)> VerificaOtpAsync(string email, string codice, string? ip);

    /// <summary>
    /// Verifica l'OTP e, se valido, carica sessione+policy pronte per la firma del JWT.
    /// Ritorna null in Dati (ed Errore valorizzato) se l'OTP non e' valido.
    /// </summary>
    Task<(bool Ok, string? Errore, SessioneFirmataDto? Dati)> VerificaOtpECaricaAsync(
        string email, string codice, string? ip);

    Task<(bool Ok, string? Errore, SessioneFirmataDto? Dati)> VerificaPasswordECaricaAsync(
        string email, string password, string? ip);

    Task<(bool Ok, string? Errore)> ImpostaPasswordAsync(int identitaId, string password, string? ip);
}
