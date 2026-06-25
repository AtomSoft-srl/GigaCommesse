namespace GigaCommesse.Domain;

public enum AppStatoTipo { Idle, Loading, Ok, Error }

public interface IAppStatus
{
    AppStatoTipo Stato     { get; }
    string?      Messaggio { get; }
    int?         Conteggio { get; }

    /// <summary>Fired on any state change. Handlers devono chiamare InvokeAsync(StateHasChanged).</summary>
    event Action? OnChange;

    /// <summary>Avvia un'operazione: lo spinner appare dopo 300 ms se non arriva Success/Error prima.</summary>
    void Begin();

    /// <summary>Operazione completata con successo. Stato Ok si auto-pulisce dopo 2 s.</summary>
    void Success(string? messaggio = null, int? conteggio = null);

    /// <summary>
    /// Errore: rimane visibile finché l'utente non chiude (Clear).
    /// Se link è valorizzato, il messaggio è cliccabile (es. /aiuto/errori/{codice}).
    /// </summary>
    void Error(string messaggio, string? link = null);

    /// <summary>URL della KB page se l'errore è cliccabile, null altrimenti.</summary>
    string? ErrorLink { get; }

    void Clear();

    /// <summary>Titolo del record corrente per il breadcrumb (es. "Mario Rossi" in /lead/1).</summary>
    string? TitoloPagina { get; }

    /// <summary>Hub page chiama questo dopo aver caricato il record. null = cancella.</summary>
    void SetTitolo(string? titolo);
}
