using GigaCommesse.Data.Repositories;
using GigaCommesse.Domain.Dtos;

namespace GigaCommesse.Services;

public sealed class CatalogoErroreService
{
    private readonly ICatalogoErroreRepository _repo;

    public CatalogoErroreService(ICatalogoErroreRepository repo) => _repo = repo;

    public Task<CatalogoErroreDto?> GetByKBAsync(string codiceKB, CancellationToken ct = default)
        => _repo.GetByKBAsync(codiceKB, ct);

    public Task<ErrorLogDto?> GetErrorLogAsync(long id, CancellationToken ct = default)
        => _repo.GetErrorLogAsync(id, ct);
}
