namespace GigaCommesse.Domain.Dtos;

/// <summary>
/// Account (Operatore) collegato a un'anagrafica — da sp_AnagraficaAccount_Lista.
/// </summary>
public sealed class AnagraficaAccountDto
{
    public int       OperatoreId  { get; set; }
    public string    Email        { get; set; } = "";
    public string    Nome         { get; set; } = "";
    public string    Ruolo        { get; set; } = "";
    public int       Livello      { get; set; }
    public bool      Attivo       { get; set; }
    public DateTime? UltimoAccesso { get; set; }
}
