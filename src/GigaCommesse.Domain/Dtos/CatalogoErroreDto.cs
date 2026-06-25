namespace GigaCommesse.Domain.Dtos;

public sealed class CatalogoErroreDto
{
    public string  CodiceKB    { get; init; } = "";
    public string  Titolo      { get; init; } = "";
    public string? Spiegazione { get; init; }
    public string? CosaFare    { get; init; }
}
