namespace GigaCommesse.Domain.Dtos;

public sealed class VoceMenuDto
{
    public int     VoceMenuId { get; set; }
    public string  Codice     { get; set; } = "";
    public string  Etichetta  { get; set; } = "";
    public string? Icona      { get; set; }
    public string? Rotta      { get; set; }
    public string? AreaCodice { get; set; }
    public int?    ParentId   { get; set; }
    public int     Ordine     { get; set; }
    public bool    Pronta     { get; set; } = true;   // false → grigia e non cliccabile
}
