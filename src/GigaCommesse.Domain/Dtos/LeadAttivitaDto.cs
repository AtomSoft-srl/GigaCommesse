namespace GigaCommesse.Domain.Dtos;

/// <summary>
/// Evento del diario di un lead — da sp_LeadAttivita_Lista.
/// </summary>
public sealed class LeadAttivitaDto
{
    public int       AttivitaId  { get; set; }
    public int       LeadId      { get; set; }
    public string    Tipo        { get; set; } = "";
    public string    TipoDescr   { get; set; } = "";
    public string?   Icona       { get; set; }
    public string?   Colore      { get; set; }
    public string?   PassoCatena { get; set; }
    public string?   Direzione   { get; set; }
    public string?   Canale      { get; set; }
    public DateTime  DataEvento  { get; set; }
    public string?   Titolo      { get; set; }
    public string?   Nota        { get; set; }
    public int?      OperatoreId { get; set; }
    public string?   Operatore   { get; set; }
    public int?      DocumentoId { get; set; }
}
