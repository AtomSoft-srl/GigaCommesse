namespace GigaCommesse.Api.Controllers;

// SP AUTH.sp_TenantDominio_Risolvi — Pattern A (due RS):
//   data-path:  rs0 = (Dominio, CallbackUrl, TargetApp, TenantId, ContestoId, ...)  → rs1 = contract (Status=0)
//   error-path: rs0 = contract solo (Status>0, Messaggio)  → grid consumato dopo prima lettura
// Status/Messaggio mappati sullo stesso tipo: in data-path Status=0/Messaggio=null.
public sealed class TenantDominioDto
{
    public string  Dominio     { get; set; } = "";
    public string  CallbackUrl { get; set; } = "";
    public string? TargetApp   { get; set; }          // null per facce non ancora nel tubo SSO
    public int     TenantId    { get; set; }
    public int     ContestoId  { get; set; }
    public int     Status      { get; set; }          // 0 data-path, >0 error-path
    public string? Messaggio   { get; set; }
}
