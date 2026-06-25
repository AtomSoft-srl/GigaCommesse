using System.Data;
using Dapper;
using GigaCommesse.Data;
using GigaCommesse.Data.Repositories;
using GigaCommesse.Domain.Dtos;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using MimeKit;

namespace GigaCommesse.Services;

public sealed class MailKitMailService : IMailService
{
    private readonly ISqlConnectionFactory _factory;
    private readonly IVaultRepository _vault;
    private readonly ILogger<MailKitMailService> _logger;

    public MailKitMailService(
        ISqlConnectionFactory factory,
        IVaultRepository vault,
        ILogger<MailKitMailService> logger)
    {
        _factory = factory;
        _vault   = vault;
        _logger  = logger;
    }

    public async Task InviaOtpAsync(string email, string destinatario, string codice)
    {
        try
        {
            var canale = await LeggiCanaleAsync();

            string? password = null;
            if (canale.RichiedeAuth && canale.SegretoChiave is not null)
            {
                // SegretoChiave = "categoria.chiave.eventuale.resto"
                // split sul primo punto → @Categoria / @Chiave
                var sep      = canale.SegretoChiave.IndexOf('.');
                var categoria = sep > 0 ? canale.SegretoChiave[..sep]        : canale.SegretoChiave;
                var chiave    = sep > 0 ? canale.SegretoChiave[(sep + 1)..] : "";
                password = await _vault.GetAsync(categoria, chiave);
            }

            var message = new MimeMessage();
            message.From.Add(canale.MittenteNome is not null
                ? new MailboxAddress(canale.MittenteNome, canale.Mittente)
                : new MailboxAddress(canale.Mittente,     canale.Mittente));
            message.To.Add(new MailboxAddress(destinatario, email));
            message.Subject = "Codice di accesso GigaCommesse";
            message.Body = new TextPart("html")
            {
                Text = $"""
                        <p>Il tuo codice di accesso è:</p>
                        <h2 style="letter-spacing:8px;font-family:monospace">{codice}</h2>
                        <p>Il codice scade tra 10 minuti.</p>
                        """
            };

            if (string.IsNullOrEmpty(canale.SmtpHost))
                throw new InvalidOperationException("SmtpHost non configurato per il canale email.");

            using var smtp = new SmtpClient();

            // porta 465 → SslOnConnect; porta 587 → StartTls
            var ssl = canale.SmtpSsl
                ? SecureSocketOptions.SslOnConnect
                : SecureSocketOptions.StartTlsWhenAvailable;

            _logger.LogDebug("SMTP connect {Host}:{Porta} ssl={Ssl}", canale.SmtpHost, canale.SmtpPorta, ssl);

            await smtp.ConnectAsync(canale.SmtpHost, canale.SmtpPorta ?? 465, ssl);

            if (canale.RichiedeAuth && canale.Utente is not null && password is not null)
                await smtp.AuthenticateAsync(canale.Utente, password);

            await smtp.SendAsync(message);
            await smtp.DisconnectAsync(true);

            _logger.LogInformation("OTP inviato a {Email}", email);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Invio OTP fallito verso {Email} — {Tipo}: {Messaggio}",
                email, ex.GetType().Name, ex.Message);

            await LogErroreDbAsync(ex, email);
            throw;
        }
    }

    private async Task LogErroreDbAsync(Exception ex, string contesto)
    {
        try
        {
            using var conn = _factory.Create();
            var p = new DynamicParameters();
            p.Add("@Sorgente",   Trim($"MailKitMailService [{contesto}]", 800));
            p.Add("@Messaggio",  Trim(ex.Message,            3000));
            p.Add("@Livello",    "ERROR");
            p.Add("@Eccezione",  Trim(ex.GetType().FullName, 2000));
            p.Add("@StackTrace", Trim(ex.StackTrace,         3000));
            p.Add("@UtenteId",   (int?)null);
            p.Add("@MsgOut",    dbType: DbType.String, direction: ParameterDirection.Output, size: 1000);
            p.Add("@ErrorIdOut", dbType: DbType.Int64, direction: ParameterDirection.Output);
            await conn.QueryFirstOrDefaultAsync<object>(
                "dbo.sp_LogErrore", p, commandType: CommandType.StoredProcedure);
        }
        catch (Exception logEx)
        {
            _logger.LogWarning(logEx, "sp_LogErrore non raggiungibile");
        }
    }

    private static string? Trim(string? s, int max) =>
        s is null ? null : s.Length <= max ? s : s[..max];

    private async Task<CanaleEmailDto> LeggiCanaleAsync()
    {
        using var conn = _factory.Create();

        var codiceCanale = await conn.QueryFirstOrDefaultAsync<string>(
            "SELECT Valore FROM dbo.Impostazione WHERE Chiave = 'email.canale_otp'")
            ?? "servizio";

        _logger.LogDebug("Canale email OTP: '{Codice}'", codiceCanale);

        return await conn.QueryFirstOrDefaultAsync<CanaleEmailDto>(
            """
            SELECT Codice, Mittente, MittenteNome, Utente,
                   SmtpHost, SmtpPorta, SmtpSsl, RichiedeAuth, SegretoChiave
            FROM dbo.CanaleEmail
            WHERE Codice = @Codice AND Attivo = 1
            """,
            new { Codice = codiceCanale })
            ?? throw new InvalidOperationException(
                $"Canale email '{codiceCanale}' non configurato o non attivo.");
    }
}
