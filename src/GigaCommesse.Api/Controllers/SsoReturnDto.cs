namespace GigaCommesse.Api.Controllers;

// SP AUTH.sp_SsoReturn_Risolvi ha due path:
//   data-path:  rs0 = (ReturnId, CallbackUrl, TargetApp)  → rs1 = contract (Status=0)
//   error-path: rs0 = contract solo (Status>0, Messaggio)  → grid consumato dopo prima lettura
// Aggiungendo Status/Messaggio alla classe, Dapper mappa entrambi i path nella stessa lettura.
// In data-path Status=0/Messaggio=null; in error-path ReturnId=""/""/CallbackUrl=""/""/TargetApp=""/"".
public sealed class SsoReturnDto
{
    public string  ReturnId    { get; set; } = "";
    public string  CallbackUrl { get; set; } = "";
    public string  TargetApp   { get; set; } = "";
    public int     Status      { get; set; }        // 0 in data-path, >0 in error-path
    public string? Messaggio   { get; set; }        // null in data-path, set in error-path
}
