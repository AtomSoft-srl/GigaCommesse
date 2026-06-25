namespace GigaCommesse.Domain.Dtos;

public sealed class DocumentoDto
{
    public int       DocumentoId      { get; set; }
    public string    TipoDoc          { get; set; } = "";
    public string    Percorso         { get; set; } = "";
    public string?   NomeFile         { get; set; }
    public string?   Mime             { get; set; }
    public int?      Dimensione       { get; set; }
    public int       TenantId         { get; set; }
    public int?      CommessaId       { get; set; }
    public int?      AnagraficaId     { get; set; }
    public int?      ArticoloId       { get; set; }
    public string?   Codice           { get; set; }
    public string?   Rev              { get; set; }
    public DateTime? DataDoc          { get; set; }
    public bool      VisibileCliente  { get; set; }
    public bool      Principale       { get; set; }
    public string    Stato            { get; set; } = "bozza";
    public int?      OperatoreId      { get; set; }
    public string?   OperatoreNome    { get; set; }   // join in viste/Lista
    public DateTime  Creato           { get; set; }
}
