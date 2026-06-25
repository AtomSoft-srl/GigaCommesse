using GigaCommesse.Domain.Dtos;

namespace GigaCommesse.Data.Repositories;

public interface ICatalogoErroreRepository
{
    Task<CatalogoErroreDto?> GetByKBAsync(string codiceKB, CancellationToken ct = default);
    Task<ErrorLogDto?>        GetErrorLogAsync(long id, CancellationToken ct = default);
}
