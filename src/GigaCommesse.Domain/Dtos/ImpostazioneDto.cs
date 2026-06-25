namespace GigaCommesse.Domain.Dtos;

public sealed class ImpostazioneDto
{
    public string  Chiave      { get; set; } = "";
    public string? Valore      { get; set; }
    public string? Forzatura   { get; set; }
    public string? Descrizione { get; set; }
    public string? TipoValore        { get; set; }
    public string? Origine           { get; set; }
    public int?    AreaImpostazioneId { get; set; }
}
