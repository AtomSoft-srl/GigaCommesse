using System.Security.Cryptography;
using System.Text;

namespace GigaCommesse.Services;

public sealed class BcryptPasswordHasher : IPasswordHasher
{
    private const int WorkFactor = 12;
    private readonly byte[] _pepper;

    /// <param name="pepperBase64">Pepper (Base64, ≥32 byte) iniettato in GIGA_BCRYPT_PEPPER da Enter-GigaPepper.</param>
    public BcryptPasswordHasher(string pepperBase64)
    {
        if (string.IsNullOrWhiteSpace(pepperBase64))
            throw new InvalidOperationException("Pepper mancante (GIGA_BCRYPT_PEPPER).");
        _pepper = Convert.FromBase64String(pepperBase64);
        if (_pepper.Length < 32)
            throw new InvalidOperationException("Pepper troppo corto: servono ≥32 byte.");
    }

    public string Hash(string password)
        => BCrypt.Net.BCrypt.HashPassword(PreHash(password), WorkFactor);

    public bool Verify(string password, string hash)
    {
        if (string.IsNullOrEmpty(hash)) return false;
        try { return BCrypt.Net.BCrypt.Verify(PreHash(password), hash); }
        catch { return false; }  // hash malformato → non valido, mai eccezione al chiamante
    }

    // HMAC-SHA256(pepper, password) → Base64 (44 char, < 72 byte: niente troncamento bcrypt)
    private string PreHash(string password)
    {
        using var hmac = new HMACSHA256(_pepper);
        return Convert.ToBase64String(hmac.ComputeHash(Encoding.UTF8.GetBytes(password)));
    }
}
