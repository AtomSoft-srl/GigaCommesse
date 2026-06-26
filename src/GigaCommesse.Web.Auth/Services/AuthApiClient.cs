using System.Net.Http.Json;

namespace GigaCommesse.Web.Auth.Services;

public interface IAuthApiClient
{
    Task<RichiediOtpEsito> RichiediOtpAsync(string email, string? clientIp = null, CancellationToken ct = default);
    Task<VerificaOtpEsito> VerificaOtpAsync(string email, string codice, string? clientIp = null, CancellationToken ct = default);
}

public sealed class AuthApiClient : IAuthApiClient
{
    private readonly HttpClient _http;
    public AuthApiClient(HttpClient http) => _http = http;

    public async Task<RichiediOtpEsito> RichiediOtpAsync(string email, string? clientIp = null, CancellationToken ct = default)
    {
        using var req = new HttpRequestMessage(HttpMethod.Post, "api/auth/richiedi-otp")
        {
            Content = JsonContent.Create(new { email })
        };
        AddForwardedFor(req, clientIp);

        using var resp = await _http.SendAsync(req, ct);
        if (resp.IsSuccessStatusCode)
            return new RichiediOtpEsito { Ok = true };

        var ko = await TryReadAsync<RichiediOtpEsito>(resp, ct);
        return new RichiediOtpEsito { Ok = false, Errore = ko?.Errore, Cooldown = ko?.Cooldown ?? false };
    }

    public async Task<VerificaOtpEsito> VerificaOtpAsync(string email, string codice, string? clientIp = null, CancellationToken ct = default)
    {
        using var req = new HttpRequestMessage(HttpMethod.Post, "api/auth/verifica-otp")
        {
            Content = JsonContent.Create(new { email, codice })
        };
        AddForwardedFor(req, clientIp);

        using var resp = await _http.SendAsync(req, ct);
        if (resp.IsSuccessStatusCode)
        {
            var ok = await TryReadAsync<VerificaOtpEsito>(resp, ct);
            return new VerificaOtpEsito { Ok = true, Token = ok?.Token };
        }

        var koe = await TryReadAsync<VerificaOtpEsito>(resp, ct);
        return new VerificaOtpEsito { Ok = false, Errore = koe?.Errore };
    }

    // X-Forwarded-For esplicito: l'IP lo cattura la pagina al primo render (HttpContext disponibile) e lo
    // passa qui. In Blazor Server, durante gli eventi del circuito HttpContext e' null: un handler automatico
    // su IHttpContextAccessor leggerebbe null proprio al momento del click. (IP corretto = debito A2, non bloccante.)
    private static void AddForwardedFor(HttpRequestMessage req, string? clientIp)
    {
        if (!string.IsNullOrWhiteSpace(clientIp))
            req.Headers.TryAddWithoutValidation("X-Forwarded-For", clientIp);
    }

    private static async Task<T?> TryReadAsync<T>(HttpResponseMessage resp, CancellationToken ct)
    {
        try { return await resp.Content.ReadFromJsonAsync<T>(ct); }
        catch { return default; }
    }
}
