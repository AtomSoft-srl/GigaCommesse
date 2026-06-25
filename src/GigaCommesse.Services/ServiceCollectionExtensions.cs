using GigaCommesse.Data;
using GigaCommesse.Data.Repositories;
using GigaCommesse.Domain;
using Microsoft.Extensions.DependencyInjection;

namespace GigaCommesse.Services;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddGigaCommesse(
        this IServiceCollection services, string connectionString)
    {
        services.AddSingleton<ISqlConnectionFactory>(
            _ => new SqlConnectionFactory(connectionString));

        services.AddScoped<IAnagraficaRepository, AnagraficaRepository>();
        services.AddScoped<ILeadRepository, LeadRepository>();
        services.AddScoped<IMenuRepository, MenuRepository>();
        services.AddScoped<IAuthRepository, AuthRepository>();
        services.AddScoped<IVaultRepository, VaultRepository>();
        services.AddScoped<IPreferenzaRepository, PreferenzaRepository>();
        services.AddScoped<IImpostazioneRepository, ImpostazioneRepository>();
        services.AddScoped<IDocumentoRepository, DocumentoRepository>();
        services.AddScoped<ICatalogoErroreRepository, CatalogoErroreRepository>();
        services.AddScoped<IVersioneRepository, VersioneRepository>();
        services.AddScoped<IGeoRepository, GeoRepository>();

        // DbExecutor: punto unico DB+notifica. Scoped = stessa istanza di IAppStatus nel circuito.
        services.AddScoped<DbExecutor>();

        // ICurrentOperatore legge da IPrincipalProvider (registrato dal layer Web).
        services.AddScoped<ICurrentOperatore, CurrentOperatoreFromClaims>();

        // IAppStatus: stato di sistema per StatusBar. Scoped = condiviso tra DbExecutor e StatusBar.
        services.AddScoped<IAppStatus, AppStatus>();

        services.AddScoped<AnagraficaService>();
        services.AddScoped<LeadService>();
        services.AddScoped<MenuService>();
        services.AddScoped<CatalogoErroreService>();
        services.AddScoped<VersioneService>();
        services.AddScoped<GeoService>();
        services.AddScoped<IMailService, MailKitMailService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<PreferenzaService>();
        services.AddScoped<ImpostazioneService>();
        services.AddScoped<DocumentoService>();
        services.AddScoped<DocumentoStorageService>();
        services.AddScoped<TemaService>();

        return services;
    }
}
