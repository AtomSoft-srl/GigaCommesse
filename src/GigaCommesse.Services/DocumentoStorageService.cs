using GigaCommesse.Domain.Dtos;

namespace GigaCommesse.Services;

/// <summary>
/// Motore file: valida → copia in cartella di lavoro → sposta in docs → indicizza via DocumentoService.
/// Tassonomia tenant-first: {tenantId}/globale/{dominio}[/{entitaId}]  oppure  {tenantId}/{anagraficaId}/{dominio}.
/// Il TenantId NON arriva dalla UI: si legge da ICurrentOperatore (privacy strutturale).
/// Config da Impostazione (niente path/limiti hardcoded). Solo modo=disco implementato.
/// </summary>
public sealed class DocumentoStorageService
{
    private readonly ImpostazioneService _imp;
    private readonly DocumentoService    _doc;
    private readonly ICurrentOperatore   _op;

    public DocumentoStorageService(ImpostazioneService imp, DocumentoService doc, ICurrentOperatore op)
    {
        _imp = imp;
        _doc = doc;
        _op  = op;
    }

    // ─────────────────────────────────────────────────────────────────
    // SALVA: pipeline completa
    // tenantBersaglio: foro predisposto per il master cross-tenant (oggi non usato).
    // Default = tenant dell'operatore loggato (eredita dall'account).
    // ─────────────────────────────────────────────────────────────────
    public async Task<StorageEsito> SalvaAsync(
        StorageRichiesta r, int? tenantBersaglio = null, CancellationToken ct = default)
    {
        var tenantId = tenantBersaglio ?? _op.TenantId;

        // Guard-rail: file personale senza soggetto = vietato (niente file personale "orfano").
        if (r.Ambito == StorageAmbito.Personale && (r.AnagraficaId is null || r.AnagraficaId <= 0))
            return StorageEsito.Fallimento("File personale senza anagrafica: operazione rifiutata.");

        // 1. Config
        var modoDocs   = await _imp.GetValorePiattaformaAsync("storage.docs.modo")      ?? "disco";
        var pathLavoro = await _imp.GetValorePiattaformaAsync("storage.lavoro.path");
        var pathDocs   = await _imp.GetValorePiattaformaAsync("storage.docs.path");
        var urlDocs    = (await _imp.GetValorePiattaformaAsync("storage.docs.url")      ?? "").TrimEnd('/');
        var maxMbStr   = await _imp.GetValorePiattaformaAsync("storage.max_mb")         ?? "10";
        var tipiImg    = SplitCsv(await _imp.GetValorePiattaformaAsync("storage.tipi_immagine")  ?? "png,jpg,jpeg,webp,gif,svg");
        var tipiDoc    = SplitCsv(await _imp.GetValorePiattaformaAsync("storage.tipi_documento") ?? "pdf,docx,xlsx,dwg,dxf,zip");

        if (string.IsNullOrWhiteSpace(pathLavoro))
            return StorageEsito.Fallimento("storage.lavoro.path non configurato.");
        if (modoDocs == "disco" && string.IsNullOrWhiteSpace(pathDocs))
            return StorageEsito.Fallimento("storage.docs.path non configurato.");

        // 2. Valida estensione
        var ext = Path.GetExtension(r.NomeOriginale).TrimStart('.').ToLowerInvariant();
        var tuttiTipi = tipiImg.Concat(tipiDoc).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (!tuttiTipi.Contains(ext))
            return StorageEsito.Fallimento($"Tipo file '.{ext}' non consentito.");

        // 3. Valida dimensione
        var maxMb = int.TryParse(maxMbStr, out var mb) ? mb : 10;
        if (r.Contenuto.Length > (long)maxMb * 1024 * 1024)
            return StorageEsito.Fallimento($"File troppo grande (massimo {maxMb} MB).");

        // 4. Magic bytes (prima di scrivere)
        var (magicOk, magicMsg) = ValidaMagicBytes(r.Contenuto, ext);
        if (!magicOk)
            return StorageEsito.Fallimento(magicMsg);

        // ── Validazioni superate ──────────────────────────────────────

        // 5. Scrivi in cartella di lavoro (nome temporaneo GUID)
        Directory.CreateDirectory(pathLavoro!);
        string? tempPath = Path.Combine(pathLavoro!, Guid.NewGuid().ToString("N"));
        await File.WriteAllBytesAsync(tempPath, r.Contenuto, ct);

        string? destPath = null;
        try
        {
            // 6. Percorso di destinazione (tenant-first)
            var nomeFisico  = $"{Guid.NewGuid():N}.{ext}";
            var sezRel      = CalcolaCartellaRelativa(tenantId, r);
            var percorsoRel = $"{sezRel}/{nomeFisico}"; // forward-slash per URL/DB

            if (modoDocs == "disco")
            {
                var destDir = Path.Combine(
                    pathDocs!, sezRel.Replace('/', Path.DirectorySeparatorChar));
                Directory.CreateDirectory(destDir);
                destPath = Path.Combine(destDir, nomeFisico);

                try { File.Move(tempPath, destPath); }
                catch (IOException)
                {
                    File.Copy(tempPath, destPath, overwrite: false);
                    File.Delete(tempPath);
                }
                tempPath = null;
            }
            else
            {
                throw new NotImplementedException("modo http: Tappa futura");
            }

            // 7. Indicizza
            var dto = new DocumentoDto
            {
                TipoDoc         = r.TipoDoc,
                Percorso        = percorsoRel,
                NomeFile        = r.NomeOriginale,
                Mime            = EstimaMime(ext),
                Dimensione      = r.Contenuto.Length,
                TenantId        = tenantId,
                CommessaId      = r.Dominio == StorageDominio.Commesse ? r.EntitaId    : null,
                ArticoloId      = r.Dominio == StorageDominio.Articoli ? r.EntitaId    : null,
                AnagraficaId    = r.Ambito  == StorageAmbito.Personale ? r.AnagraficaId : null,
                VisibileCliente = r.VisibileCliente,
                Principale      = r.Principale,
            };
            var documentoId = await _doc.CreaAsync(dto, ct);

            // 8. Esito
            var url = urlDocs.Length > 0 ? $"{urlDocs}/{percorsoRel}" : null;
            return new StorageEsito
            {
                Ok               = true,
                Messaggio        = "File salvato.",
                DocumentoId      = documentoId,
                Url              = url,
                PercorsoRelativo = percorsoRel,
            };
        }
        catch
        {
            if (tempPath is not null) TryDelete(tempPath);
            if (destPath is not null) TryDelete(destPath);
            throw;
        }
    }

