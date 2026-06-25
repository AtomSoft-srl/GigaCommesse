namespace GigaCommesse.Services;

// TODO: sostituire con l'implementazione che legge i claims del login (Scoped, da IHttpContextAccessor)
internal sealed class CurrentOperatoreFittizio : ICurrentOperatore
{
    public int     OperatoreId  => 1;
    public string? Ip           => null;
    public string? Nome         => "Dev Fittizio";
    public string? Email        => null;
    public int?    AnagraficaId => null;
    public int     TenantId     => 2;
    public bool    IsMaster     => false;

    public bool PuoLeggere(string area)  => true;
    public bool PuoScrivere(string area) => true;
}
