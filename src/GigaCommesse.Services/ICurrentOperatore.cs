namespace GigaCommesse.Services;

public interface ICurrentOperatore
{
    int     OperatoreId   { get; }
    string? Ip            { get; }
    string? Nome          { get; }
    string? Email         { get; }
    int?    AnagraficaId  { get; }
    int?    IdentitaId    { get; }
    int     TenantId      { get; }
    bool    IsMaster      { get; }
    int     Livello       { get; }
    string? AuthLevel     { get; }
    bool    PuoLeggere(string area);
    bool    PuoScrivere(string area);
}
