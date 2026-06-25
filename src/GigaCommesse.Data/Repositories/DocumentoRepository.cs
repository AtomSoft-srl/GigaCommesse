using Dapper;
using GigaCommesse.Domain.Dtos;

namespace GigaCommesse.Data.Repositories;

public sealed class DocumentoRepository : IDocumentoRepository
{
    private readonly DbExecutor _exec;

    public DocumentoRepository(DbExecutor exec) => _exec = exec;

    // ─────────────────────────────────────────────────────────────
    // CREA  sp_Documento_Crea
    //   rs0 = contract (Status, Messaggio, Id=DocumentoId)
    // ─────────────────────────────────────────────────────────────
    public async Task<int> CreaAsync(
        DocumentoDto d, int? operatoreId, string? ip, string? ua,
        CancellationToken ct = default)
    {
        var p = BuildWriteParams(d, operatoreId, ip, ua);
        var result = await _exec.SpContractAsync("sp_Documento_Crea", p, ct: ct);
        return result.Id ?? throw new InvalidOperationException(
            "sp_Documento_Crea: Status=0 ma Id è NULL.");
    }

    // ─────────────────────────────────────────────────────────────
    // GET  sp_Documento_Get
    //   rs0 = 0/1 righe   →   rs1 = contract
    // ─────────────────────────────────────────────────────────────
    public Task<DocumentoDto?> GetAsync(int documentoId, CancellationToken ct = default)
    {
        var p = new DynamicParameters();
        p.Add("@DocumentoId", documentoId);

        return _exec.QueryMultipleAsync<DocumentoDto?>(
            "sp_Documento_Get", p,
            async grid =>
            {
                var dto = await grid.ReadFirstOrDefaultAsync<DocumentoDto>();
                await _exec.CheckContractAsync(grid);
                return dto;
            },
            ct: ct);
    }

    // ─────────────────────────────────────────────────────────────
    // LISTA  sp_Documento_Lista
    //   rs0 = righe   →   rs1 = contract
    // ─────────────────────────────────────────────────────────────
    public Task<IReadOnlyList<DocumentoDto>> ListaAsync(
        int? commessaId, int? anagraficaId, int? articoloId,
        string? tipoDoc, bool soloVisibiliCliente,
        CancellationToken ct = default)
    {
        var p = new DynamicParameters();
        p.Add("@CommessaId",         commessaId);
        p.Add("@AnagraficaId",       anagraficaId);
        p.Add("@ArticoloId",         articoloId);
        p.Add("@TipoDoc",            tipoDoc);
        p.Add("@SoloVisibiliCliente", soloVisibiliCliente);

        return _exec.SpListaAsync<DocumentoDto>("sp_Documento_Lista", p, ct: ct);
    }

    // ─────────────────────────────────────────────────────────────
    // SET STATO  sp_Documento_SetStato
    //   rs0 = contract
    // ─────────────────────────────────────────────────────────────
    public async Task SetStatoAsync(
        int documentoId, string stato,
        int? operatoreId, string? ip, string? ua,
        CancellationToken ct = default)
    {
        var p = new DynamicParameters();
        p.Add("@DocumentoId", documentoId);
        p.Add("@Stato",       stato);
        p.Add("@OperatoreId", operatoreId);
        p.Add("@Ip",          ip);
        p.Add("@UserAgent",   ua);
        await _exec.SpContractAsync("sp_Documento_SetStato", p, ct: ct);
    }

    // ─────────────────────────────────────────────────────────────
    // Helper: parametri comuni a Crea (e future Aggiorna)
    // ─────────────────────────────────────────────────────────────
    private static DynamicParameters BuildWriteParams(
        DocumentoDto d, int? operatoreId, string? ip, string? ua)
    {
        var p = new DynamicParameters();
        p.Add("@TipoDoc",          d.TipoDoc);
        p.Add("@Percorso",         d.Percorso);
        p.Add("@NomeFile",         d.NomeFile);
        p.Add("@Mime",             d.Mime);
        p.Add("@Dimensione",       d.Dimensione);
        p.Add("@CommessaId",       d.CommessaId);
        p.Add("@AnagraficaId",     d.AnagraficaId);
        p.Add("@ArticoloId",       d.ArticoloId);
        p.Add("@Codice",           d.Codice);

        p.Add("@VisibileCliente",  d.VisibileCliente);
        p.Add("@Principale",       d.Principale);
        p.Add("@OperatoreId",      operatoreId);
        p.Add("@Ip",               ip);
        p.Add("@UserAgent",        ua);
        p.Add("@TenantId",         d.TenantId);
        return p;
    }
}
