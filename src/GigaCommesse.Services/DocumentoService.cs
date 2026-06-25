using GigaCommesse.Data.Repositories;
using GigaCommesse.Domain.Dtos;

namespace GigaCommesse.Services;

/// <summary>
/// Servizio indice documenti. Gestisce solo metadati (chiave/percorso/stato).
/// Il file fisico e lo spostamento upload→docs sono responsabilità di DocumentoStorageService (Tappa 3).
/// L'area di accesso è verificata dal chiamante: Documento è cross-cutting (commesse, anagrafiche, articoli).
/// </summary>
public sealed class DocumentoService
{
    private readonly IDocumentoRepository _repo;
    private readonly ICurrentOperatore    _op;

    public DocumentoService(IDocumentoRepository repo, ICurrentOperatore op)
    {
        _repo = repo;
        _op   = op;
    }

    public Task<int> CreaAsync(DocumentoDto dto, CancellationToken ct = default)
    {
        RequireAutenticato();
        return _repo.CreaAsync(dto, _op.OperatoreId > 0 ? _op.OperatoreId : null, _op.Ip, null, ct);
    }

    public Task<DocumentoDto?> GetAsync(int documentoId, CancellationToken ct = default)
    {
        RequireAutenticato();
        return _repo.GetAsync(documentoId, ct);
    }

    public Task<IReadOnlyList<DocumentoDto>> ListaAsync(
        int? commessaId       = null,
        int? anagraficaId     = null,
        int? articoloId       = null,
        string? tipoDoc       = null,
        bool soloVisibiliCliente = false,
        CancellationToken ct  = default)
    {
        RequireAutenticato();
        return _repo.ListaAsync(commessaId, anagraficaId, articoloId, tipoDoc, soloVisibiliCliente, ct);
    }

    public Task SetStatoAsync(int documentoId, string stato, CancellationToken ct = default)
    {
        RequireAutenticato();
        return _repo.SetStatoAsync(
            documentoId, stato,
            _op.OperatoreId > 0 ? _op.OperatoreId : null,
            _op.Ip, null, ct);
    }

    private void RequireAutenticato()
    {
        if (_op.OperatoreId <= 0)
            throw new UnauthorizedAccessException("Operazione richiede un utente autenticato.");
    }
}
