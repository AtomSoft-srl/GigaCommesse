namespace GigaCommesse.Domain.Dtos;

/// <summary>
/// Scheda completa da sp_Anagrafica_Get (tabella Anagrafica + tipi m:n).
/// Usata anche come input per Crea/Aggiorna.
/// </summary>
public sealed class AnagraficaDto
{
    public int       AnagraficaId     { get; set; }
    public string    Denominazione    { get; set; } = "";
    public bool      PersonaGiuridica { get; set; }
    public string?   CF               { get; set; }
    public string?   PIVA             { get; set; }
    public string?   NatoA            { get; set; }
    public DateTime? NatoIl           { get; set; }
    public string?   Indirizzo        { get; set; }
    public string?   Cap              { get; set; }
    public string?   Comune           { get; set; }
    public string?   Prov             { get; set; }
    public int?      ComuneId         { get; set; }   // FK GEO.Comuni (1082)
    public string?   Telefono         { get; set; }
    public string?   Email            { get; set; }
    public string?   PEC              { get; set; }
    public string?   IBAN             { get; set; }
    public string?   Titolo           { get; set; }
    public string?   Ordine           { get; set; }
    public string?   NumAlbo          { get; set; }
    public string?   Note             { get; set; }
    public bool      Attivo           { get; set; }
    public DateTime  Creato           { get; set; }
    public int       TenantId         { get; set; } = 2;   // 2=GigaSolar; valorizzato in lettura da sp_Anagrafica_Get/Lista

    public List<TipoAnagraficaDto> Tipi { get; set; } = [];
}
