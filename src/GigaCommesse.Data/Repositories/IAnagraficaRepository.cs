using GigaCommesse.Domain.Dtos;

namespace GigaCommesse.Data.Repositories;

public interface IAnagraficaRepository
{
    Task<IReadOnlyList<AnagraficaRigaDto>> ListaAsync(
        string? search, byte? tipoAnagId, bool soloAttivi, int tenantId,
        CancellationToken ct = default);

    Task<AnagraficaDto?> GetAsync(int id, CancellationToken ct = default);

    Task<int> CreaAsync(AnagraficaDto dto, int operatoreId, int tenantId, string? ip,
        CancellationToken ct = default);

    Task AggiornaAsync(AnagraficaDto dto, int operatoreId, int tenantId, string? ip,
        CancellationToken ct = default);

    Task SetAttivoAsync(int id, bool attivo, int operatoreId, string? ip,
        CancellationToken ct = default);

    Task<IReadOnlyList<TipoAnagraficaDto>> ListaTipiAsync(CancellationToken ct = default);

    Task<AnagraficaFiliDto?> FiliAsync(int id, CancellationToken ct = default);

    Task<IReadOnlyList<IndirizzoDto>> IndirizziAsync(int anagraficaId, CancellationToken ct = default);

    Task<IReadOnlyList<AnagraficaAccountDto>> AccountAsync(int anagraficaId, CancellationToken ct = default);
}
