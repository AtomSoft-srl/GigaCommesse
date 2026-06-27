using System.Net;
using System.Net.Http.Json;

namespace GigaCommesse.Web.Auth.Services;

public interface ISsoReturnApiClient
{
    // 200 → destinazione ammessa; null → non ammessa (404) o errore (fail-closed).
    Task<SsoReturnDto?> ResolveAsync(string returnId, CancellationToken ct = default);
}

public sealed class SsoReturnApiClient : ISsoReturnApiClient
{
    private readonly HttpClient _http;
    public SsoReturnApiClient(HttpClient http) => _http = http;

    public async Task<SsoReturnDto?> ResolveAsync(string returnId, CancellationToken ct = default)
    {
        try
        {
            var resp = await _http.GetAsync(
                $"api/piattaforma/sso-return?returnId={Uri.EscapeDataString(returnId)}", ct);

            if (resp.StatusCode == HttpStatusCode.NotFound) return null;  // non ammesso: caso noto
            if (!resp.IsSuccessStatusCode) return null;                   // fail-closed su qualunque altro
            return await resp.Content.ReadFromJsonAsync<SsoReturnDto>(cancellationToken: ct);
        }
        catch
        {
            return null;  // fail-closed: in dubbio, NON si rimbalza (sicurezza)
        }
    }
}
