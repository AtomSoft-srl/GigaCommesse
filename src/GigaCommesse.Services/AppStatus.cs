using GigaCommesse.Domain;

namespace GigaCommesse.Services;

/// <summary>
/// Servizio Scoped: condiviso tra DbExecutor (scrive) e StatusBar (legge).
/// Entrambi devono essere nella stessa scope DI — circuito interattivo Blazor Server.
/// </summary>
public sealed class AppStatus : IAppStatus, IDisposable
{
    private AppStatoTipo _stato       = AppStatoTipo.Idle;
    private string?      _messaggio;
    private string?      _errorLink;
    private int?         _conteggio;
    private string?      _titoloPagina;

    private CancellationTokenSource? _loadCts;
    private CancellationTokenSource? _okCts;

    public AppStatoTipo Stato        => _stato;
    public string?      Messaggio    => _messaggio;
    public string?      ErrorLink    => _errorLink;
    public int?         Conteggio    => _conteggio;
    public string?      TitoloPagina => _titoloPagina;

    public event Action? OnChange;

    public void Begin()
    {
        _okCts?.Cancel();
        _loadCts?.Cancel();
        _loadCts = new CancellationTokenSource();
        var ct = _loadCts.Token;

        // Spinner visibile solo se l'operazione dura > 300 ms
        _ = Task.Delay(300, ct).ContinueWith(t =>
        {
            if (t.IsCanceled) return;
            _stato     = AppStatoTipo.Loading;
            _messaggio = null;
            _conteggio = null;
            NotifyChanged();
        }, TaskScheduler.Default);
    }

    public void Success(string? messaggio = null, int? conteggio = null)
    {
        _loadCts?.Cancel();
        _okCts?.Cancel();

        _stato     = AppStatoTipo.Ok;
        _messaggio = messaggio;
        _conteggio = conteggio;
        NotifyChanged();

        // Auto-pulisce dopo 2 s
        _okCts = new CancellationTokenSource();
        var ct = _okCts.Token;
        _ = Task.Delay(2000, ct).ContinueWith(t =>
        {
            if (t.IsCanceled) return;
            _stato     = AppStatoTipo.Idle;
            _messaggio = null;
            _conteggio = null;
            NotifyChanged();
        }, TaskScheduler.Default);
    }

    public void Error(string messaggio, string? link = null)
    {
        _loadCts?.Cancel();
        _okCts?.Cancel();

        _stato     = AppStatoTipo.Error;
        _messaggio = messaggio;
        _errorLink = link;
        _conteggio = null;
        NotifyChanged();
    }

    public void Clear()
    {
        _loadCts?.Cancel();
        _okCts?.Cancel();

        _stato     = AppStatoTipo.Idle;
        _messaggio = null;
        _errorLink = null;
        _conteggio = null;
        NotifyChanged();
    }

    public void Dispose()
    {
        _loadCts?.Cancel();
        _okCts?.Cancel();
    }

    public void SetTitolo(string? titolo)
    {
        _titoloPagina = titolo;
        NotifyChanged();
    }

    private void NotifyChanged() => OnChange?.Invoke();
}
