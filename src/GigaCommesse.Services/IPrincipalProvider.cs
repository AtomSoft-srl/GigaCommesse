using System.Security.Claims;

namespace GigaCommesse.Services;

/// <summary>
/// Fornisce il ClaimsPrincipal corrente in modo indipendente dallo scope DI.
/// Implementato nel layer Web da BlazorServerPrincipalProvider.
/// </summary>
public interface IPrincipalProvider
{
    ClaimsPrincipal? GetCurrent();
}
