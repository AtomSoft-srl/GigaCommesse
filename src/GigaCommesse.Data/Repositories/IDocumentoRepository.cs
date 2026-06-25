using GigaCommesse.Domain.Dtos;

namespace GigaCommesse.Data.Repositories;

public interface IDocumentoRepository
{
    /// <summary>Inserisce il record indice e ritorna il DocumentoId assegnato.</summary>
    Task<int> CreaAsync(DocumentoDto d, int? operatoreId, string? ip, string? ua,
        CancellationToken ct = default);

    /// <summary>Legge il singolo documento. Null se non trovato.</summary>
    Task<DocumentoDto?> GetAsync(int documentoId, CancellationToken ct = default);

    /// <summary>Lista filtrata per padre (CommessaId/AnagraficaId/ArticoloId) e/o tipo.</summary>
    Task<IReadOnlyList<DocumentoDto>> ListaAsync(
        int? commessaId, int? anagraficaId, int? articoloId,
        string? tipoDoc, bool soloVisibiliCliente,
        CancellationToken ct = default);

    /// <summary>Promuove lo stato (es. bozza → emesso).</summary>
    Task SetStatoAsync(int documentoId, string stato,
        int? operatoreId, string? ip, string? ua,
        CancellationToken ct = default);
}
