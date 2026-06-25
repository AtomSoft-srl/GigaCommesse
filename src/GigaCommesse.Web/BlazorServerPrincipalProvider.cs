using System.Security.Claims;
using GigaCommesse.Services;
using Microsoft.AspNetCore.Components.Authorization;

namespace GigaCommesse.Web;

/// <summary>
/// Implementazione di IPrincipalProvider per Blazor Server.
/// Legge il ClaimsPrincipal dall'AuthenticationStateProvider (scoped al circuito),
/// che è la fonte autorevole indipendente da qualsiasi stato intermediario.
/// In Blazor Server con cookie auth il task è sempre già completato.
/// </summary>
public sealed class BlazorServerPrincipalProvider : IPrincipalProvider
{
    private readonly AuthenticationStateProvider _auth;

    public BlazorServerPrincipalProvider(AuthenticationStateProvider auth) => _auth = auth;

    public ClaimsPrincipal? GetCurrent()
    {
        var task = _auth.GetAuthenticationStateAsync();
        return task.IsCompleted ? task.Result.User : null;
    }
}
