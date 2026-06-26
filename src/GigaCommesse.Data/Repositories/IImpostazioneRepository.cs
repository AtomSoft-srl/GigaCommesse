using GigaCommesse.Domain.Dtos;

namespace GigaCommesse.Data.Repositories;

public interface IImpostazioneRepository
{
    // risolve una chiave sul contesto dell'operatore (se op>0) o del tenant corrente
    Task<ImpostazioneDto?> GetAsync(string chiave, int operatoreId, int tenantId, CancellationToken ct = default);

    // risolve una chiave dalla RADICE/piattaforma (pre-login e parametri di sistema)
    Task<ImpostazioneDto?> GetPiattaformaAsync(string chiave, CancellationToken ct = default);

    // lista risolta per il contesto dell'operatore (o tenant se op=0), filtrabile per prefisso e/o area
    Task<IReadOnlyList<ImpostazioneDto>> ListaAsync(string? prefisso, int operatoreId, int tenantId, int? areaImpostazioneId = null, CancellationToken ct = default);

    // registro delle macro-aree dell'hub Impostazioni (ordinate, attive)
    Task<IReadOnlyList<AreaImpostazioneDto>> AreeAsync(CancellationToken ct = default);

    // scrive un valore sul contesto dell'operatore
    Task SetAsync(string chiave, string valore, string? forzatura, int operatoreId, int tenantId, string? ip, string? userAgent, CancellationToken ct = default);

    // lista chiavi whitelist pre-login dalla radice (sp_Impostazione_BrandingPubblico)
    Task<IReadOnlyList<BrandingVoceDto>> GetBrandingPubblicoAsync(CancellationToken ct = default);
}
