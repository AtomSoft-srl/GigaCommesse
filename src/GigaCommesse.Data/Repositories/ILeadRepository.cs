using GigaCommesse.Domain.Dtos;

namespace GigaCommesse.Data.Repositories;

public interface ILeadRepository
{
    Task<IReadOnlyList<LeadRigaDto>> ListaAsync(
        string? search, string? stato, string? temperatura,
        bool soloMiei, int operatoreId,
        CancellationToken ct = default);

    Task<LeadRigaDto?> GetAsync(int id, CancellationToken ct = default);

    Task<LeadHomeDto> HomeRiepilogoAsync(int operatoreId, CancellationToken ct = default);

    Task<IReadOnlyList<LeadAttivitaDto>> AttivitaAsync(int leadId, CancellationToken ct = default);

    Task<int> AggiungiAttivitaAsync(
        int leadId, string tipo, string? direzione, string? canale,
        string? titolo, string? nota, int operatoreId,
        int? documentoId, DateTime? dataEvento,
        CancellationToken ct = default);

    Task SetStatoAsync(int id, string stato, int operatoreId, CancellationToken ct = default);

    Task<LeadConversazioneDto?> ConversazioneAsync(int leadId, CancellationToken ct = default);
}
