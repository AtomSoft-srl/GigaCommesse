# 1051 — Brief Claude Code: scaffold + primo slice Anagrafica
**Data discovery schema: 2026-06-21 (discovery/schema_2026-06-21.txt)**

Leggi PRIMA `CLAUDE.md` (root). Regola cardine: **discovery prima, codice poi**. I contratti SP qui sotto vengono dallo snapshot reale — non immaginare nomi o tipi, confronta sempre con `discovery/schema_2026-06-21.txt`.

---

## Struttura soluzione (in `src/`)
```
GigaCommesse.sln
├─ GigaCommesse.Domain     // DTO, enums
├─ GigaCommesse.Data       // ISqlConnectionFactory + repository Dapper
├─ GigaCommesse.Services   // logica + controllo permessi
├─ GigaCommesse.Api        // controller REST sottili
├─ GigaCommesse.Web        // Blazor Server
└─ GigaCommesse.Tests      // xUnit
```
Riferimenti: Data→Domain; Services→Data,Domain; Api→Services,Domain; Web→Services,Domain; Tests→Services.
Pacchetto Dapper su Data. Pacchetto MailKit su Services. **Niente Entity Framework.**

---

## Connessione
- DB `GigaCommesse` su **192.168.14.73**, utente `usrGigaCommesseApp`.
- Connection string dai secrets DPAPI (1031-giga-secrets.ps1, funzione `Enter-GigaEnv`). Mai in chiaro.
- L'utente app ha solo EXECUTE sulle SP + db_datareader sulle viste. **Niente accesso diretto alle tabelle.**

---

## Contratti SP reali (da discovery 2026-06-21)

### Auth (schema dbo)
**sp_Auth_RichiediOtp** `@Email nvarchar(120), @Ip nvarchar(45)=NULL, @MsgOut nvarchar(500) OUTPUT`
→ result set: `Status, Messaggio, Codice, OperatoreId, Email, Nome`

**sp_Auth_VerificaOtp** `@Email nvarchar(120), @Codice nvarchar(12), @Ip nvarchar(45)=NULL, @MsgOut nvarchar(500) OUTPUT`
→ result set: `Status, Messaggio, Token char(64), OperatoreId, Ruolo, ScadenzaSessione`

**sp_Auth_Sessione** `@Token char(64), @MsgOut nvarchar(500) OUTPUT`
→ result set 1: `OperatoreId, Email, Nome, Ruolo, Livello, ScadenzaSessione`
→ result set 2: `Area, Permesso, Scheda, AreaDescrizione` (una riga per area)
→ result set 3: `Status, Messaggio`

**sp_Auth_Logout** `@Token char(64), @Ip nvarchar(45)=NULL, @MsgOut nvarchar(500) OUTPUT`
→ result set: `Status, Messaggio`

### Anagrafica (schema dbo)
**sp_Anagrafica_Lista** `@Search nvarchar(100)=NULL, @TipoAnagId tinyint=NULL, @SoloAttivi bit=1, @MsgOut nvarchar(500) OUTPUT`
→ result set: colonne di `vAnagrafica` (AnagraficaId, Denominazione, PersonaGiuridica, CF, PIVA, Comune, Prov, Telefono, Email, IBAN, Attivo, Tipi)

**sp_Anagrafica_Get** `@Id int, @MsgOut nvarchar(500) OUTPUT`
→ result set 1: riga anagrafica completa
→ result set 2: tipi m:n (TipoAnagId, Codice, Descrizione)

**sp_Anagrafica_Crea** `@Denominazione nvarchar(120), @OperatoreId int, @PersonaGiuridica bit=0, @CF varchar(16)=NULL, @PIVA varchar(20)=NULL, @NatoA nvarchar(60)=NULL, @NatoIl date=NULL, @Indirizzo nvarchar(160)=NULL, @Cap varchar(5)=NULL, @Comune nvarchar(80)=NULL, @Prov char(2)=NULL, @Telefono nvarchar(30)=NULL, @Email nvarchar(120)=NULL, @PEC nvarchar(120)=NULL, @IBAN varchar(34)=NULL, @Titolo nvarchar(20)=NULL, @Ordine nvarchar(80)=NULL, @NumAlbo varchar(20)=NULL, @Note nvarchar(MAX)=NULL, @TipiCsv nvarchar(100)=NULL, @IP nvarchar(45)=NULL, @MsgOut nvarchar(500) OUTPUT`
→ result set: `Status, Messaggio, Id`

**sp_Anagrafica_Aggiorna** — stessi parametri di Crea + `@Id int` in testa, senza `Id` nell'output
→ result set: `Status, Messaggio`

