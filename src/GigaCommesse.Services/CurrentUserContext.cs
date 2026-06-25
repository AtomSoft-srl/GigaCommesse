using System.Security.Claims;

namespace GigaCommesse.Services;

/// <summary>
/// Contenitore Scoped del ClaimsPrincipal corrente.
/// Popolato da MainLayout all'avvio del circuito Blazor.
/// </summary>
public sealed class CurrentUserContext
{
    public ClaimsPrincipal? User { get; set; }
}
