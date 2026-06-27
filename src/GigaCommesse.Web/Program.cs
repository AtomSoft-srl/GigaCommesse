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

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/accesso";
        o.Cookie.HttpOnly = true;
        o.Cookie.SameSite = SameSiteMode.Strict;
    });

builder.Services.AddAuthorization(o =>
{
    o.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();

    // Policy granulari basate sul claim "perm" scritto al login (es. "impostazioni:R", "impostazioni:W").
    // W implica R: la normalizzazione in /accesso/conferma aggiunge già entrambi i claim quando Permesso='W'.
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

// Cookie creation: Blazor Server non può chiamare SignInAsync dal circuito SignalR
app.MapPost("/accesso/conferma", async (
    HttpContext ctx,
    IAuthRepository authRepo,
    ILoggerFactory logFac) =>
{
    var log   = logFac.CreateLogger("Accesso.Conferma");
    var token = ctx.Request.Form["token"].FirstOrDefault()?.Trim();
    if (string.IsNullOrEmpty(token))
        return Results.Redirect("/accesso?err=Token+mancante");

    try
    {
        var (sessione, permessi) = await authRepo.GetSessioneAsync(token);
        var policy = await authRepo.GetPolicyAuthAsync(sessione.OperatoreId);

        // Log per diagnostica: mostra esattamente cosa torna dal DB
        log.LogInformation(
            "Login OperatoreId={Id} Ruolo={Ruolo} PermessiCount={N} Permessi=[{P}]",
            sessione.OperatoreId,
            sessione.Ruolo,
            permessi.Count,
            string.Join(", ", permessi.Select(p => $"'{p.Area}':{p.Permesso}")));

        var principal = CostruisciPrincipalCookie(sessione, token, ctx.Connection.RemoteIpAddress?.ToString(), policy, permessi);
        var props     = new AuthenticationProperties
        {
            ExpiresUtc   = new DateTimeOffset(sessione.ScadenzaSessione, TimeSpan.Zero),
            IsPersistent = true
        };

        await ctx.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, props);
        return Results.Redirect("/");
    }
    catch (Exception ex)
    {
        log.LogError(ex, "Errore in /accesso/conferma: {Msg}", ex.Message);
        return Results.Redirect("/accesso?err=Sessione+non+valida");
    }
}).AllowAnonymous().DisableAntiforgery();

app.MapGet("/accesso/esci", async (HttpContext ctx, IAuthRepository authRepo) =>
{
    var token = ctx.User.FindFirstValue("giga-token");
    var ip    = ctx.User.FindFirstValue("giga-ip");
    if (token is not null)
        try { await authRepo.LogoutAsync(token, ip); } catch { }
    await ctx.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.Redirect("/accesso");
}).AllowAnonymous();

// SSO callback — C1: secondo percorso d'ingresso (Web.Auth genera code, Web lo consuma server-to-server).
// /accesso/conferma resta vivo (C2 lo spegnera'). Il JWT non compare mai nel Web ne' nel browser.
app.MapGet("/sso/callback", async (
    string? code,
    IExchangeValidateClient exchange,
    IAuthRepository authRepo,
    HttpContext http) =>
{
    if (string.IsNullOrWhiteSpace(code)) return Results.Redirect("/accesso");

    var r = await exchange.ValidateAsync(code, http.RequestAborted);
    if (string.IsNullOrEmpty(r?.Gigatoken)) return Results.Redirect("/accesso");

    try
    {
        var (sessione, permessi) = await authRepo.GetSessioneAsync(r.Gigatoken);
        var policy    = await authRepo.GetPolicyAuthAsync(sessione.OperatoreId);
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
        return Results.Redirect("/accesso");
    }
}).AllowAnonymous();

app.Run();

// Costruisce il ClaimsPrincipal del cookie da sessione + permessi.
// Usato da /accesso/conferma (percorso classico) e da /sso/callback (percorso SSO).
// Stessa identita', stessi claim, stesso scheme: il consumo (BlazorServerPrincipalProvider,
// CurrentOperatoreFromClaims) e' identico indipendentemente dal percorso d'ingresso.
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
