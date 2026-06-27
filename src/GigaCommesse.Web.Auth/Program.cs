using GigaCommesse.Web.Auth.Components;
using GigaCommesse.Web.Auth.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddHttpContextAccessor();

var apiBase = builder.Configuration["Services:ApiBase"]
    ?? throw new InvalidOperationException("Config 'Services:ApiBase' mancante.");
builder.Services.AddHttpClient<IAuthApiClient, AuthApiClient>(c => c.BaseAddress = new Uri(apiBase));
builder.Services.AddHttpClient<IBrandingApiClient, BrandingApiClient>(c => c.BaseAddress = new Uri(apiBase));
builder.Services.AddHttpClient<IExchangeApiClient, ExchangeApiClient>(c => c.BaseAddress = new Uri(apiBase));
builder.Services.AddHttpClient<ISsoReturnApiClient, SsoReturnApiClient>(c => c.BaseAddress = new Uri(apiBase));

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseAntiforgery();

app.MapStaticAssets().AllowAnonymous();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AllowAnonymous();

app.Run();
