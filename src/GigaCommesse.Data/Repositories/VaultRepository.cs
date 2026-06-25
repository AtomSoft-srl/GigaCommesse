using System.Data;
using Dapper;
using GigaCommesse.Domain.Exceptions;

namespace GigaCommesse.Data.Repositories;

public sealed class VaultRepository : IVaultRepository
{
    private readonly ISqlConnectionFactory _factory;

    public VaultRepository(ISqlConnectionFactory factory) => _factory = factory;

    public async Task<string?> GetAsync(string categoria, string chiave)
    {
        using var conn = _factory.Create();

        var p = new DynamicParameters();
        p.Add("@Categoria", categoria);
        p.Add("@Chiave",    chiave);
        p.Add("@ValoreOut", dbType: DbType.String, direction: ParameterDirection.Output, size: -1);
        p.Add("@MsgOut",    dbType: DbType.String, direction: ParameterDirection.Output, size: 500);

        var contract = await conn.QueryFirstAsync<SpContract>(
            "SEC.sp_Vault_Get", p, commandType: CommandType.StoredProcedure);

        if (contract.Status != 0) throw new SpStatusException(contract.Status, contract.Messaggio);

        return p.Get<string?>("@ValoreOut");
    }
}

file sealed class SpContract
{
    public int     Status    { get; init; }
    public string? Messaggio { get; init; }
}
