using GigaCommesse.Data.Repositories;
using GigaCommesse.Domain.Dtos;

namespace GigaCommesse.Services;

public sealed class LeadService
{
    private readonly ILeadRepository _repo;
    private readonly ICurrentOperatore _op;

    public LeadService(ILeadRepository repo, ICurrentOperatore op)
    {
        _repo = repo;
        _op   = op;
    }

    public Task<IReadOnlyList<LeadRigaDto>> ListaAsync(
        string? search, string? stato, string? temperatura,
        bool soloMiei, CancellationToken ct = default)
    {
        if (!_op.PuoLeggere("vendita"))
            throw new UnauthorizedAccessException("Accesso negato all'area vendita.");

        return _repo.ListaAsync(search, stato, temperatura, soloMiei, _op.OperatoreId, ct);
    }

    public Task<LeadRigaDto?> GetAsync(int id, CancellationToken ct = default)
    {
        if (!_op.PuoLeggere("vendita"))
            throw new UnauthorizedAccessException("Accesso negato all'area vendita.");

        return _repo.GetAsync(id, ct);
    }

    public Task<LeadHomeDto> HomeRiepilogoAsync(CancellationToken ct = default)
    {
        if (!_op.PuoLeggere("vendita"))
            throw new UnauthorizedAccessException("Accesso negato all'area vendita.");

        return _repo.HomeRiepilogoAsync(_op.OperatoreId, ct);
    }

    public Task<IReadOnlyList<LeadAttivitaDto>> AttivitaAsync(int leadId, CancellationToken ct = default)
    {
        if (!_op.PuoLeggere("vendita"))
            throw new UnauthorizedAccessException("Accesso negato all'area vendita.");

        return _repo.AttivitaAsync(leadId, ct);
    }

    public Task<int> AggiungiAttivitaAsync(
        int leadId, string tipo, string? direzione, string? canale,
        string? titolo, string? nota, int? documentoId, DateTime? dataEvento,
        CancellationToken ct = default)
    {
        if (!_op.PuoScrivere("vendita"))
            throw new UnauthorizedAccessException("Accesso negato all'area vendita.");

        return _repo.AggiungiAttivitaAsync(
            leadId, tipo, direzione, canale, titolo, nota,
            _op.OperatoreId, documentoId, dataEvento, ct);
    }

    public Task SetStatoAsync(int id, string stato, CancellationToken ct = default)
    {
        if (!_op.PuoScrivere("vendita"))
            throw new UnauthorizedAccessException("Accesso negato all'area vendita.");

        return _repo.SetStatoAsync(id, stato, _op.OperatoreId, ct);
    }

    public Task<LeadConversazioneDto?> ConversazioneAsync(int leadId, CancellationToken ct = default)
    {
        if (!_op.PuoLeggere("vendita"))
            throw new UnauthorizedAccessException("Accesso negato all'area vendita.");

        return _repo.ConversazioneAsync(leadId, ct);
    }
}