    // ─────────────────────────────────────────────────────────────────
    // LISTA ASSET (galleria parametrica per ambito/dominio/tenant) — sostituisce ListaAssetSistemaAsync
    // ─────────────────────────────────────────────────────────────────
    public async Task<IReadOnlyList<string>> ListaAssetAsync(
        StorageAmbito ambito, StorageDominio dominio,
        int? anagraficaId = null, int? entitaId = null, int? tenantBersaglio = null)
    {
        var modoDocs = await _imp.GetValorePiattaformaAsync("storage.docs.modo") ?? "disco";
        if (modoDocs != "disco")
            throw new NotImplementedException("modo http: Tappa futura");

        var pathDocs = await _imp.GetValorePiattaformaAsync("storage.docs.path");
        if (string.IsNullOrWhiteSpace(pathDocs))
            return [];
        var urlDocs = (await _imp.GetValorePiattaformaAsync("storage.docs.url") ?? "").TrimEnd('/');

        var tenantId = tenantBersaglio ?? _op.TenantId;
        if (ambito == StorageAmbito.Personale && (anagraficaId is null || anagraficaId <= 0))
            return []; // niente galleria personale senza soggetto

        var r = new StorageRichiesta
        {
            Ambito = ambito, Dominio = dominio, AnagraficaId = anagraficaId, EntitaId = entitaId
        };
        var sezRel = CalcolaCartellaRelativa(tenantId, r);

        var dirFisica = Path.Combine(pathDocs, sezRel.Replace('/', Path.DirectorySeparatorChar));
        if (!Directory.Exists(dirFisica))
            return [];

        var files = Directory.GetFiles(dirFisica);
        return urlDocs.Length > 0
            ? files.Select(f => $"{urlDocs}/{sezRel}/{Path.GetFileName(f)}").ToList()
            : files.Select(f => Path.GetFileName(f) ?? "").ToList();
    }

