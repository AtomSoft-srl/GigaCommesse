namespace GigaCommesse.Services;

/// <summary>
/// Punto unico di risoluzione del tema: cascata personale → default DB → fallback di emergenza.
/// Tutti i componenti che hanno bisogno di conoscere il tema devono chiamare questo servizio,
/// non duplicare la logica.
/// </summary>
public sealed class TemaService
{
    private readonly PreferenzaService  _prefSvc;
    private readonly ImpostazioneService _impSvc;

    public TemaService(PreferenzaService prefSvc, ImpostazioneService impSvc)
    {
        _prefSvc = prefSvc;
        _impSvc  = impSvc;
    }

    /// <summary>
    /// Risolve il tema da applicare seguendo la cascata:
    /// 1. Preferenza personale dell'operatore (se loggato).
    /// 2. Impostazione globale "tema.default".
    /// 3. "ardesia" come fallback di emergenza (mai deve essere un valore visibile
    ///    in produzione stabile — il default vero è Impostazione.tema.default).
    /// </summary>
    public async Task<string> RisolviAsync(int? operatoreId)
    {
        if (operatoreId is > 0)
        {
            // Operatore loggato: preferenza personale → default con cascata operatore/tenant/radice
            var prefs = await _prefSvc.ListaAsync(operatoreId.Value);
            var personale = prefs.FirstOrDefault(p => p.Chiave == "ui.tema")?.Valore;
            if (!string.IsNullOrWhiteSpace(personale))
                return personale;

            var defaultLoggato = await _impSvc.GetValoreAsync("tema.default");
            if (!string.IsNullOrWhiteSpace(defaultLoggato))
                return defaultLoggato;
        }
        else
        {
            // Pre-login: nessun operatore né tenant — legge solo dalla RADICE/piattaforma
            var defaultPiattaforma = await _impSvc.GetValorePiattaformaAsync("tema.default");
            if (!string.IsNullOrWhiteSpace(defaultPiattaforma))
                return defaultPiattaforma;
        }

        return "ardesia"; // fallback emergenza: il DB non ha risposto o la chiave manca
    }
}
