using System.Security.Claims;
using GigaCommesse.Data.Repositories;
using GigaCommesse.Domain.Dtos;
using GigaCommesse.Services;
using GigaCommesse.Web;
using GigaCommesse.Web.Components;
using GigaCommesse.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var authBase = builder.Configuration["Services:AuthBase"]
    ?? throw new InvalidOperationException("Services:AuthBase mancante in configurazione.");
var returnId = builder.Configuration["Services:ReturnId"]
    ?? throw new InvalidOperationException("Services:ReturnId mancante in configurazione.");

// Unico costruttore dell'URL di login SSO: authBase + return-id, entrambi da config.
// Usato da: OnRedirectToLogin (cookie), /accesso/esci, i fallback di /sso/callback.
string UrlLoginSso() => $"{authBase}/accesso?return={returnId}";

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.Cookie.HttpOnly = true;
        o.Cookie.SameSite = SameSiteMode.Strict;
        o.Events.OnRedirectToLogin = ctx =>
        {
            ctx.Response.Redirect(UrlLoginSso());
            return Task.CompletedTask;
        };
    });

builder.Services.AddAuthorization(o =>
{
    o.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();

    // Policy granulari basate sul claim "perm" scritto al login (es. "impostazioni:R", "impostazioni:W").
    // W implica R: CostruisciPrincipalCookie aggiunge gia' il claim R quando Permesso='W'.
    o.AddPolicy("impostazioni:R", p => p.RequireAuthenticatedUser()
        .RequireAssertion(ctx => ctx.User.Claims
            .Any(c => c.Type == "perm" &&
                      (c.Value == "impostazioni:R" || c.Value == "impostazioni:W"))));

    o.AddPolicy("impostazioni:W", p => p.RequireAuthenticatedUser()
        .RequireAssertion(ctx => ctx.User.Claims
            .Any(c => c.Type == "perm" && c.Value == "impostazioni:W")));
});

builder.Services.AddHttpContextAccessor();

var cs = builder.Configuration.GetConnectionString("GigaCommesse")
    ?? throw new InvalidOperationException("ConnectionString 'GigaCommesse' non configurata.");

// IPrincipalProvider: adattatore tra ICurrentOperatore (Services) e AuthenticationStateProvider (ASP.NET Core).
// Registrato qui perché BlazorServerPrincipalProvider dipende da un tipo del layer Web.
builder.Services.AddScoped<IPrincipalProvider, BlazorServerPrincipalProvider>();
builder.Services.AddGigaCommesse(cs);

var apiBase = builder.Configuration["Services:ApiBase"]
    ?? throw new InvalidOperationException("Services:ApiBase mancante in configurazione.");
builder.Services.AddHttpClient<IExchangeValidateClient, ExchangeValidateClient>(c =>
    c.BaseAddress = new Uri(apiBase));

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();
// Static asset e framework Blazor (_blazor hub incluso) aperti ad anonimi;
// la protezione delle pagine applicative vive in AuthorizeRouteView/[Authorize].
app.MapStaticAssets().AllowAnonymous();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AllowAnonymous();


app.MapGet("/accesso/esci", async (HttpContext ctx, IAuthRepository authRepo) =>
{
    var token = ctx.User.FindFirstValue("giga-token");
    var ip    = ctx.User.FindFirstValue("giga-ip");
    if (token is not null)
        try { await authRepo.LogoutAsync(token, ip); } catch { }
    await ctx.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.Redirect(UrlLoginSso());
}).AllowAnonymous();

// SSO callback — C1/C2: unico percorso d'ingresso (Web.Auth genera code, Web lo consuma server-to-server).
app.MapGet("/sso/callback", async (
    string? code,
    IExchangeValidateClient exchange,
    IAuthRepository authRepo,
    HttpContext http) =>
{
    if (string.IsNullOrWhiteSpace(code)) return Results.Redirect(UrlLoginSso());

    var r = await exchange.ValidateAsync(code, http.RequestAborted);
    if (string.IsNullOrEmpty(r?.Gigatoken)) return Results.Redirect(UrlLoginSso());

    try
    {
        var (sessione, permessi) = await authRepo.GetSessioneAsync(r.Gigatoken);
        var policy    = sessione.IdentitaId.HasValue
            ? await authRepo.GetPolicyAuthAsync(sessione.IdentitaId.Value)
            : null;
        var principal = CostruisciPrincipalCookie(
            sessione, r.Gigatoken, http.Connection.RemoteIpAddress?.ToString(), policy, permessi);
        var props = new AuthenticationProperties
        {
            ExpiresUtc   = new DateTimeOffset(sessione.ScadenzaSessione, TimeSpan.Zero),
            IsPersistent = true
        };
        await http.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, props);
        return Results.Redirect("/");
    }
    catch
    {
        return Results.Redirect(UrlLoginSso());
    }
}).AllowAnonymous();

app.Run();

// Costruisce il ClaimsPrincipal del cookie da sessione + permessi.
// Usato da /sso/callback. Stessa identita', stessi claim, stesso scheme: il consumo
// (BlazorServerPrincipalProvider, CurrentOperatoreFromClaims) e' agnostico al percorso d'ingresso.
static ClaimsPrincipal CostruisciPrincipalCookie(
    SessioneDto sessione, string gigatoken, string? ip,
    PolicyAuthDto? policy, IReadOnlyList<PermessoDto> permessi)
{
    var claims = new List<Claim>
    {
        new(ClaimTypes.NameIdentifier, sessione.OperatoreId.ToString()),
        new(ClaimTypes.Name, sessione.Nome),
        new(ClaimTypes.Email, sessione.Email),
        new("giga-token", gigatoken),
        new("giga-ip", ip ?? ""),
        new("authlevel", policy?.LivelloEffettivo ?? "otp"),
        new("giga-anagrafica-id", sessione.AnagraficaId?.ToString() ?? ""),
        new("giga-tenant-id",     sessione.TenantId.ToString()),
        new("giga-is-master",     sessione.IsMaster ? "1" : "0"),
        new("giga-identita-id",   sessione.IdentitaId?.ToString() ?? ""),
        new("giga-livello",       sessione.Livello.ToString()),
    };

    if (sessione.Ruolo is not null)
        claims.Add(new(ClaimTypes.Role, sessione.Ruolo));

    // Normalizzazione: area lowercase, permesso uppercase.
    // W ⊇ R: chi possiede W ottiene implicitamente anche R.
    foreach (var p in permessi)
    {
        if (string.IsNullOrEmpty(p.Area)) continue;
        var area = p.Area.Trim().ToLowerInvariant();
        var perm = p.Permesso?.Trim().ToUpperInvariant() ?? "";
        claims.Add(new Claim("perm", $"{area}:{perm}"));
        if (perm == "W")
            claims.Add(new Claim("perm", $"{area}:R")); // W implica R
    }

    var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
    return new ClaimsPrincipal(identity);
}
