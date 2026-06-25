namespace GigaCommesse.Domain.Dtos;

/// <summary>
/// Messaggio della conversazione AI — rs2 di sp_LeadConversazione_Get.
/// </summary>
public sealed class LeadMessaggioDto
{
    public int      MessaggioId { get; set; }
    public string   Ruolo       { get; set; } = "";    // "ai" | "utente"
    public string   Testo       { get; set; } = "";
    public int      Ordine      { get; set; }
    public DateTime? Istante    { get; set; }
}

/// <summary>
/// Conversazione AI — rs1 di sp_LeadConversazione_Get.
/// Include i messaggi dopo il caricamento (rs2).
/// </summary>
public sealed class LeadConversazioneDto
{
    public int       ConversazioneId { get; set; }
    public int       LeadId          { get; set; }
    public string?   Origine         { get; set; }
    public string?   Sintesi         { get; set; }
    public string?   DatiJson        { get; set; }
    public DateTime  Iniziata        { get; set; }
    public DateTime? Conclusa        { get; set; }

    public List<LeadMessaggioDto> Messaggi { get; set; } = [];
}
