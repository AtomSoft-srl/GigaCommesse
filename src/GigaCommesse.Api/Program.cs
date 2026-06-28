using GigaCommesse.Api.Auth;
using GigaCommesse.Api.Services;
using GigaCommesse.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// Connection string — stessa sorgente del Web (ENV ConnectionStrings__GigaCommesse o appsettings).
var cs = builder.Configuration.GetConnectionString("GigaCommesse")
    ?? throw new InvalidOperationException("ConnectionString 'GigaCommesse' non configurata.");

builder.Services.AddControllers();
builder.Services.AddOpenApi();

// Servizi di dominio GigaCommesse (repo, DbExecutor, service layer, mail, vault…).
builder.Services.AddGigaCommesse(cs);

builder.Services.AddHttpContextAccessor();

// IPrincipalProvider lato-token: l'Api NON ha il provider Blazor. Arricchisce coi perm freschi.
builder.Services.AddScoped<IPrincipalProvider, TokenPrincipalProvider>();

builder.Services.AddScoped<IJwtService, JwtService>();
builder.Services.AddScoped<IAuthService, AuthService>();   // Api-only: produce auth (OTP/password); usa IPasswordHasher

// Pepper bcrypt: letto da ENV di processo GIGA_BCRYPT_PEPPER (iniettata da Enter-GigaPepper / 1448).
// Fail-fast: se assente l'app non parte (stesso stile della chiave JWT qui sopra).
var pepper = builder.Configuration["GIGA_BCRYPT_PEPPER"]
    ?? throw new InvalidOperationException("GIGA_BCRYPT_PEPPER assente: esegui Enter-GigaPepper prima di `dotnet run`.");
builder.Services.AddSingleton<IPasswordHasher>(new BcryptPasswordHasher(pepper));

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer           = true,
            ValidIssuer              = JwtService.Issuer,
            ValidateAudience         = true,
            ValidAudience            = JwtService.Audience,
            ValidateLifetime         = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey         = JwtService.CostruisciChiave(builder.Configuration),
            ClockSkew                = TimeSpan.FromSeconds(30),
        };
    });

var app = builder.Build();

if (app.Environment.IsDevelopment())
    app.MapOpenApi();

app.UseHttpsRedirection();

app.UseAuthentication();   // PRIMA di UseAuthorization
app.UseAuthorization();

app.MapControllers();

app.Run();
