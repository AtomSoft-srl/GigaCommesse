using Dapper;
using GigaCommesse.Domain.Dtos;

namespace GigaCommesse.Data.Repositories;

public sealed class ImpostazioneRepository : IImpostazioneRepository
{
    private readonly DbExecutor _exec;

    public ImpostazioneRepository(DbExecutor exec) => _exec = exec;

    // --- risoluzione del ContestoId (privato, riusato dai metodi pubblici) ---

    // contesto dell'operatore: se op>0 usa sp_Contesto_PerOperatore;
    // se op<=0 (pre-auth) degrada al contesto del tenant.
    private async Task<int> ContestoOperatoreAsync(int operatoreId, int tenantId, CancellationToken ct)
    {
        if (operatoreId <= 0)
            return await ContestoTenantAsync(tenantId, ct);

        var p = new DynamicParameters();
        p.Add("@OperatoreId", operatoreId);
        var rows = await _exec.SpListaAsync<ContestoDto>("sp_Contesto_PerOperatore", p, silent: true, ct: ct);
        var dto = rows.FirstOrDefault();
        // fallback difensivo: se per qualche motivo non torna nulla, prova il tenant
        return dto?.ContestoId ?? await ContestoTenantAsync(tenantId, ct);
    }

    private async Task<int> ContestoTenantAsync(int tenantId, CancellationToken ct)
    {
        var p = new DynamicParameters();
        p.Add("@TenantId", tenantId);
        var rows = await _exec.SpListaAsync<ContestoDto>("sp_Contesto_PerTenant", p, silent: true, ct: ct);
        return rows.First().ContestoId;
    }

    private async Task<int> ContestoRadiceAsync(CancellationToken ct)
    {
        var rows = await _exec.SpListaAsync<ContestoDto>("sp_Contesto_Radice", null, silent: true, ct: ct);
        return rows.First().ContestoId;
    }

    // --- metodi pubblici ---

    public async Task<ImpostazioneDto?> GetAsync(string chiave, int operatoreId, int tenantId, CancellationToken ct = default)
    {
        var contestoId = await ContestoOperatoreAsync(operatoreId, tenantId, ct);
        return await RisolviAsync(contestoId, chiave, ct);
    }

    public async Task<ImpostazioneDto?> GetPiattaformaAsync(string chiave, CancellationToken ct = default)
    {
        var contestoId = await ContestoRadiceAsync(ct);
        return await RisolviAsync(contestoId, chiave, ct);
    }

    private async Task<ImpostazioneDto?> RisolviAsync(int contestoId, string chiave, CancellationToken ct)
    {
        var p = new DynamicParameters();
        p.Add("@ContestoId", contestoId);
        p.Add("@Chiave",     chiave);
        var rows = await _exec.SpListaAsync<ImpostazioneDto>("sp_Impostazione_Risolvi", p, silent: true, ct: ct);
        return rows.FirstOrDefault();
    }

    public async Task<IReadOnlyList<ImpostazioneDto>> ListaAsync(string? prefisso, int operatoreId, int tenantId, int? areaImpostazioneId = null, CancellationToken ct = default)
    {
        var contestoId = await ContestoOperatoreAsync(operatoreId, tenantId, ct);
        var p = new DynamicParameters();
        p.Add("@ContestoId",         contestoId);
        p.Add("@Prefisso",           prefisso);
        p.Add("@AreaImpostazioneId", areaImpostazioneId);
        return await _exec.SpListaAsync<ImpostazioneDto>("sp_Impostazione_Lista", p, ct: ct);
    }

    public Task<IReadOnlyList<AreaImpostazioneDto>> AreeAsync(CancellationToken ct = default)
        => _exec.SpListaAsync<AreaImpostazioneDto>("sp_AreaImpostazione_Lista", null, ct: ct);

    public Task<IReadOnlyList<BrandingVoceDto>> GetBrandingPubblicoAsync(CancellationToken ct = default)
        => _exec.QueryMultipleAsync<IReadOnlyList<BrandingVoceDto>>(
            "dbo.sp_Impostazione_BrandingPubblico", null,
            async grid =>
            {
                var righe = (await grid.ReadAsync<BrandingVoceDto>()).AsList();
                await _exec.CheckContractAsync(grid);   // RS finale = contract (Status/Messaggio)
                return righe;
            },
            silent: true, ct: ct);

    public async Task SetAsync(string chiave, string valore, string? forzatura, int operatoreId, int tenantId, string? ip, string? userAgent, CancellationToken ct = default)
    {
        var contestoId = await ContestoOperatoreAsync(operatoreId, tenantId, ct);
        var p = new DynamicParameters();
        p.Add("@ContestoId",  contestoId);
        p.Add("@Chiave",      chiave);
        p.Add("@Valore",      valore);
        p.Add("@Forzatura",   forzatura);
        p.Add("@OperatoreId", operatoreId);
        p.Add("@Ip",          ip);
        p.Add("@UserAgent",   userAgent);
        await _exec.SpContractAsync("sp_Impostazione_Set", p, ct: ct);
    }
}
