namespace GigaCommesse.Web.Auth.Services;

// /api/auth/richiedi-otp — OK 200: { ok: true } · KO 400: { errore, cooldown }
public sealed class RichiediOtpEsito
{
    public bool Ok { get; set; }
    public string? Errore { get; set; }
    public bool Cooldown { get; set; }
}

// /api/auth/verifica-otp — OK 200: { token } · KO 401: { errore }. 'Ok' lo deriva il client dallo status.
public sealed class VerificaOtpEsito
{
    public bool Ok { get; set; }
    public string? Errore { get; set; }
    public string? Token { get; set; }
}

// /api/piattaforma/branding — risposta anonima (nomi reali da 1409)
public sealed class BrandingDto
{
    public string? LogoUrl { get; set; }
    public string? OtpIntervalloSecondi { get; set; } // string sul wire -> int.TryParse lato consumo
    public string? Tema { get; set; }
    public BrandingVersioneDto? Versione { get; set; }
}

public sealed class BrandingVersioneDto
{
    public string? Versione { get; set; }
    public DateTime? DataPubblicazione { get; set; } // ISO 8601 dall'Api -> DateTime? deserializza pulito; il markup la formatta dd/MM/yyyy
    public string? DescrizioneMini { get; set; }
    public string? DescrizioneEstesa { get; set; }
}

// /api/piattaforma/sso-return — 200: dest ammessa; 404: non ammessa. ReturnId incluso per tracciabilita'.
public sealed class SsoReturnDto
{
    public string ReturnId    { get; set; } = "";
    public string CallbackUrl { get; set; } = "";
    public string TargetApp   { get; set; } = "";
}

// /api/exchange/generate — risposta { code, scadenza }. Ci serve solo il code.
public sealed class ExchangeGeneraEsito
{
    public string? Code { get; set; }
}
