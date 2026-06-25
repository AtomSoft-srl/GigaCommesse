using GigaCommesse.Data.Repositories;
using GigaCommesse.Domain.Dtos;

namespace GigaCommesse.Services;

public sealed class AnagraficaService
{
    private readonly IAnagraficaRepository _repo;
    private readonly ICurrentOperatore     _op;

    public AnagraficaService(IAnagraficaRepository repo, ICurrentOperatore op)
    {
        _repo = repo;
        _op   = op;
    }

    public Task<IReadOnlyList<AnagraficaRigaDto>> ListaAsync(
        string? search, byte? tipoAnagId, bool soloAttivi, CancellationToken ct = default)
    {
        if (!_op.PuoLeggere("vendita"))
            throw new UnauthorizedAccessException("Accesso negato all'area vendita.");

        return _repo.ListaAsync(search, tipoAnagId, soloAttivi, _op.TenantId, ct);
    }

    public Task<AnagraficaDto?> GetAsync(int id, CancellationToken ct = default)
    {
        if (!_op.PuoLeggere("vendita"))
            throw new UnauthorizedAccessException("Accesso negato all'area vendita.");

        return _repo.GetAsync(id, ct);
    }

    public Task<int> CreaAsync(AnagraficaDto dto, CancellationToken ct = default)
    {
        if (!_op.PuoScrivere("vendita"))
            throw new UnauthorizedAccessException("Accesso negato all'area vendita.");

        return _repo.CreaAsync(dto, _op.OperatoreId, _op.TenantId, _op.Ip, ct);
    }

    public Task AggiornaAsync(AnagraficaDto dto, CancellationToken ct = default)
    {
        if (!_op.PuoScrivere("vendita"))
            throw new UnauthorizedAccessException("Accesso negato all'area vendita.");

        return _repo.AggiornaAsync(dto, _op.OperatoreId, _op.TenantId, _op.Ip, ct);
    }

    public Task SetAttivoAsync(int id, bool attivo, CancellationToken ct = default)
    {
        if (!_op.PuoScrivere("vendita"))
            throw new UnauthorizedAccessException("Accesso negato all'area vendita.");

        return _repo.SetAttivoAsync(id, attivo, _op.OperatoreId, _op.Ip, ct);
    }

    public Task<IReadOnlyList<TipoAnagraficaDto>> ListaTipiAsync(CancellationToken ct = default)
        => _repo.ListaTipiAsync(ct);

    public Task<AnagraficaFiliDto?> FiliAsync(int id, CancellationToken ct = default)
    {
        if (!_op.PuoLeggere("vendita"))
            throw new UnauthorizedAccessException("Accesso negato all'area vendita.");

        return _repo.FiliAsync(id, ct);
    }

    public Task<IReadOnlyList<IndirizzoDto>> IndirizziAsync(int id, CancellationToken ct = default)
    {
        if (!_op.PuoLeggere("vendita"))
            throw new UnauthorizedAccessException("Accesso negato all'area vendita.");

        return _repo.IndirizziAsync(id, ct);
    }

    public Task<IReadOnlyList<AnagraficaAccountDto>> AccountAsync(int id, CancellationToken ct = default)
    {
        if (!_op.PuoLeggere("operatori"))
            throw new UnauthorizedAccessException("Accesso negato all'area operatori.");

        return _repo.AccountAsync(id, ct);
    }
}
