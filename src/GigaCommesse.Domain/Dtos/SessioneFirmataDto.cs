namespace GigaCommesse.Domain.Dtos;

/// <summary>
/// Esito di una verifica OTP andata a buon fine: la sessione caricata + il livello auth dalla policy.
/// I permessi NON sono inclusi di proposito: non viaggiano nel JWT (li risolve l'Api server-side).
/// </summary>
public sealed class SessioneFirmataDto
{
    public SessioneDto Sessione       { get; set; } = null!;
    public string      TokenSessione  { get; set; } = "";
    public string      AuthLevel      { get; set; } = "otp";
}
