using GigaCommesse.Domain.Dtos;

namespace GigaCommesse.Data.Repositories;

public interface IVersioneRepository
{
    Task<VersioneDto?> GetCorrenteAsync(CancellationToken ct = default);
}
