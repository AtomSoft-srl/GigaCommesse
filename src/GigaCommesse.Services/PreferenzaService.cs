using GigaCommesse.Data.Repositories;
using GigaCommesse.Domain.Dtos;

namespace GigaCommesse.Services;

public sealed class PreferenzaService
{
    private readonly IPreferenzaRepository _repo;

    public PreferenzaService(IPreferenzaRepository repo) => _repo = repo;

    public Task<IReadOnlyList<PreferenzaDto>> ListaAsync(int operatoreId)
        => _repo.ListaAsync(operatoreId);

    public Task SetAsync(int operatoreId, string chiave, string valore)
        => _repo.SetAsync(operatoreId, chiave, valore);
}
