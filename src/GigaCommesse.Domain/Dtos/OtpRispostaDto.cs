namespace GigaCommesse.Domain.Dtos;

public sealed class OtpRispostaDto
{
    public int     Status      { get; set; }
    public string? Messaggio   { get; set; }
    public string? Codice      { get; set; }
    public int?    IdentitaId  { get; set; }
    public string? Email       { get; set; }
    public string? Nome        { get; set; }
}
