using GigaCommesse.Domain.Dtos;
using GigaCommesse.Domain.Exceptions;

namespace GigaCommesse.Data.Repositories;

public sealed class CatalogoErroreRepository : ICatalogoErroreRepository
{
    private readonly DbExecutor _exec;

    public CatalogoErroreRepository(DbExecutor exec) => _exec = exec;

    // ─────────────────────────────────────────────────────────────
    // sp_CatalogoErrore_GetByCodice @CodiceKB
    //   rs0 = riga (CodiceKB, Titolo, Spiegazione, CosaFare)
    //   rs1 = contract
    // ─────────────────────────────────────────────────────────────
    public async Task<CatalogoErroreDto?> GetByKBAsync(
        string codiceKB, CancellationToken ct = default)
    {
        try
        {
            var rows = await _exec.SpListaAsync<CatalogoErroreDto>(
                "sp_CatalogoErrore_GetByCodice",
                new { CodiceKB = codiceKB },
                silent: true, ct: ct);

            return rows.FirstOrDefault();
        }
        catch (SpStatusException)
        {
            return null; // non trovato / Status != 0
        }
        catch
        {
            return null; // SP non ancora creata (1077 non eseguito) o DB non raggiungibile
        }
    }

    // ─────────────────────────────────────────────────────────────
    // Lettura diretta ErrorLog per il blocco admin della KB page
    // ─────────────────────────────────────────────────────────────
    public async Task<ErrorLogDto?> GetErrorLogAsync(long id, CancellationToken ct = default)
    {
        var rows = await _exec.QueryAsync<ErrorLogDto>(
            """
            SELECT Id, Livello, Sorgente, Messaggio, Eccezione, StackTrace,
                   UtenteId, IP, CreatedAt
            FROM   dbo.ErrorLog
            WHERE  Id = @Id
            """,
            new { Id = id }, ct: ct);

        return rows.FirstOrDefault();
    }
}
