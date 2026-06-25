using System.Data;
using Dapper;
using GigaCommesse.Domain.Dtos;

namespace GigaCommesse.Data.Repositories;

public sealed class AnagraficaRepository : IAnagraficaRepository
{
    private readonly DbExecutor _exec;

    public AnagraficaRepository(DbExecutor exec) => _exec = exec;

    // ─────────────────────────────────────────────────────────────
    // LISTA  sp_Anagrafica_Lista
    //   rs0 = righe vAnagrafica   →   rs1 = contract
    // ─────────────────────────────────────────────────────────────
    public Task<IReadOnlyList<AnagraficaRigaDto>> ListaAsync(
        string? search, byte? tipoAnagId, bool soloAttivi, int tenantId, CancellationToken ct = default)
    {
        var p = new DynamicParameters();
        p.Add("@Search",     search);
        p.Add("@TipoAnagId", tipoAnagId, DbType.Byte);
        p.Add("@SoloAttivi", soloAttivi);
        p.Add("@TenantId",   tenantId);

        return _exec.SpListaAsync<AnagraficaRigaDto>("sp_Anagrafica_Lista", p, ct: ct);
    }

    // ─────────────────────────────────────────────────────────────
    // GET  sp_Anagrafica_Get
    //   trovato:       rs0=testata  →  rs1=tipi  →  rs2=contract
    //   non trovato:   rs0=contract (IsConsumed dopo rs0)
    // ─────────────────────────────────────────────────────────────
    public Task<AnagraficaDto?> GetAsync(int id, CancellationToken ct = default)
    {
        var p = new DynamicParameters();
        p.Add("@Id", id);

        return _exec.QueryMultipleAsync<AnagraficaDto?>(
            "sp_Anagrafica_Get", p,
            async grid =>
            {
                var dto = await grid.ReadFirstOrDefaultAsync<AnagraficaDto>();
                if (grid.IsConsumed) return null;          // rs0 era il contract (non trovato)

                var tipi = (await grid.ReadAsync<TipoAnagraficaDto>()).AsList();
                await _exec.CheckContractAsync(grid);
                dto!.Tipi = tipi;
                return dto;
            },
            ct: ct);
    }

    // ─────────────────────────────────────────────────────────────
    // CREA  sp_Anagrafica_Crea  →  contract + Id
    // ─────────────────────────────────────────────────────────────
    public async Task<int> CreaAsync(
        AnagraficaDto dto, int operatoreId, int tenantId, string? ip, CancellationToken ct = default)
    {
        var p = BuildWriteParams(dto, operatoreId, tenantId, ip);
        var result = await _exec.SpContractAsync("sp_Anagrafica_Crea", p, ct: ct);
        return result.Id ?? throw new InvalidOperationException(
            "sp_Anagrafica_Crea: Status=0 ma Id è NULL.");
    }

    // ─────────────────────────────────────────────────────────────
    // AGGIORNA  sp_Anagrafica_Aggiorna  →  contract
    // ─────────────────────────────────────────────────────────────
    public async Task AggiornaAsync(
        AnagraficaDto dto, int operatoreId, int tenantId, string? ip, CancellationToken ct = default)
    {
        var p = BuildWriteParams(dto, operatoreId, tenantId, ip);
        p.Add("@Id", dto.AnagraficaId);
        await _exec.SpContractAsync("sp_Anagrafica_Aggiorna", p, ct: ct);
    }

    // ─────────────────────────────────────────────────────────────
    // SET ATTIVO  sp_Anagrafica_SetAttivo  →  contract
    // ─────────────────────────────────────────────────────────────
    public async Task SetAttivoAsync(
        int id, bool attivo, int operatoreId, string? ip, CancellationToken ct = default)
    {
        var p = new DynamicParameters();
        p.Add("@Id",          id);
        p.Add("@Attivo",      attivo);
        p.Add("@OperatoreId", operatoreId);
        p.Add("@IP",          ip);
        await _exec.SpContractAsync("sp_Anagrafica_SetAttivo", p, ct: ct);
    }

