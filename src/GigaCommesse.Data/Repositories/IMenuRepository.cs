using GigaCommesse.Domain.Dtos;

namespace GigaCommesse.Data.Repositories;

public interface IMenuRepository
{
    Task<IReadOnlyList<VoceMenuDto>> PerOperatoreAsync(int operatoreId, CancellationToken ct = default);
}
