namespace GigaCommesse.Services;

public interface ICurrentOperatore
{
    int     OperatoreId   { get; }
    string? Ip            { get; }
    string? Nome          { get; }
    string? Email         { get; }
    int?    AnagraficaId  { get; }
    int     TenantId      { get; }
    bool    IsMaster      { get; }
    bool    PuoLeggere(string area);
    bool    PuoScrivere(string area);
}
