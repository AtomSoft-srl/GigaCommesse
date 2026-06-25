using GigaCommesse.Domain.Dtos;

namespace GigaCommesse.Data.Repositories;

public interface IPreferenzaRepository
{
    Task<IReadOnlyList<PreferenzaDto>> ListaAsync(int operatoreId);
    Task SetAsync(int operatoreId, string chiave, string valore);
}
