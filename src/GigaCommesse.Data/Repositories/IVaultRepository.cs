namespace GigaCommesse.Data.Repositories;

public interface IVaultRepository
{
    Task<string?> GetAsync(string categoria, string chiave);
}
