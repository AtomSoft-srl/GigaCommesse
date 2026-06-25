namespace GigaCommesse.Domain.Dtos;

/// <summary>Proprieta del file: del tenant (azienda) oppure del singolo soggetto.</summary>
public enum StorageAmbito { Globale, Personale }

/// <summary>
/// Categoria applicativa del file. Tipizzato: sono categorie strutturali del codice,
/// non parametri di business (quindi non violano "mai hardcoded").
/// </summary>
public enum StorageDominio { Branding, Articoli, Commesse, Avatar, Documenti }

public sealed class StorageRichiesta
{
    public byte[]         Contenuto       { get; set; } = [];
    public string         NomeOriginale   { get; set; } = "";
    public string         TipoDoc         { get; set; } = "";

    public StorageAmbito  Ambito          { get; set; }
    public StorageDominio Dominio         { get; set; }

    /// <summary>Soggetto bersaglio. OBBLIGATORIO se Ambito=Personale (il file vive sotto la sua anagrafica).</summary>
    public int?           AnagraficaId    { get; set; }

    /// <summary>Id entita per i domini-entita: ArticoloId (Articoli) o CommessaId (Commesse). Null per Branding/Avatar/Documenti.</summary>
    public int?           EntitaId        { get; set; }

    public bool           VisibileCliente { get; set; }
    public bool           Principale      { get; set; }
}
