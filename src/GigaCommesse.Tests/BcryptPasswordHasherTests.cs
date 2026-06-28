using System.Linq;
using GigaCommesse.Services;

public class BcryptPasswordHasherTests
{
    // pepper di test NON-zero (byte 1..32), solo per il test
    private static readonly string TestPepper =
        Convert.ToBase64String(Enumerable.Range(1, 32).Select(i => (byte)i).ToArray());

    [Fact]
    public void Hash_e_Verify_roundtrip()
    {
        var h = new BcryptPasswordHasher(TestPepper);
        var hash = h.Hash("Test1234!");

        Assert.False(string.IsNullOrWhiteSpace(hash));
        Assert.StartsWith("$2", hash);             // formato bcrypt
        Assert.True(h.Verify("Test1234!", hash));  // password giusta
        Assert.False(h.Verify("sbagliata", hash)); // password sbagliata
    }

    [Fact]
    public void Pepper_diverso_non_verifica()
    {
        var h1 = new BcryptPasswordHasher(TestPepper);
        var hash = h1.Hash("Test1234!");
        var h2 = new BcryptPasswordHasher(
            Convert.ToBase64String(Enumerable.Repeat((byte)99, 32).ToArray()));
        Assert.False(h2.Verify("Test1234!", hash)); // pepper diverso → non valida
    }

    [Fact]
    public void Pepper_mancante_lancia()
        => Assert.Throws<InvalidOperationException>(() => new BcryptPasswordHasher(""));
}
