<#  GigaCommesse — 1053 — sqlcmd trasparente (no password a ogni accesso)
    Carica SQLCMDSERVER/DBNAME/USER/PASSWORD dai secret DPAPI del 1031.
    A riposo la password resta cifrata (GIGA_PWD_*_ENC, DPAPI CurrentUser sul .77);
    in chiaro solo dentro la sessione corrente. Dopo Enter-GigaSqlcmd basta:
        sqlcmd -i sql\1050-discovery.sql -o discovery\out.txt -W -s"|"
    PREREQUISITO: aver fatto una volta  Set-GigaSecret -Quale Dev  (e/o App) dal 1031.
#>

function Enter-GigaSqlcmd {
    param([ValidateSet('App','Dev')][string]$Quale = 'Dev')

    $user = @{ App = 'usrGigaCommesseApp'; Dev = 'usrGigaCommesseDEV' }[$Quale]
    $enc  = [Environment]::GetEnvironmentVariable("GIGA_PWD_$($Quale.ToUpper())_ENC", 'User')
    if (-not $enc) { Write-Warning "Secret mancante: lancia prima  Set-GigaSecret -Quale $Quale  (1031)."; return }

    # decifra DPAPI -> stringa, solo in sessione
    $sec  = ConvertTo-SecureString $enc
    $bstr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($sec)
    $pwd  = [Runtime.InteropServices.Marshal]::PtrToStringAuto($bstr)
    [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($bstr)

    $env:SQLCMDSERVER   = '192.168.14.73'
    $env:SQLCMDDBNAME   = 'GigaCommesse'
    $env:SQLCMDUSER     = $user
    $env:SQLCMDPASSWORD = $pwd
    Write-Host "sqlcmd agganciato a GigaCommesse come $user (sessione corrente)." -ForegroundColor Green
}

function Exit-GigaSqlcmd {
    Remove-Item Env:SQLCMDPASSWORD,Env:SQLCMDUSER,Env:SQLCMDSERVER,Env:SQLCMDDBNAME -ErrorAction SilentlyContinue
}