    // ─────────────────────────────────────────────────────────────
    // LISTA TIPI  — lettura diretta TipoAnagrafica (lookup)
    // ─────────────────────────────────────────────────────────────
    public Task<IReadOnlyList<TipoAnagraficaDto>> ListaTipiAsync(CancellationToken ct = default) =>
        _exec.QueryAsync<TipoAnagraficaDto>(
            "SELECT TipoAnagId, Codice, Descrizione FROM dbo.TipoAnagrafica ORDER BY TipoAnagId",
            ct: ct);

    // ─────────────────────────────────────────────────────────────
    // FILI  sp_Anagrafica_Fili
    //   rs0 = 1 riga contatori   →   rs1 = contract
    // ─────────────────────────────────────────────────────────────
    public Task<AnagraficaFiliDto?> FiliAsync(int id, CancellationToken ct = default)
    {
        var p = new DynamicParameters();
        p.Add("@Id", id);

        return _exec.QueryMultipleAsync<AnagraficaFiliDto?>(
            "sp_Anagrafica_Fili", p,
            async grid =>
            {
                var dto = await grid.ReadFirstOrDefaultAsync<AnagraficaFiliDto>();
                await _exec.CheckContractAsync(grid);
                return dto;
            },
            ct: ct);
    }

    // ─────────────────────────────────────────────────────────────
    // INDIRIZZI  sp_Indirizzo_Lista
    //   rs0 = righe Indirizzo   →   rs1 = contract
    // ─────────────────────────────────────────────────────────────
    public Task<IReadOnlyList<IndirizzoDto>> IndirizziAsync(int anagraficaId, CancellationToken ct = default)
    {
        var p = new DynamicParameters();
        p.Add("@AnagraficaId", anagraficaId);
        return _exec.SpListaAsync<IndirizzoDto>("sp_Indirizzo_Lista", p, ct: ct);
    }

    // ─────────────────────────────────────────────────────────────
    // ACCOUNT  sp_AnagraficaAccount_Lista
    //   rs0 = righe Operatore   →   rs1 = contract
    // ─────────────────────────────────────────────────────────────
    public Task<IReadOnlyList<AnagraficaAccountDto>> AccountAsync(int anagraficaId, CancellationToken ct = default)
    {
        var p = new DynamicParameters();
        p.Add("@AnagraficaId", anagraficaId);
        return _exec.SpListaAsync<AnagraficaAccountDto>("sp_AnagraficaAccount_Lista", p, ct: ct);
    }

    // ─────────────────────────────────────────────────────────────
    // Helper: parametri comuni a Crea e Aggiorna
    // ─────────────────────────────────────────────────────────────
    private static DynamicParameters BuildWriteParams(AnagraficaDto dto, int operatoreId, int tenantId, string? ip)
    {
        var tipiCsv = dto.Tipi.Count > 0
            ? string.Join(',', dto.Tipi.Select(t => t.TipoAnagId))
            : null;

        var p = new DynamicParameters();
        p.Add("@Denominazione",    dto.Denominazione);
        p.Add("@OperatoreId",      operatoreId);
        p.Add("@PersonaGiuridica", dto.PersonaGiuridica);
        p.Add("@CF",               dto.CF);
        p.Add("@PIVA",             dto.PIVA);
        p.Add("@NatoA",            dto.NatoA);
        p.Add("@NatoIl",           dto.NatoIl);
        p.Add("@Indirizzo",        dto.Indirizzo);
        p.Add("@Cap",              dto.Cap);
        p.Add("@Comune",           dto.Comune);
        p.Add("@Prov",             dto.Prov);
        p.Add("@ComuneId",         dto.ComuneId);   // richiede sql/1082-comuni-sp-alter.sql
        p.Add("@Telefono",         dto.Telefono);
        p.Add("@Email",            dto.Email);
        p.Add("@PEC",              dto.PEC);
        p.Add("@IBAN",             dto.IBAN);
        p.Add("@Titolo",           dto.Titolo);
        p.Add("@Ordine",           dto.Ordine);
        p.Add("@NumAlbo",          dto.NumAlbo);
        p.Add("@Note",             dto.Note);
        p.Add("@TipiCsv",          tipiCsv);
        p.Add("@IP",               ip);
        p.Add("@TenantId",         tenantId);
        return p;
    }
}
