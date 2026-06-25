using Dapper;
using GigaCommesse.Domain.Dtos;
using GigaCommesse.Domain.Exceptions;

namespace GigaCommesse.Data.Repositories;

public sealed class GeoRepository : IGeoRepository
{
    private readonly DbExecutor _exec;

    public GeoRepository(DbExecutor exec) => _exec = exec;

    // GEO.sp_Comuni_Search @Search, @Limit
    //   rs0 = Id, Nome, CAP, ProvinciaSigla, ProvinciaNome, NomeCompleto
    //   rs1 = contract
    // silent=true: nessuno spinner nella StatusBar durante la digitazione
    public async Task<IReadOnlyList<ComuneDto>> SearchComuniAsync(
        string search, int limit = 15, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(search) || search.Length < 2)
            return [];

        try
        {
            var p = new DynamicParameters();
            p.Add("@Search", search.Trim());
            p.Add("@Limit",  Math.Clamp(limit, 1, 100));

            return await _exec.SpListaAsync<ComuneDto>(
                "GEO.sp_Comuni_Search", p, silent: true, ct: ct);
        }
        catch (OperationCanceledException) { throw; }
        catch { return []; } // errori silenziosi: autocomplete non bloccante
    }
}
