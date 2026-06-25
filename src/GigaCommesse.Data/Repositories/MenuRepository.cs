using Dapper;
using GigaCommesse.Domain.Dtos;

namespace GigaCommesse.Data.Repositories;

public sealed class MenuRepository : IMenuRepository
{
    private readonly DbExecutor _exec;

    public MenuRepository(DbExecutor exec) => _exec = exec;

    // sp_Menu_PerOperatore: rs0 = voci visibili, rs1 = contract
    // silent=true: il caricamento del menu non altera la StatusBar
    public Task<IReadOnlyList<VoceMenuDto>> PerOperatoreAsync(
        int operatoreId, CancellationToken ct = default)
    {
        var p = new DynamicParameters();
        p.Add("@OperatoreId", operatoreId);

        return _exec.SpListaAsync<VoceMenuDto>("sp_Menu_PerOperatore", p, silent: true, ct: ct);
    }
}
