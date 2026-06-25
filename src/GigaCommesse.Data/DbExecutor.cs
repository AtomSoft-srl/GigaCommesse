using System.Data;
using System.Runtime.CompilerServices;
using Dapper;
using GigaCommesse.Domain;
using GigaCommesse.Domain.Exceptions;
using Microsoft.Extensions.Logging;

namespace GigaCommesse.Data;

/// <summary>
/// Punto unico di accesso al DB: apre connessione, esegue Dapper, notifica IAppStatus.
/// Scoped — stessa istanza di IAppStatus usata da StatusBar nel circuito interattivo.
/// </summary>
public sealed class DbExecutor
{
    private readonly ISqlConnectionFactory _factory;
    private readonly IAppStatus            _status;
    private readonly ILogger<DbExecutor>   _logger;

    public DbExecutor(
        ISqlConnectionFactory factory,
        IAppStatus            status,
        ILogger<DbExecutor>   logger)
    {
        _factory = factory;
        _status  = status;
        _logger  = logger;

        _logger.LogDebug("DbExecutor: IAppStatus#{Id}", RuntimeHelpers.GetHashCode(status));
    }

    // ─────────────────────────────────────────────────────────────
    // SP con pattern: rs0 = righe, rs1 = contract
    // ─────────────────────────────────────────────────────────────
    public async Task<IReadOnlyList<T>> SpListaAsync<T>(
        string sp, object? param = null, bool silent = false,
        CancellationToken ct = default)
    {
        if (!silent) _status.Begin();
        try
        {
            using var conn = _factory.Create();
            using var grid = await conn.QueryMultipleAsync(
                new CommandDefinition(sp, param, commandType: CommandType.StoredProcedure, cancellationToken: ct));

            var rows     = (await grid.ReadAsync<T>()).AsList();
            var contract = await grid.ReadFirstAsync<SpRow>();

            if (contract.Status != 0)
                throw new SpStatusException(contract.Status, contract.Messaggio);

            if (!silent) _status.Success(conteggio: rows.Count);
            return rows;
        }
        catch (SpStatusException ex)
        {
            if (!silent) await NotificaSpErroreAsync(sp, ex);
            throw;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            var errorId = await LogErroreAsync(ex, sp);
            if (!silent) _status.Error($"Errore tecnico #{errorId}", "/aiuto/errori/tecnico");
            throw;
        }
    }

    // ─────────────────────────────────────────────────────────────
    // SP multi-result-set generica: il callback legge i grid
    // ─────────────────────────────────────────────────────────────
    public async Task<TResult> QueryMultipleAsync<TResult>(
        string sp, object? param,
        Func<SqlMapper.GridReader, Task<TResult>> read,
        bool silent = false, CancellationToken ct = default)
    {
        if (!silent) _status.Begin();
        try
        {
            using var conn = _factory.Create();
            using var grid = await conn.QueryMultipleAsync(
                new CommandDefinition(sp, param, commandType: CommandType.StoredProcedure, cancellationToken: ct));

            var result = await read(grid);

            if (!silent) _status.Success();
            return result;
        }
        catch (SpStatusException ex)
        {
            if (!silent) await NotificaSpErroreAsync(sp, ex);
            throw;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            var errorId = await LogErroreAsync(ex, sp);
            if (!silent) _status.Error($"Errore tecnico #{errorId}", "/aiuto/errori/tecnico");
            throw;
        }
    }

    // ─────────────────────────────────────────────────────────────
    // SP write: rs unico = contract (Status, Messaggio[, Id])
    // ─────────────────────────────────────────────────────────────
    public async Task<DbContract> SpContractAsync(
        string sp, object? param = null, bool silent = false,
        CancellationToken ct = default)
    {
        if (!silent) _status.Begin();
        try
        {
            using var conn = _factory.Create();
            var row = await conn.QueryFirstAsync<SpRow>(
                new CommandDefinition(sp, param, commandType: CommandType.StoredProcedure, cancellationToken: ct));

            if (row.Status != 0)
                throw new SpStatusException(row.Status, row.Messaggio);

            if (!silent) _status.Success();
            return new DbContract(row.Status, row.Messaggio, row.Id);
        }
        catch (SpStatusException ex)
        {
            if (!silent) await NotificaSpErroreAsync(sp, ex);
            throw;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            var errorId = await LogErroreAsync(ex, sp);
            if (!silent) _status.Error($"Errore tecnico #{errorId}", "/aiuto/errori/tecnico");
            throw;
        }
    }

