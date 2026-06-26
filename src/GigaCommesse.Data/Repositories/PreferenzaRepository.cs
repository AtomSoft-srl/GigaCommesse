using GigaCommesse.Domain.Dtos;

namespace GigaCommesse.Data.Repositories;

public sealed class PreferenzaRepository : IPreferenzaRepository
{
    private readonly DbExecutor _exec;

    public PreferenzaRepository(DbExecutor exec) => _exec = exec;

    public Task<IReadOnlyList<PreferenzaDto>> ListaAsync(int operatoreId)
        => _exec.SpListaAsync<PreferenzaDto>(
               "AUTH.sp_PreferenzaOperatore_Lista",
               new { OperatoreId = operatoreId });

    public async Task SetAsync(int operatoreId, string chiave, string valore)
        => await _exec.SpContractAsync(
               "AUTH.sp_PreferenzaOperatore_Set",
               new { OperatoreId = operatoreId, Chiave = chiave, Valore = valore });
}
