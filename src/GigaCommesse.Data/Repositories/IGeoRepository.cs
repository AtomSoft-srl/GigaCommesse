using GigaCommesse.Domain.Dtos;

namespace GigaCommesse.Data.Repositories;

public interface IGeoRepository
{
    /// <summary>Cerca comuni per prefisso nome (≥2 caratteri). Restituisce lista vuota su errore.</summary>
    Task<IReadOnlyList<ComuneDto>> SearchComuniAsync(
        string search, int limit = 15, CancellationToken ct = default);
}