    // ─────────────────────────────────────────────────────────────
    // SP singleton: un solo RS, prima riga = T con Status come COLONNA.
    // Pensato per le SP che restituiscono payload+esito nello stesso SELECT
    // (es. sp_Auth_RichiediOtp, sp_Auth_VerificaOtp).
    // T deve esporre la proprietà int Status (e string? Messaggio).
    // ─────────────────────────────────────────────────────────────
    public async Task<T?> SpSingletonAsync<T>(
        string sp, object? param = null, bool silent = false,
        CancellationToken ct = default) where T : class
    {
        if (!silent) _status.Begin();
        try
        {
            using var conn = _factory.Create();
            var result = await conn.QueryFirstOrDefaultAsync<T>(
                new CommandDefinition(sp, param, commandType: CommandType.StoredProcedure, cancellationToken: ct));

            var status    = (int?)typeof(T).GetProperty("Status")?.GetValue(result) ?? 0;
            var messaggio = typeof(T).GetProperty("Messaggio")?.GetValue(result) as string;

            if (status != 0)
                throw new SpStatusException(status, messaggio);

            if (!silent) _status.Success();
            return result;
        }
        catch (SpStatusException ex)
        {
            if (!silent) await NotificaSpErroreAsync(sp, ex);
            throw;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            var errorId = await LogErroreAsync(ex, sp);
            if (!silent) _status.Error($"Errore tecnico #{errorId}", "/aiuto/errori/tecnico");
            throw;
        }
    }

    // ─────────────────────────────────────────────────────────────
    // SQL grezzo (lookup/view): nessuna notifica (silent per default)
    // ─────────────────────────────────────────────────────────────
    public async Task<IReadOnlyList<T>> QueryAsync<T>(
        string sql, object? param = null, CancellationToken ct = default)
    {
        using var conn = _factory.Create();
        var result = await conn.QueryAsync<T>(
            new CommandDefinition(sql, param, commandType: CommandType.Text, cancellationToken: ct));
        return result.AsList();
    }

    // ─────────────────────────────────────────────────────────────
    // Helper per callback di QueryMultipleAsync: legge il contract
    // finale e lancia SpStatusException se Status != 0.
    // ─────────────────────────────────────────────────────────────
    public async Task CheckContractAsync(SqlMapper.GridReader grid)
    {
        var row = await grid.ReadFirstAsync<SpRow>();
        if (row.Status != 0)
            throw new SpStatusException(row.Status, row.Messaggio);
    }

    // ─────────────────────────────────────────────────────────────
    // Notifica errore SP: cerca in CatalogoErrore (Sorgente, Status)
    // → catalogato+Mostrabile → Titolo cliccabile
    // → non catalogato         → sp_LogErrore → "errore tecnico #id"
    // Mai mostra il messaggio grezzo SQL all'utente.
    // ─────────────────────────────────────────────────────────────
    private async Task NotificaSpErroreAsync(string sorgente, SpStatusException ex)
    {
        var cat = await LookupCatalogoAsync(sorgente, ex.Status);
        if (cat is { Mostrabile: true })
        {
            _status.Error(cat.Titolo, $"/aiuto/errori/{cat.CodiceKB}");
        }
        else
        {
            var errorId = await LogErroreSpAsync(sorgente, ex);
            _status.Error($"Errore tecnico #{errorId}", "/aiuto/errori/tecnico");
        }
    }

    private async Task<CatalogoRow?> LookupCatalogoAsync(string sorgente, int status)
    {
        try
        {
            using var conn = _factory.Create();
            return await conn.QueryFirstOrDefaultAsync<CatalogoRow>(
                """
                SELECT TOP 1 CodiceKB, Titolo, CAST(Mostrabile AS BIT) AS Mostrabile
                FROM   dbo.CatalogoErrore
                WHERE  Sorgente = @Sorgente AND Status = @Status AND Attivo = 1
                """,
                new { Sorgente = sorgente, Status = status });
        }
        catch
        {
            // Tabella non ancora creata (1077 non eseguito) o DB irraggiungibile
            return null;
        }
    }

