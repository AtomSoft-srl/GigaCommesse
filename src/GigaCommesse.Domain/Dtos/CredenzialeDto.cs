namespace GigaCommesse.Domain.Dtos;

public sealed class CredenzialeDto
{
    public int       IdentitaId         { get; set; }
    public string    Email              { get; set; } = "";
    public string    Nome               { get; set; } = "";
    public string    PasswordHash       { get; set; } = "";
    public bool      MustChangePassword { get; set; }
    public DateTime? BloccatoFino       { get; set; }
    public int       TentativiFalliti   { get; set; }
}
