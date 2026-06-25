namespace GigaCommesse.Domain.Dtos;

public sealed class VerificaOtpDto
{
    public int       Status           { get; set; }
    public string?   Messaggio        { get; set; }
    public string?   Token            { get; set; }
    public int?      OperatoreId      { get; set; }
    public string?   Ruolo            { get; set; }
    public DateTime? ScadenzaSessione { get; set; }
}
