namespace GigaCommesse.Domain.Dtos;

public sealed class PermessoDto
{
    public string  Area             { get; set; } = "";
    public string  Permesso         { get; set; } = "";
    public string? Scheda           { get; set; }
    public string? AreaDescrizione  { get; set; }
}
