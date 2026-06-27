using System.Net.Http.Json;

namespace GigaCommesse.Web.Services;

public interface IExchangeValidateClient
{
    // 200 { token, gigatoken } → ValidateResult; 401 code invalido/scaduto/gia' usato → null.
    Task<ValidateResult?> ValidateAsync(string code, CancellationToken ct = default);
}

public sealed class ValidateResult
{
    public string? Token { get; set; }      // JWT firmato — il Web lo IGNORA (affare dell'Api)
    public string? Gigatoken { get; set; }  // session token grezzo — quello che il Web usa in-process
}

public sealed class ExchangeValidateClient : IExchangeValidateClient
{
    private readonly HttpClient _http;
    public ExchangeValidateClient(HttpClient http) => _http = http;

    public async Task<ValidateResult?> ValidateAsync(string code, CancellationToken ct = default)
    {
        var resp = await _http.PostAsJsonAsync("api/exchange/validate", new { code }, ct);
        if (!resp.IsSuccessStatusCode) return null;  // 401 code KO → null → callback redirige ad /accesso
        return await resp.Content.ReadFromJsonAsync<ValidateResult>(cancellationToken: ct);
    }
}