    // ─────────────────────────────────────────────────────────────
    // Logging: errori tecnici (eccezioni) → LIVELLO ERROR
    // ─────────────────────────────────────────────────────────────
    private async Task<long> LogErroreAsync(Exception ex, string sorgente)
    {
        try
        {
            using var conn = _factory.Create();
            var p = new DynamicParameters();
            p.Add("@Sorgente",    Trim($"DbExecutor:{sorgente}", 800));
            p.Add("@Messaggio",   Trim(ex.Message,               3000));
            p.Add("@UtenteId",    (int?)null);
            p.Add("@IP",          (string?)null);
            p.Add("@Livello",     "ERROR");
            p.Add("@Eccezione",   Trim(ex.GetType().FullName,    2000));
            p.Add("@StackTrace",  Trim(ex.StackTrace,            3000));
            p.Add("@Url",         (string?)null);
            p.Add("@MetodoHttp",  (string?)null);
            p.Add("@RequestBody", (string?)null);
            p.Add("@MsgOut",      dbType: DbType.String, direction: ParameterDirection.Output, size: 1000);
            p.Add("@ErrorIdOut",  dbType: DbType.Int64,  direction: ParameterDirection.Output);

            await conn.ExecuteAsync("dbo.sp_LogErrore", p, commandType: CommandType.StoredProcedure);

            var errorId = p.Get<long?>("@ErrorIdOut") ?? 0;
            _logger.LogError(ex, "DbExecutor [{Sp}] ErrorId={Id}", sorgente, errorId);
            return errorId;
        }
        catch (Exception logEx)
        {
            _logger.LogWarning(logEx, "sp_LogErrore non raggiungibile");
            return 0;
        }
    }

    // Logging: errori SP non catalogati (SpStatusException) → LIVELLO WARN
    private async Task<long> LogErroreSpAsync(string sorgente, SpStatusException ex)
    {
        try
        {
            using var conn = _factory.Create();
            var p = new DynamicParameters();
            p.Add("@Sorgente",    Trim(sorgente,                          800));
            p.Add("@Messaggio",   Trim(ex.Message,                        3000));
            p.Add("@UtenteId",    (int?)null);
            p.Add("@IP",          (string?)null);
            p.Add("@Livello",     "WARN");
            p.Add("@Eccezione",   $"SpStatusException(Status={ex.Status})");
            p.Add("@StackTrace",  (string?)null);
            p.Add("@Url",         (string?)null);
            p.Add("@MetodoHttp",  (string?)null);
            p.Add("@RequestBody", (string?)null);
            p.Add("@MsgOut",      dbType: DbType.String, direction: ParameterDirection.Output, size: 1000);
            p.Add("@ErrorIdOut",  dbType: DbType.Int64,  direction: ParameterDirection.Output);

            await conn.ExecuteAsync("dbo.sp_LogErrore", p, commandType: CommandType.StoredProcedure);

            return p.Get<long?>("@ErrorIdOut") ?? 0;
        }
        catch
        {
            return 0;
        }
    }

    private static string? Trim(string? s, int max) =>
        s is null ? null : s.Length <= max ? s : s[..max];

    // I tipi privati devono essere nested (le classi file-local non possono apparire
    // nelle firme di metodi privati di classi non-file-local — CS9051)
    private sealed class SpRow
    {
        public int     Status    { get; init; }
        public string? Messaggio { get; init; }
        public int?    Id        { get; init; }
    }

    private sealed class CatalogoRow
    {
        public string CodiceKB   { get; init; } = "";
        public string Titolo     { get; init; } = "";
        public bool   Mostrabile { get; init; }
    }
}

/// <summary>Risultato di SpContractAsync: Status, Messaggio e Id opzionale.</summary>
public sealed record DbContract(int Status, string? Messaggio, int? Id = null);
