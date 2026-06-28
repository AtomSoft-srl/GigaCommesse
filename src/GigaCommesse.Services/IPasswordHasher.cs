namespace GigaCommesse.Services;

public interface IPasswordHasher
{
    /// <summary>Produce l'hash da salvare (bcrypt sul pre-hash HMAC-pepper).</summary>
    string Hash(string password);

    /// <summary>Verifica la password contro un hash salvato.</summary>
    bool Verify(string password, string hash);
}
