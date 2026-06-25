namespace GigaCommesse.Domain.Dtos;

public sealed class CanaleEmailDto
{
    public string  Codice       { get; init; } = "";
    public string  Mittente     { get; init; } = "";
    public string? MittenteNome { get; init; }
    public string? Utente       { get; init; }
    public string? SmtpHost     { get; init; }
    public int?    SmtpPorta    { get; init; }
    public bool    SmtpSsl      { get; init; }
    public bool    RichiedeAuth { get; init; }
    public string? SegretoChiave{ get; init; }
}
