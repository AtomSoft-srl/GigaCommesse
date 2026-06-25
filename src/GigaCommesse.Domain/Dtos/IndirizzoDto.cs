namespace GigaCommesse.Domain.Dtos;

/// <summary>
/// Indirizzo multiplo di un'anagrafica — da sp_Indirizzo_Lista.
/// </summary>
public sealed class IndirizzoDto
{
    public int     IndirizzoId  { get; set; }
    public int     AnagraficaId { get; set; }
    public string? Tipo         { get; set; }
    public string? Via          { get; set; }
    public string? Civico       { get; set; }
    public string? Cap          { get; set; }
    public string? Comune       { get; set; }
    public string? Prov         { get; set; }
    public string? Nazione      { get; set; }
    public bool    Principale   { get; set; }
    public int?    ComuneId     { get; set; }
    public string? Note         { get; set; }
}
