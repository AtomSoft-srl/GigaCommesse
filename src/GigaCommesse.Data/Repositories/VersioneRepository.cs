using GigaCommesse.Domain.Dtos;
using GigaCommesse.Domain.Exceptions;

namespace GigaCommesse.Data.Repositories;

public sealed class VersioneRepository : IVersioneRepository
{
    private readonly DbExecutor _exec;

    public VersioneRepository(DbExecutor exec) => _exec = exec;

    // sp_Versione_Corrente — nessun parametro
    //   rs0 = singola riga (Versione, DataPubblicazione, DescrizioneMini, DescrizioneEstesa)
    //   rs1 = contract
    // Status != 0 se app.versione_corrente non è impostata → null
    public async Task<VersioneDto?> GetCorrenteAsync(CancellationToken ct = default)
    {
        try
        {
            var rows = await _exec.SpListaAsync<VersioneDto>(
                "sp_Versione_Corrente",
                param:  null,
                silent: true,
                ct:     ct);

            return rows.FirstOrDefault();
        }
        catch (SpStatusException)
        {
            return null; // versione non impostata in Impostazione
        }
        catch
        {
            return null; // 1079 non eseguito o DB non raggiungibile
        }
    }
}
