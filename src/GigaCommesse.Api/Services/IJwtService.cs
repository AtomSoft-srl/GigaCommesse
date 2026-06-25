using GigaCommesse.Domain.Dtos;

namespace GigaCommesse.Api.Services;

/// <summary>
/// Firma il JWT di sessione a partire dalla SessioneDto.
/// Il token porta l'IDENTITA' (chi sei), NON i permessi (quelli li risolve l'Api server-side).
/// </summary>
public interface IJwtService
{
    /// <summary>Genera un JWT firmato HS256 con i claim identita' della sessione.</summary>
    string GeneraToken(SessioneDto sessione, string token, string? ip, string authLevel);
}