**sp_Anagrafica_SetAttivo** `@Id int, @Attivo bit, @OperatoreId int, @IP nvarchar(45)=NULL, @MsgOut nvarchar(500) OUTPUT`
→ result set: `Status, Messaggio`

### Vault (schema SEC)
**SEC.sp_Vault_Get** `@Categoria nvarchar(30), @Chiave nvarchar(100), @ValoreOut nvarchar(MAX) OUTPUT, @MsgOut nvarchar(500) OUTPUT`
→ result set: `Status, Messaggio`

---

## Login OTP (due passi)
1. Form email → `sp_Auth_RichiediOtp` → il **MailService** invia il codice via SMTP.
2. Form codice → `sp_Auth_VerificaOtp` → ottieni `Token`.
3. `sp_Auth_Sessione(Token)` → carica operatore + permessi nei **claims** (.NET ClaimsPrincipal). Definisci policy `area:permesso` (es. `vendita:W`) + `AuthorizationHandler` custom che legge i claims. `[Authorize(Policy="vendita:W")]` sugli endpoint API; `<AuthorizeView Policy="vendita:W">` in Blazor per UX.
4. Logout → `sp_Auth_Logout`.

### MailService
- Libreria **MailKit** (Aruba porta 465 = SSL implicito `SslOnConnect`, non STARTTLS).
- Parametri da `dbo.CanaleEmail WHERE Codice='servizio'`: SmtpHost, SmtpPorta, SmtpSsl, Mittente, MittenteNome, Utente, SegretoChiave.
- Password: `SEC.sp_Vault_Get @Categoria='email', @Chiave='servizio.password'` → `@ValoreOut`. **Mai loggarla.**

---

## Slice Anagrafica (pattern da replicare ovunque)

### Domain
`AnagraficaDto`: tutti i campi della tabella + `List<TipoAnagraficaDto> Tipi`.
`TipoAnagraficaDto`: `TipoAnagId, Codice, Descrizione`.

### Data
`AnagraficaRepository` con Dapper:
- `Lista(search, tipoAnagId, soloAttivi)` → `sp_Anagrafica_Lista` → `IEnumerable<AnagraficaDto>`
- `Get(id)` → `sp_Anagrafica_Get` → `AnagraficaDto` (con multi-result set per i tipi)
- `Crea(dto, operatoreId, ip)` → `sp_Anagrafica_Crea` → `(int status, string msg, int id)`
- `Aggiorna(dto, operatoreId, ip)` → `sp_Anagrafica_Aggiorna` → `(int status, string msg)`
- `SetAttivo(id, attivo, operatoreId, ip)` → `sp_Anagrafica_SetAttivo` → `(int status, string msg)`

### Services
`AnagraficaService`: controlla permesso area `vendita` (R per lettura, W per scrittura) PRIMA di chiamare il repository. Se `Status != 0` dalla SP, lancia eccezione applicativa con il messaggio.

### Web (Blazor Server)
- `/anagrafiche` — lista con ricerca e filtro tipo, paginata. Protetta con `AuthorizeView Policy="vendita:R"`.
- `/anagrafiche/new` e `/anagrafiche/{id}` — scheda (campi + selezione tipi m:n). Protetta `vendita:W` per salvataggio.
- Soft-delete (disattiva/riattiva) via `SetAttivo`.

---

## MainLayout
Menu laterale: una voce per area con almeno permesso R, generata dai claims caricati al login. Logo `gigasolar-logo.png` da `wwwroot/img`.

---

## Viste disponibili in lettura (dal discovery)
`vAnagrafica, vCommessaRiepilogo, vCommessaTotale, vComponenteCommessa, vDettaglioCommessa, vDicoCompilazione, vInverterElettrico, vKitMontaggio, vModuloElettrico, vOperatore, vPermessoOperatore, vSchedaFV, vStringaCalcolo, vArticoloDimensionale, vArticoloFoto`

---

## Definition of done
- Si avvia su .77, login OTP funzionante con `gmotta@gigasolar.it`, OTP recapitato su `no-reply@gigasolar.it`.
- Menu filtrato dai permessi (admin vede tutte e 7 le aree).
- Lista anagrafiche visibile, scheda che crea/modifica passando dalle SP.
- `Status != 0` dalla SP → messaggio di errore in UI, niente eccezione non gestita.

---

## Stop obbligatori
1. Dopo lo scaffold (struttura cartelle + progetti) — mostra l'albero, aspetta ok.
2. Dopo i DTO e i repository — mostra le firme dei metodi, aspetta ok.
3. Non proseguire in autonomia oltre ogni stop.
