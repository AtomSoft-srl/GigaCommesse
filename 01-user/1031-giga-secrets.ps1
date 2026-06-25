<#
================================================================================
 GigaSolar · GigaCommesse — GESTIONE PASSWORD DB (cifrate in ambiente utente)
 File 1031. PowerShell (Windows). Supersede il 1029 (default server corretto).
 Dot-source nel profilo o all'occorrenza.
 --------------------------------------------------------------------------------
 TOPOLOGIA
   192.168.14.73  SQL Server 2025  (qui vive il DB GigaCommesse)
   192.168.14.77  .NET 10 / VS Code + Claude Code  (qui gira/compila l'app dev)
   192.168.14.79  produzione (IIS, al deploy)
   -> La password si cifra e si memorizza sul .77 (dove gira l'app e si compone
      la connection string). Il Server della connection string punta al .73.

 SCOPO
   Tenere le password di usrGigaCommesseApp / usrGigaCommesseDEV fuori da ogni
   file: niente in .ps1, niente in appsettings, niente nel repo. A riposo sono
   cifrate con DPAPI (legate al TUO account Windows su QUESTA macchina, il .77).
   A runtime la connection string si materializza solo in una variabile
   d'ambiente di PROCESSO, che muore col terminale e non tocca mai il disco.

 MODELLO DI SICUREZZA (onesto)
   - A riposo: cifrato DPAPI CurrentUser. Altro utente o altra macchina -> no.
   - Su disco/registro: solo il blob cifrato, MAI la password in chiaro.
   - Limite: un processo che gira con la TUA identita' puo' decifrare. Sul .77
     Claude Code gira come Administrator, quindi se vuoi che l'agente non veda
     il valore nemmeno a runtime, lancia 'Enter-GigaEnv' + 'dotnet run' in un
     terminale DEDICATO, separato da quello dove opera l'agente. La garanzia
     forte e' comunque "niente password in chiaro su disco/file/repo".
   - Solo Windows (DPAPI). Vale per lo SVILUPPO sul .77.
   - PRODUZIONE (.79 / IIS): l'app pool gira con altra identita' -> DPAPI-tuo non
     si applica. Meccanismo dedicato al deploy. Non ora.
 --------------------------------------------------------------------------------
 PREREQUISITI CONNESSIONE .77 -> .73 (verificare sul .73, lato SQL):
   - Istanza in MIXED MODE (SQL + Windows auth), altrimenti i login SQL
     usrGigaCommesse* vengono creati ma non possono autenticarsi.
   - TCP/IP abilitato (SQL Server Configuration Manager).
   - Firewall .73 aperto sulla porta SQL (1433 default).
 --------------------------------------------------------------------------------
 USO RAPIDO
   . .\1031-giga-secrets.ps1           # carica le funzioni nella sessione
   Set-GigaSecret -Quale App           # una tantum: digiti la password (nascosta)
   Set-GigaSecret -Quale Dev
   Enter-GigaEnv  -Quale App           # carica la connection string per QUESTA shell
   dotnet run                          # l'app legge GetConnectionString('GigaCommesse')
================================================================================
#>

# Mappa logica -> login SQL reale (coerente col file 1028)
$script:GigaUser   = @{ App = 'usrGigaCommesseApp'; Dev = 'usrGigaCommesseDEV' }
# Default di rete (correggibili da parametro a ogni chiamata)
$script:GigaServer = '192.168.14.73'
$script:GigaDb     = 'GigaCommesse'

function Set-GigaSecret {
    <# Cifra (DPAPI) e memorizza la password nell'ambiente utente persistente. #>
    [CmdletBinding()]
    param([Parameter(Mandatory)][ValidateSet('App','Dev')][string]$Quale)

    $envName = "GIGA_PWD_$($Quale.ToUpper())_ENC"
    $sec = Read-Host -AsSecureString -Prompt "Password per $($script:GigaUser[$Quale]) (input nascosto)"
    if ($sec.Length -eq 0) { Write-Warning 'Password vuota: operazione annullata.'; return }

    $enc = ConvertFrom-SecureString -SecureString $sec      # DPAPI CurrentUser -> stringa cifrata
    [Environment]::SetEnvironmentVariable($envName, $enc, 'User')   # persistente (registro HKCU)
    Set-Item -Path "Env:$envName" -Value $enc                # disponibile anche in questa sessione
    Write-Host "OK: password '$Quale' cifrata in variabile utente $envName" -ForegroundColor Green
}

function Get-GigaSecret {
    <# Recupera la password. Default: SecureString. Con -InChiaro: testo (usa con cautela). #>
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)][ValidateSet('App','Dev')][string]$Quale,
        [switch]$InChiaro
    )
    $envName = "GIGA_PWD_$($Quale.ToUpper())_ENC"
    $enc = [Environment]::GetEnvironmentVariable($envName, 'User')
    if (-not $enc) { throw "Nessuna password salvata per '$Quale'. Esegui prima: Set-GigaSecret -Quale $Quale" }

    $sec = ConvertTo-SecureString -String $enc               # DPAPI decrypt (solo stesso utente/PC)
    if ($InChiaro) { return [System.Net.NetworkCredential]::new('', $sec).Password }
    return $sec
}

