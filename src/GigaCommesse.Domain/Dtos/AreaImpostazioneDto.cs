namespace GigaCommesse.Domain.Dtos;

public sealed class AreaImpostazioneDto
{
    public int     AreaImpostazioneId { get; set; }
    public string  Codice             { get; set; } = "";
    public string  Nome               { get; set; } = "";
    public string? Icona              { get; set; }
    public string  Tipo               { get; set; } = "";   // 'parametri' | 'entita'
    public string? TabellaEntita      { get; set; }
    public int     Ordine             { get; set; }
}
