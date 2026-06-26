using GigaCommesse.Data.Repositories;
using GigaCommesse.Domain.Dtos;

namespace GigaCommesse.Services;

public sealed class ImpostazioneService
{
    private readonly IImpostazioneRepository _repo;
    private readonly ICurrentOperatore       _op;

    public ImpostazioneService(IImpostazioneRepository repo, ICurrentOperatore op)
    {
        _repo = repo;
        _op   = op;
    }

    // lettura sul contesto dell'operatore loggato (degrada a tenant se non loggato)
    public async Task<string?> GetValoreAsync(string chiave, CancellationToken ct = default)
    {
        var dto = await _repo.GetAsync(chiave, _op.OperatoreId, _op.TenantId, ct);
        return dto?.Valore;
    }

    // lettura PRE-LOGIN (o comunque "di piattaforma"): risolve sulla RADICE, senza operatore né tenant
    public async Task<string?> GetValorePiattaformaAsync(string chiave, CancellationToken ct = default)
    {
        var dto = await _repo.GetPiattaformaAsync(chiave, ct);
        return dto?.Valore;
    }

    // lista risolta per il contesto dell'operatore, filtrabile per prefisso e/o area
    public Task<IReadOnlyList<ImpostazioneDto>> ListaAsync(string? prefisso = null, int? areaImpostazioneId = null, CancellationToken ct = default)
        => _repo.ListaAsync(prefisso, _op.OperatoreId, _op.TenantId, areaImpostazioneId, ct);

    // le macro-aree dell'hub Impostazioni (registro, ordinate)
    public Task<IReadOnlyList<AreaImpostazioneDto>> AreeAsync(CancellationToken ct = default)
        => _repo.AreeAsync(ct);

    // scrittura sul contesto dell'operatore
    public Task SetValoreAsync(string chiave, string valore, int operatoreId, string? forzatura = null, CancellationToken ct = default)
        => _repo.SetAsync(chiave, valore, forzatura, operatoreId, _op.TenantId, _op.Ip, null, ct);

    // chiavi whitelist pre-login dalla radice (per PiattaformaController)
    public Task<IReadOnlyList<BrandingVoceDto>> GetBrandingPubblicoAsync(CancellationToken ct = default)
        => _repo.GetBrandingPubblicoAsync(ct);
}
