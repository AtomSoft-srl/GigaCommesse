# CLAUDE.md — GigaCommesse

Gestionale/CRM verticale per **GigaSolar** (installatore FV ed elettrico, Sicilia).
Pipeline: lead → preventivo → commessa → scheda tecnica FV → distinta materiali → pacchetto documentale (DiCo/Relazione/Tavola). Accessi a ruoli, anagrafica unica, AI per bollette/DDT, prima nota.

## Topologia
- **192.168.14.73** — SQL Server 2025 (compat 170). Il DB `GigaCommesse` vive qui.
- **192.168.14.77** — macchina .NET 10 / VS Code / Claude Code (sviluppo).
- **192.168.14.79** — produzione (IIS), futura.

## Stack
.NET 10 + ASP.NET Core + **Blazor Server**, **Dapper** su **stored procedure**, hosting IIS.
AI ibrida: Claude cloud (documenti disordinati) + LLM locale (privacy/volume). Modello = dato (`AgenteAI.Provider`/`Endpoint`).

## REGOLE NON NEGOZIABILI

1. **DISCOVERY PRIMA, CODICE POI.** Mai dedurre nomi di tabelle/colonne/tipi/FK "a senso". Prima si introspeziona lo schema reale (`sys.*`, `INFORMATION_SCHEMA`, le viste `v*`, lo snapshot in `discovery/`), poi si scrive. Vale anche per chi scrive questo file.
2. **MAI HARDCODED.** Soglie, regole, prefissi, prompt AI, permessi, figure: sempre in tabella (`Impostazione`, lookup, `RuoloArea`, `AgenteAI`). Il codice è solo il motore che legge i dati.
3. **NIENTE ENTITY FRAMEWORK.** DTO/service/API scritti a mano, Dapper su stored procedure. Lo schema si gestisce in SSMS, mai da codice. Le scritture passano SOLO da SP (`sp_<Entita>_<Azione>`), le letture dalle viste.
4. **ENFORCEMENT LATO SERVER.** Authorization .NET (policy `area:permesso`) alimentata da `vPermessoOperatore`. Il browser/Blazor nasconde per UX, ma autorizza il server. Ogni service richiama il controllo permessi PRIMA della SP.
5. **ACCOUNT ≠ ANAGRAFICA.** L'operatore (login) si blocca con `Attivo=0`; l'anagrafica resta con la storia. Sono assi indipendenti.
6. **AI ASSISTITA, NON ORACOLO.** L'AI propone, l'umano conferma e firma. L'AI sta nel loop di decisione, mai in quello di calcolo (dimensionamenti e validazioni sono deterministici).
7. **DATO CORRENTE SI PUNTA, DOCUMENTO EMESSO SI CONGELA.** Riferimenti correnti (RT, progettista, IBAN…) sono puntatori in `Impostazione`; all'emissione il documento congela i VALORI stampati, non solo gli ID.
8. **SEGRETI FUORI DAL DB O CIFRATI.** Connection string nei secrets del .77 (DPAPI). Password applicative (es. mail) cifrate nel vault `SEC.Segreto` via `SEC.sp_Vault_Get`/`_Set` (AES, chiave radice = SMK dell'istanza). Mai segreti in chiaro nel DB né nel client.

## Pattern stored procedure (AtomSoft)
`SET NOCOUNT ON`, `TRY/CATCH`, contract di ritorno `SELECT @Status AS Status, @MsgOut AS Messaggio` (+ `Id`/result set), `@OperatoreId INT` per l'audit, logging via `dbo.sp_LogAudit` / `dbo.sp_LogErrore`, soft-delete via `_SetAttivo`. Riferimenti vivi: `sql/1033` (Anagrafica CRUD), `sql/1038` (login OTP), `sql/1045+1048` (vault).

## Cartelle
- `src/` — soluzione .NET (Domain/Data/Services/Api/Web/Tests)
- `sql/` — script numerati del DB (build + SP + patch), storia e riferimento del pattern
- `discovery/` — snapshot datati dello schema reale (output di `1050-discovery.sql`)
- `docs/` — documentazione `.md` numerata (handoff, brief Claude Code, note di progetto)

`CLAUDE.md` sta nella **root** di `GigaCommesse\`; tutti gli altri `.md` vanno in `docs/`.
