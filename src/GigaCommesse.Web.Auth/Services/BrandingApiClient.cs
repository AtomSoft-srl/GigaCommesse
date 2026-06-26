using System.Net.Http.Json;

namespace GigaCommesse.Web.Auth.Services;

public interface IBrandingApiClient
{
    Task<BrandingDto?> GetBrandingAsync(CancellationToken ct = default);
}

public sealed class BrandingApiClient : IBrandingApiClient
{
    private readonly HttpClient _http;
    public BrandingApiClient(HttpClient http) => _http = http;

    public async Task<BrandingDto?> GetBrandingAsync(CancellationToken ct = default)
    {
        try
        {
            using var resp = await _http.GetAsync("api/piattaforma/branding", ct);
            if (!resp.IsSuccessStatusCode) return null;
            return await resp.Content.ReadFromJsonAsync<BrandingDto>(ct);
        }
        catch
        {
            return null; // pre-login resiliente: branding assente -> la pagina usa i fallback
        }
    }
}
