namespace GigaCommesse.Domain.Dtos;

/// <summary>
/// Contatori dei fili in entrata per un'anagrafica — da sp_Anagrafica_Fili.
/// </summary>
public sealed class AnagraficaFiliDto
{
    public int NumOrdini     { get; set; }
    public int NumPreventivi { get; set; }
    public int NumFatture    { get; set; }
    public int NumMovimenti  { get; set; }
    public int NumDocumenti  { get; set; }
}
