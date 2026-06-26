using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace GigaCommesse.Web.Auth.Services;

public interface IExchangeApiClient
{
    Task<string?> GeneraCodeAsync(string jwt, string targetApp, CancellationToken ct = default);
}

public sealed class ExchangeApiClient : IExchangeApiClient
{
    private readonly HttpClient _http;
    public ExchangeApiClient(HttpClient http) => _http = http;

    public async Task<string?> GeneraCodeAsync(string jwt, string targetApp, CancellationToken ct = default)
    {
        using var req = new HttpRequestMessage(HttpMethod.Post, "api/exchange/generate")
        {
            Content = JsonContent.Create(new { targetApp })
        };
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jwt);

        using var resp = await _http.SendAsync(req, ct);
        if (!resp.IsSuccessStatusCode) return null;

        var esito = await resp.Content.ReadFromJsonAsync<ExchangeGeneraEsito>(ct);
        return esito?.Code;
    }
}
