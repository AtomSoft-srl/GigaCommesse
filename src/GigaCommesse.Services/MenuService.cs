using GigaCommesse.Data.Repositories;
using GigaCommesse.Domain.Dtos;

namespace GigaCommesse.Services;

public sealed class MenuService
{
    private readonly IMenuRepository _repo;

    public MenuService(IMenuRepository repo) => _repo = repo;

    // Nessun controllo permessi: la SP filtra già per vPermessoOperatore e Attivo=1.
    public Task<IReadOnlyList<VoceMenuDto>> PerOperatoreAsync(
        int operatoreId, CancellationToken ct = default)
        => _repo.PerOperatoreAsync(operatoreId, ct);
}
