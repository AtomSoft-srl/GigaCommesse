namespace GigaCommesse.Domain.Dtos;

public sealed class ContestoDto
{
    public int     ContestoId { get; set; }
    public string  Tipo       { get; set; } = "";
    public string? Origine    { get; set; }
}
