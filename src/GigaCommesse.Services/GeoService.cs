using GigaCommesse.Data.Repositories;
using GigaCommesse.Domain.Dtos;

namespace GigaCommesse.Services;

public sealed class GeoService
{
    private readonly IGeoRepository _repo;

    public GeoService(IGeoRepository repo) => _repo = repo;

    public Task<IReadOnlyList<ComuneDto>> SearchComuniAsync(
        string search, int limit = 15, CancellationToken ct = default)
        => _repo.SearchComuniAsync(search, limit, ct);
}
