namespace GigaCommesse.Services;

public interface IMailService
{
    Task InviaOtpAsync(string email, string destinatario, string codice);
}
