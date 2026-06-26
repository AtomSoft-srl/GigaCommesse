namespace GigaCommesse.Domain.Dtos;

public sealed class BrandingVoceDto
{
    public string  Chiave  { get; init; } = "";
    public string? Valore  { get; init; }
    public string? Origine { get; init; }   // 'override' | 'default' — diagnostica
}
