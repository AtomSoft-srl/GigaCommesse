namespace GigaCommesse.Api.Controllers;

// riga DATI di AUTH.sp_SsoReturn_Risolvi (rs0). Status/Messaggio NON qui: stanno nel rs STATO (contract).
public sealed class SsoReturnDto
{
    public string ReturnId    { get; set; } = "";
    public string CallbackUrl { get; set; } = "";
    public string TargetApp   { get; set; } = "";
}
