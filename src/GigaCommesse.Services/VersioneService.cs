using GigaCommesse.Data.Repositories;
using GigaCommesse.Domain.Dtos;

namespace GigaCommesse.Services;

public sealed class VersioneService
{
    private readonly IVersioneRepository _repo;

    public VersioneService(IVersioneRepository repo) => _repo = repo;

    public Task<VersioneDto?> GetCorrenteAsync(CancellationToken ct = default)
        => _repo.GetCorrenteAsync(ct);
}