function Test-GigaSecret {
    <# True se esiste una password salvata per App/Dev. #>
    param([Parameter(Mandatory)][ValidateSet('App','Dev')][string]$Quale)
    [bool][Environment]::GetEnvironmentVariable("GIGA_PWD_$($Quale.ToUpper())_ENC", 'User')
}

function Remove-GigaSecret {
    <# Cancella la password salvata (registro utente + sessione corrente). #>
    param([Parameter(Mandatory)][ValidateSet('App','Dev')][string]$Quale)
    $envName = "GIGA_PWD_$($Quale.ToUpper())_ENC"
    [Environment]::SetEnvironmentVariable($envName, $null, 'User')
    if (Test-Path "Env:$envName") { Remove-Item "Env:$envName" }
    Write-Host "Rimossa password '$Quale' ($envName)" -ForegroundColor Yellow
}

function Enter-GigaEnv {
    <#
      Decifra al volo e compone la connection string in una variabile d'ambiente
      di PROCESSO (effimera: vive solo in questa sessione, mai su disco).
      L'app .NET la legge con Configuration.GetConnectionString('GigaCommesse').
    #>
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)][ValidateSet('App','Dev')][string]$Quale,
        [string]$Server    = $script:GigaServer,
        [string]$Database  = $script:GigaDb,
        [string]$ConfigKey = 'ConnectionStrings__GigaCommesse'
    )
    $plain = Get-GigaSecret -Quale $Quale -InChiaro
    $user  = $script:GigaUser[$Quale]
    $cs = "Server=$Server;Database=$Database;User ID=$user;Password=$plain;Encrypt=True;TrustServerCertificate=True"
    Set-Item -Path "Env:$ConfigKey" -Value $cs      # SOLO processo: niente su disco
    $plain = $null
    Write-Host "Connection string ($Quale -> $Server) caricata in `$env:$ConfigKey per questa sessione." -ForegroundColor Green
    Write-Host "Ora 'dotnet run': l'app legge GetConnectionString('GigaCommesse')."                       -ForegroundColor DarkGray
}

function Exit-GigaEnv {
    <# Pulisce la connection string dalla sessione corrente. #>
    param([string]$ConfigKey = 'ConnectionStrings__GigaCommesse')
    if (Test-Path "Env:$ConfigKey") { Remove-Item "Env:$ConfigKey" }
    Write-Host "Ripulita `$env:$ConfigKey dalla sessione." -ForegroundColor Yellow
}

function Invoke-GigaSqlcmd {
    <#
      Query al volo via sqlcmd, password recuperata senza stamparla.
      NOTA: -P passa la password sulla riga di comando di sqlcmd (visibile nella
      process list). Per test rapidi va bene; evita in script schedulati/loggati.
    #>
    param(
        [Parameter(Mandatory)][string]$Query,
        [ValidateSet('App','Dev')][string]$Quale = 'Dev',
        [string]$Server   = $script:GigaServer,
        [string]$Database = $script:GigaDb
    )
    $plain = Get-GigaSecret -Quale $Quale -InChiaro
    try   { sqlcmd -S $Server -d $Database -U $script:GigaUser[$Quale] -P $plain -Q $Query }
    finally { $plain = $null }
}

<#
================================================================================
 LATO .NET (riferimento per lo scaffold — nessuna password nel codice)

   // appsettings.json: ConnectionStrings vuoto o assente; il valore arriva
   // dall'ambiente di processo (Enter-GigaEnv). Convenzione ASP.NET Core:
   //   ConnectionStrings__GigaCommesse  ->  GetConnectionString("GigaCommesse")

   var cs = builder.Configuration.GetConnectionString("GigaCommesse")
            ?? throw new InvalidOperationException(
                 "Connection string assente. Lancia Enter-GigaEnv prima di dotnet run.");
   // ISqlConnectionFactory usa 'cs' per aprire la connessione (Dapper su SP).

 PROFILO POWERSHELL (per avere le funzioni sempre pronte):
   notepad $PROFILE
   . "C:\percorso\1031-giga-secrets.ps1"
================================================================================
#>
