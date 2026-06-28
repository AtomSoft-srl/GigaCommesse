namespace GigaCommesse.Domain.Dtos;

public sealed record SessioneDto(
    int      OperatoreId,
    string   Email,
    string   Nome,
    string?  Ruolo,
    int      Livello,
    DateTime ScadenzaSessione,
    int?     AnagraficaId = null,
    int      TenantId     = 2,
    bool     IsMaster     = false,
    int?     IdentitaId   = null);
