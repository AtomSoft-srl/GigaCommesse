namespace GigaCommesse.Domain.Dtos;

/// <summary>
/// Riga piatta da vAnagrafica — usata nella lista (sp_Anagrafica_Lista).
/// Tipi è la stringa concatenata già costruita dalla vista ("Cliente, Fornitore").
/// </summary>
public sealed class AnagraficaRigaDto
{
    public int     AnagraficaId     { get; set; }
    public string  Denominazione    { get; set; } = "";
    public bool    PersonaGiuridica { get; set; }
    public string? CF               { get; set; }
    public string? PIVA             { get; set; }
    public string? Comune           { get; set; }
    public string? Prov             { get; set; }
    public string? Telefono         { get; set; }
    public string? Email            { get; set; }
    public string? IBAN             { get; set; }
    public bool    Attivo           { get; set; }
    public string? Tipi             { get; set; }

    // ── Contatori fili (restituiti da sp_Anagrafica_Lista) ────────────
    public int     NumOrdini        { get; set; }
    public int     NumPreventivi    { get; set; }
    public int     NumFatture       { get; set; }
    public int     NumDocumenti     { get; set; }
    public int     NumMovimenti     { get; set; }
}
