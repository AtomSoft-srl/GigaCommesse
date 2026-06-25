namespace GigaCommesse.Domain.Dtos;

/// <summary>
/// Riga da sp_Lead_Lista e da sp_Lead_Get (stessa vista vLead).
/// Dapper mappa per nome colonna: colonne assenti in Lista (es. StatoOrdine) rimangono al default.
/// </summary>
public sealed class LeadRigaDto
{
    public int       LeadId             { get; set; }
    public int?      AnagraficaId       { get; set; }
    public int?      CampagnaId         { get; set; }
    public string    Nominativo         { get; set; } = "";
    public string?   Telefono           { get; set; }
    public string?   Email              { get; set; }
    public string?   Fonte              { get; set; }
    public string?   Interesse          { get; set; }

    public string    Stato              { get; set; } = "";
    public string    StatoDescr         { get; set; } = "";
    public int       StatoOrdine        { get; set; }
    public string?   StatoColore        { get; set; }
    public bool      StatoTerminale     { get; set; }

    public string?   Temperatura        { get; set; }
    public string?   TempDescr          { get; set; }
    public int       TempOrdine         { get; set; }
    public string?   TempColore         { get; set; }

    public int?      OperatoreId        { get; set; }
    public string?   Operatore          { get; set; }

    public bool      HaContatto         { get; set; }
    public bool      HaBolletta         { get; set; }
    public bool      HaSopralluogo      { get; set; }
    public bool      HaPreventivo       { get; set; }
    public string?   ProssimoPasso      { get; set; }

    public int       GiorniFermo        { get; set; }
    public bool      InDecadimento      { get; set; }
    public bool      HaRispostaDaGestire { get; set; }
    public bool      HaConversazioneAI  { get; set; }

    public DateTime? UltimaAttivita     { get; set; }
    public DateTime? UltimaRisposta     { get; set; }
    public DateTime  Creato             { get; set; }
}