    // ─────────────────────────────────────────────────────────────────
    // Tassonomia tenant-first
    // ─────────────────────────────────────────────────────────────────
    private static string CalcolaCartellaRelativa(int tenantId, StorageRichiesta r)
    {
        var ramo = r.Ambito == StorageAmbito.Personale
            ? r.AnagraficaId!.Value.ToString()   // confine personale: sotto l'anagrafica del soggetto
            : "globale";                          // proprieta del tenant
        var dominio = DominioCartella(r.Dominio);
        var coda    = r.EntitaId.HasValue ? $"/{r.EntitaId.Value}" : "";
        return $"{tenantId}/{ramo}/{dominio}{coda}";
    }

    private static string DominioCartella(StorageDominio d) => d switch
    {
        StorageDominio.Branding  => "branding",
        StorageDominio.Articoli  => "articoli",
        StorageDominio.Commesse  => "commesse",
        StorageDominio.Avatar    => "avatar",
        StorageDominio.Documenti => "documenti",
        _                        => "vari"
    };

    // ─────────────────────────────────────────────────────────────────
    // Helpers (invariati)
    // ─────────────────────────────────────────────────────────────────
    private static (bool ok, string msg) ValidaMagicBytes(byte[] data, string ext)
    {
        if (data.Length < 4)
            return (false, "File troppo corto per essere valido.");

        return ext switch
        {
            "png"  => Matches(data, 0x89, 0x50, 0x4E, 0x47) ? (true, "") : (false, "Il file non è un PNG valido."),
            "jpg" or "jpeg" => Matches(data, 0xFF, 0xD8, 0xFF) ? (true, "") : (false, "Il file non è un JPEG valido."),
            "pdf"  => Matches(data, 0x25, 0x50, 0x44, 0x46) ? (true, "") : (false, "Il file non è un PDF valido."),
            "webp" => data.Length >= 12 && Matches(data, 0x52, 0x49, 0x46, 0x46) && MatchesAt(data, 8, 0x57, 0x45, 0x42, 0x50)
                          ? (true, "") : (false, "Il file non è un WEBP valido."),
            "gif"  => Matches(data, 0x47, 0x49, 0x46, 0x38) ? (true, "") : (false, "Il file non è un GIF valido."),
            "svg"  => IsSvg(data) ? (true, "") : (false, "Il file non è un SVG valido."),
            _      => (true, "")
        };
    }

    private static bool Matches(byte[] data, params byte[] magic)
    {
        for (int i = 0; i < magic.Length; i++)
            if (data[i] != magic[i]) return false;
        return true;
    }

    private static bool MatchesAt(byte[] data, int offset, params byte[] magic)
    {
        if (data.Length < offset + magic.Length) return false;
        for (int i = 0; i < magic.Length; i++)
            if (data[offset + i] != magic[i]) return false;
        return true;
    }

    private static bool IsSvg(byte[] data)
    {
        try
        {
            var testo   = System.Text.Encoding.UTF8.GetString(data, 0, Math.Min(data.Length, 512));
            var trimmed = testo.TrimStart();
            return trimmed.StartsWith("<?xml", StringComparison.OrdinalIgnoreCase)
                || trimmed.StartsWith("<svg",  StringComparison.OrdinalIgnoreCase);
        }
        catch { return false; }
    }

    private static string EstimaMime(string ext) => ext switch
    {
        "png"  => "image/png",
        "jpg" or "jpeg" => "image/jpeg",
        "webp" => "image/webp",
        "gif"  => "image/gif",
        "svg"  => "image/svg+xml",
        "pdf"  => "application/pdf",
        "docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        "xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        "dwg"  => "application/acad",
        "dxf"  => "application/dxf",
        "zip"  => "application/zip",
        _      => "application/octet-stream"
    };

    private static HashSet<string> SplitCsv(string csv) =>
        csv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
           .ToHashSet(StringComparer.OrdinalIgnoreCase);

    private static void TryDelete(string path)
    {
        try { File.Delete(path); } catch { /* best effort */ }
    }
}
