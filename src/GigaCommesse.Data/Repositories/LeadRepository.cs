using Dapper;
using GigaCommesse.Domain.Dtos;

namespace GigaCommesse.Data.Repositories;

public sealed class LeadRepository : ILeadRepository
{
    private readonly DbExecutor _exec;

    public LeadRepository(DbExecutor exec) => _exec = exec;

    // ─────────────────────────────────────────────────────────────
    // LISTA  sp_Lead_Lista
    //   rs0 = righe vLead   →   rs1 = contract
    // ─────────────────────────────────────────────────────────────
    public Task<IReadOnlyList<LeadRigaDto>> ListaAsync(
        string? search, string? stato, string? temperatura,
        bool soloMiei, int operatoreId, CancellationToken ct = default)
    {
        var p = new DynamicParameters();
        p.Add("@Search",      search);
        p.Add("@Stato",       stato);
        p.Add("@Temperatura", temperatura);
        p.Add("@SoloMiei",    soloMiei);
        p.Add("@OperatoreId", operatoreId);
        return _exec.SpListaAsync<LeadRigaDto>("sp_Lead_Lista", p, ct: ct);
    }

    // ─────────────────────────────────────────────────────────────
    // GET  sp_Lead_Get
    //   rs0 = 1 riga vLead   →   rs1 = contract
    // ─────────────────────────────────────────────────────────────
    public Task<LeadRigaDto?> GetAsync(int id, CancellationToken ct = default)
    {
        var p = new DynamicParameters();
        p.Add("@Id", id);
        return _exec.QueryMultipleAsync<LeadRigaDto?>(
            "sp_Lead_Get", p,
            async grid =>
            {
                var dto = await grid.ReadFirstOrDefaultAsync<LeadRigaDto>();
                await _exec.CheckContractAsync(grid);
                return dto;
            },
            ct: ct);
    }

    // ─────────────────────────────────────────────────────────────
    // HOME RIEPILOGO  sp_Lead_HomeRiepilogo
    //   rs0 = metriche (1 riga)
    //   rs1 = "da fare oggi"
    //   rs2 = "si raffreddano"
    //   rs3 = "hanno risposto"
    //   rs4 = contract
    // ─────────────────────────────────────────────────────────────
    public Task<LeadHomeDto> HomeRiepilogoAsync(int operatoreId, CancellationToken ct = default)
    {
        var p = new DynamicParameters();
        p.Add("@OperatoreId", operatoreId);
        return _exec.QueryMultipleAsync<LeadHomeDto>(
            "sp_Lead_HomeRiepilogo", p,
            async grid =>
            {
                var metriche  = await grid.ReadFirstOrDefaultAsync<LeadHomeMetricheDto>() ?? new();
                var daFare    = (await grid.ReadAsync<LeadHomeDafareDto>()).ToList();
                var raffreddi = (await grid.ReadAsync<LeadHomeRaffreddiDto>()).ToList();
                var risposto  = (await grid.ReadAsync<LeadHomeRispostoDto>()).ToList();
                await _exec.CheckContractAsync(grid);
                return new LeadHomeDto
                {
                    Metriche      = metriche,
                    DaFare        = daFare,
                    Raffreddi     = raffreddi,
                    HannoRisposto = risposto,
                };
            },
            ct: ct);
    }

    // ─────────────────────────────────────────────────────────────
    // ATTIVITÀ  sp_LeadAttivita_Lista
    //   rs0 = righe attività   →   rs1 = contract
    // ─────────────────────────────────────────────────────────────
    public Task<IReadOnlyList<LeadAttivitaDto>> AttivitaAsync(int leadId, CancellationToken ct = default)
    {
        var p = new DynamicParameters();
        p.Add("@LeadId", leadId);
        return _exec.SpListaAsync<LeadAttivitaDto>("sp_LeadAttivita_Lista", p, ct: ct);
    }

    // ─────────────────────────────────────────────────────────────
    // AGGIUNGI ATTIVITÀ  sp_LeadAttivita_Aggiungi  →  contract + AttivitaId
    // ─────────────────────────────────────────────────────────────
    public async Task<int> AggiungiAttivitaAsync(
        int leadId, string tipo, string? direzione, string? canale,
        string? titolo, string? nota, int operatoreId,
        int? documentoId, DateTime? dataEvento, CancellationToken ct = default)
    {
        var p = new DynamicParameters();
        p.Add("@LeadId",      leadId);
        p.Add("@Tipo",        tipo);
        p.Add("@Direzione",   direzione);
        p.Add("@Canale",      canale);
        p.Add("@Titolo",      titolo);
        p.Add("@Nota",        nota);
        p.Add("@OperatoreId", operatoreId);
        p.Add("@DocumentoId", documentoId);
        p.Add("@DataEvento",  dataEvento);
        var result = await _exec.SpContractAsync("sp_LeadAttivita_Aggiungi", p, ct: ct);
        return result.Id ?? 0;
    }

    // ─────────────────────────────────────────────────────────────
    // SET STATO  sp_Lead_SetStato  →  contract
    // ─────────────────────────────────────────────────────────────
    public async Task SetStatoAsync(int id, string stato, int operatoreId, CancellationToken ct = default)
    {
        var p = new DynamicParameters();
        p.Add("@Id",          id);
        p.Add("@Stato",       stato);
        p.Add("@OperatoreId", operatoreId);
        await _exec.SpContractAsync("sp_Lead_SetStato", p, ct: ct);
    }

    // ─────────────────────────────────────────────────────────────
    // CONVERSAZIONE AI  sp_LeadConversazione_Get
    //   rs0 = testata (1 riga)   →   rs1 = messaggi   →   rs2 = contract
    // ─────────────────────────────────────────────────────────────
    public Task<LeadConversazioneDto?> ConversazioneAsync(int leadId, CancellationToken ct = default)
    {
        var p = new DynamicParameters();
        p.Add("@LeadId", leadId);
        return _exec.QueryMultipleAsync<LeadConversazioneDto?>(
            "sp_LeadConversazione_Get", p,
            async grid =>
            {
                var testata = await grid.ReadFirstOrDefaultAsync<LeadConversazioneDto>();
                if (grid.IsConsumed) return null;
                var messaggi = (await grid.ReadAsync<LeadMessaggioDto>()).ToList();
                await _exec.CheckContractAsync(grid);
                if (testata is not null) testata.Messaggi = messaggi;
                return testata;
            },
            ct: ct);
    }
}
