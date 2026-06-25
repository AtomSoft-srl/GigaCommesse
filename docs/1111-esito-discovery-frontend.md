# 1111 — Discovery Frontend: GigaCommesse.Web

Data lettura: 2026-06-22 (completato). Modalità sola lettura.

---

## 1. Struttura cartelle `src/GigaCommesse.Web/`

```
Components/
  App.razor
  Routes.razor
  _Imports.razor
  Layout/
    AccessoLayout.razor
    AccessoLayout.razor.css
    MainLayout.razor
    MainLayout.razor.css
    NavMenu.razor
    NavMenu.razor.css
    ReconnectModal.razor
    ReconnectModal.razor.js (asset Blazor)
  Pages/
    Accesso.razor
    Counter.razor
    Home.razor
    NotFound.razor
    Weather.razor
    Aiuto/
      ErroreKB.razor
    Anagrafiche/
      AnagraficaLista.razor
      AnagraficaScheda.razor
  Shared/
    ComuneAutocomplete.razor
    ComuneAutocomplete.razor.css
    RedirectToLogin.razor
    StatusBar.razor
    StatusBar.razor.css
    ThemeSwitcher.razor
wwwroot/
  app.css
  favicon.png
  img/gigasolar.png
  js/theme.js
  lib/bootstrap/...
```

---

## 2. Guscio — `App.razor`

```html
<!DOCTYPE html>
<html lang="it" data-theme="avorio">
<head>
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <base href="/" />
    <script>(function(){var t=localStorage.getItem('giga-theme');if(t)document.documentElement.setAttribute('data-theme',t);})();</script>
    <ResourcePreloader />
    <link rel="stylesheet" href="@Assets[...bootstrap...]" />
    <link rel="stylesheet" href="@Assets["app.css"]" />
    <link rel="stylesheet" href="@Assets["GigaCommesse.Web.styles.css"]" />
    <ImportMap />
    <link rel="icon" type="image/png" href="favicon.png" />
    <HeadOutlet />
</head>
<body>
    <Routes />
    <ReconnectModal />
    <script src="@Assets["_framework/blazor.web.js"]"></script>
    <script src="js/theme.js"></script>
</body>
</html>
```

**FOUC prevention**: script inline nell'`<head>` legge `localStorage['giga-theme']` e imposta `data-theme` sull'elemento `<html>` *prima* del rendering, evitando il flash al colore di default.

**Default theme**: `data-theme="avorio"` (attributo HTML, non JS). Se localStorage è vuoto resta avorio.

**Ordine CSS**: Bootstrap → `app.css` (design system + overrides) → `GigaCommesse.Web.styles.css` (stili scoped `.razor.css` compilati).

---

## 3. Layout principale — `MainLayout.razor`

```razor
@inherits LayoutComponentBase
<div class="page">
    <div class="sidebar"><NavMenu /></div>
    <main>
        <div class="top-row px-4">
            <StatusBar />
            <ThemeSwitcher />
            <a href="/accesso/esci" class="top-esci">Esci</a>
        </div>
        <article class="content px-4">@Body</article>
    </main>
</div>
<div id="blazor-error-ui" data-nosnippet>
    Si è verificato un errore non gestito.
    <a href="." class="reload">Ricarica</a>
    <span class="dismiss">✕</span>
</div>
```

**Struttura** (CSS in `MainLayout.razor.css`):
- Mobile (`≤640px`): `.page` colonna, sidebar nascosta dietro hamburger.
- Desktop (`≥641px`): `.page` riga; `.sidebar` fissa 250px, 100vh, `position:sticky top:0`.
- `top-row`: altezza 3.5rem, `position:sticky top:0 z-index:1`, allineata a destra. Contiene StatusBar (flex:1), ThemeSwitcher, link Esci.
- `#blazor-error-ui`: fixed bottom, visibile solo su errori Blazor non gestiti. Colori `--warning-bg / --warning-text`.

**Logo e titolo**: nel NavMenu (vedi §4), non nella top-row.

**Layout login**: `AccessoLayout.razor` — layout alternativo usato da `Accesso.razor`. Struttura minimale:
```razor
@inherits LayoutComponentBase
<div class="accesso-pagina">@Body</div>
```
CSS: `min-height:100vh`, `display:flex`, `align-items:center`, `justify-content:center`. Centra la card di login a schermo pieno.

---

## 4. Menu di navigazione — `NavMenu.razor`

**Meccanismo**: **hardcoded nel markup**. Non è generato da un servizio né guidato da claims. Le voci sono `<NavLink>` statici.

```razor
<div class="top-row ...">
    <a class="navbar-brand" href="">
        <img src="/img/gigasolar.png" alt="GigaSolar" height="28" class="me-2" />
        GigaCommesse
    </a>
</div>
<input type="checkbox" title="Navigation menu" class="navbar-toggler" />
<div class="nav-scrollable" onclick="document.querySelector('.navbar-toggler').click()">
    <nav class="nav flex-column">
        <div class="nav-item px-3">
            <NavLink class="nav-link" href="" Match="NavLinkMatch.All">
                <span class="bi bi-house-door-fill-nav-menu"></span> Home
            </NavLink>
        </div>
        <div class="nav-item px-3">
            <NavLink class="nav-link" href="anagrafiche">
                <span class="bi bi-people-fill-nav-menu"></span> Anagrafiche
            </NavLink>
        </div>
    </nav>
</div>
```

**Voci attuali**: Home (`/`), Anagrafiche (`/anagrafiche`).

**Hamburger mobile**: `<input type="checkbox" class="navbar-toggler">` — nessun JS, toggling CSS puro tramite `:checked ~ .nav-scrollable`.

**Logo**: `img/gigasolar.png`, altezza 28px, nella `.navbar-brand` del sidebar header. Testo "GigaCommesse" accanto.

**Icone**: via CSS `mask-image` su `.bi` (SVG inline base64). Colore = `currentColor` del link. Presenti: `bi-house-door-fill-nav-menu`, `bi-people-fill-nav-menu`.

**Stato attivo**: `.nav-link.active` → `background-color: var(--sidebar-active-bg)`, `color: var(--sidebar-active-text)`.

**Implicazione**: aggiungere una voce richiede modifica manuale al markup. Non esiste (ancora) un meccanismo claims-driven per mostrare/nascondere voci.

---

## 5. Routing e autenticazione — `Routes.razor` + `Program.cs`

### `Routes.razor`
```razor
<CascadingAuthenticationState>
    <Router AppAssembly="typeof(Program).Assembly" NotFoundPage="typeof(Pages.NotFound)">
        <Found Context="routeData">
            <AuthorizeRouteView RouteData="routeData" DefaultLayout="typeof(Layout.MainLayout)">
                <NotAuthorized>
                    <RedirectToLogin />
                </NotAuthorized>
            </AuthorizeRouteView>
            <FocusOnNavigate RouteData="routeData" Selector="h1" />
        </Found>
    </Router>
</CascadingAuthenticationState>
```

- `DefaultLayout` = `MainLayout`. Le pagine possono sovrascriverlo con `@layout`.
- `NotAuthorized` → `RedirectToLogin` → `Nav.NavigateTo("/accesso", forceLoad: true)`.
- 404 → `Pages.NotFound` (route `/not-found`), usa `@layout MainLayout`.

### `Program.cs` — autenticazione

**Schema**: Cookie (`CookieAuthenticationDefaults`).
- `LoginPath = "/accesso"`, `HttpOnly = true`, `SameSite = Strict`.
- **FallbackPolicy**: `RequireAuthenticatedUser` — tutte le route richiedono login, salvo `[AllowAnonymous]` esplicito.
- `MapRazorComponents<App>().AllowAnonymous()` — necessario perché il componente radice sia accessibile; la protezione reale è in `AuthorizeRouteView`.

**Claims nel cookie** (emessi da `/accesso/conferma` POST):
| Claim | Contenuto |
|---|---|
| `ClaimTypes.NameIdentifier` | `OperatoreId` (int) |
| `ClaimTypes.Name` | Nome operatore |
| `ClaimTypes.Email` | Email operatore |
| `ClaimTypes.Role` | Ruolo |
| `giga-token` | Token OTP sessione |
| `giga-ip` | IP remoto |
| `authlevel` | Livello auth effettivo |
| `perm` (multipli) | `area:R` o `area:W` per ogni permesso |

**Normalizzazione permessi**: area lowercase, permesso uppercase. `W` implica automaticamente anche `R` (aggiunto come claim separato).

**Endpoint HTTP (non Blazor)**:
- `POST /accesso/conferma` — crea il cookie di sessione. `[AllowAnonymous]`, `DisableAntiforgery`. Legge `token` da form, chiama `authRepo.GetSessioneAsync` + `GetPolicyAuthAsync`, costruisce il `ClaimsPrincipal`, chiama `SignInAsync`, redirect a `/`.
- `GET /accesso/esci` — chiama `authRepo.LogoutAsync`, poi `SignOutAsync`, redirect a `/accesso`. `[AllowAnonymous]`.

---

## 6. Home attuale — `Home.razor`

```razor
@page "/"
<PageTitle>Home</PageTitle>
<h1>Hello, world!</h1>
Welcome to your new app.
```

**Placeholder Blazor scaffold**. Non è stata ancora personalizzata. Layout = `MainLayout` (default).

---

## 7. Pagine già costruite

| Rotta | File | Layout | rendermode | Note |
|---|---|---|---|---|
| `/` | `Home.razor` | MainLayout | SSR | Placeholder |
| `/accesso` | `Accesso.razor` | AccessoLayout | InteractiveServer | Login OTP + versione |
| `/anagrafiche` | `AnagraficaLista.razor` | MainLayout | InteractiveServer | Lista con filtri |
| `/anagrafiche/new` | `AnagraficaScheda.razor` | MainLayout | InteractiveServer | Form nuova anagrafica |
| `/anagrafiche/{Id:int}` | `AnagraficaScheda.razor` | MainLayout | InteractiveServer | Modifica anagrafica |
| `/aiuto/errori/{Codice}` | `ErroreKB.razor` | MainLayout | InteractiveServer | KB errori; `[AllowAnonymous]` |
| `/not-found` | `NotFound.razor` | MainLayout | SSR | 404 custom |
| `/counter` | `Counter.razor` | MainLayout | InteractiveServer | Scaffold Blazor |
| `/weather` | `Weather.razor` | MainLayout | StreamRendering | Scaffold Blazor |

### `AnagraficaLista.razor` (`/anagrafiche`)
- Filtri: testo libero (denominazione/CF/PIVA), dropdown tipo anagrafica, checkbox solo attivi.
- Tabella: denominazione, tipi, CF/PIVA, comune+prov, email, badge attivo/inattivo, azioni (Modifica link, Disattiva/Riattiva button).
- Classi DS: `thead-ds`, `row-inactive`, `badge-attivo/inattivo`, `btn-ds-danger/success`.
- Pattern errori: `catch` silenzioso → `righe = []`; `IAppStatus.Error` già notificato da `DbExecutor`.

### `AnagraficaScheda.razor` (`/anagrafiche/new`, `/anagrafiche/{Id:int}`)
- Campi: Denominazione*, PersonaGiuridica (checkbox), CF, PIVA.
- Se `!PersonaGiuridica`: Nato/a a (`ComuneAutocomplete SoloNome`), Data di nascita.
- Indirizzo (via / civico) — campo testo libero.
- Comune — `ComuneAutocomplete` modalità full (lega `ComuneId`, `Comune`, `Prov`, `Cap`).
- CAP e Prov — input separati editabili (si popolano dall'autocomplete ma possono essere sovrascritti).
- Telefono, Email, PEC, IBAN, Titolo, Ordine professionale, N° Albo, Note (textarea).
- Tipi: checkbox multipli da lookup `TipoAnagrafica`.
- Pulsanti: Salva (btn-primary), Annulla (btn-outline-secondary link).

### `Accesso.razor` (`/accesso`)
- Layout: `AccessoLayout` (card centrata).
- Richiede email → chiama `sp_OTP_Invia`, mostra campo token.
- Conferma OTP: `POST /accesso/conferma` (endpoint HTTP, non Blazor).
- Mostra errori da query param `?err=`.
- In fondo alla card: **versione app** caricata da `VersioneService.GetCorrenteAsync()` (silent). Se Status≠0 → nessuna riga. Mostra: `v{Versione}`, data pubblicazione, DescrizioneMini, pulsante "novità" (toggle `DescrizioneEstesa` come MarkupString).

### `ErroreKB.razor` (`/aiuto/errori/{Codice}`)
- `[AllowAnonymous]` — accessibile senza login.
- Parametro rotta `{Codice}` + `[SupplyParameterFromQuery(Name="errorId")] public long? ErrorId`.
- Se `Codice == "tecnico"`: testo generico + blocco debug admin (visibile a chi ha `perm:operatori` o `perm:impostazioni`), mostra dettaglio `ErrorLog` entry.
- Altrimenti: chiama `sp_CatalogoErrore_GetByCodice` → mostra `Titolo`, `Spiegazione`, `CosaFare`.
- Non trovato: "Pagina non trovata".

---

## 8. Componenti condivisi

### `StatusBar.razor`

Posizione: fascia superiore di `MainLayout`, `flex:1` nella `top-row`.

**Struttura**:
- Sinistra: breadcrumb (home icon + segmenti da URL, separati da `›`).
- Destra: indicatore di stato (Loading / Ok / Error).

**Breadcrumb**: generato da `Nav.Uri` al volo in `AggiornaBreadcrumb()`. Mappa segmenti URL → etichette italiane (`anagrafiche`→`Anagrafiche`, `commesse`→`Commesse`, `new`→`Nuova`, ecc.). Si aggiorna su `LocationChanged`.

**Stati**:
- `Loading`: spinner rotante (animazione CSS `sbar-spin`), "Caricamento…". Colore `--text-soft`.
- `Ok`: icona check + eventuale conteggio (`N risultati`) o messaggio. Colore `--success-text`. Auto-clear dopo 2s.
- `Error`: icona warning + messaggio (cliccabile se `ErrorLink != null` → `<a class="sbar__errlink">`), pulsante ×. Background `--danger-bg`, bordo `--danger-text`.

**Binding**: `@inject IAppStatus AppStatus` + `AppStatus.OnChange += OnStatusChanged` (Dispose in `IDisposable`).

**Log debug**: `Logger.LogDebug("StatusBar: IAppStatus#{Id}", ...)` — utile per verificare condivisione istanza Scoped.

### `ThemeSwitcher.razor`

```razor
@rendermode InteractiveServer
<select class="form-select form-select-sm theme-select"
        @bind="tema" @bind:after="ApplicaAsync">
    <!-- avorio, notte, ambra, mare, foresta, ardesia -->
</select>
```

- **Al primo render** (`OnAfterRenderAsync firstRender`): legge preferenza da `PreferenzaService` (chiave `ui.tema`) se loggato, altrimenti da `GigaTheme.get()` (localStorage). Applica con `GigaTheme.set(tema)`.
- **Al cambio**: `GigaTheme.set(tema)` + `PrefSvc.SetAsync(operatoreId, "ui.tema", tema)` se loggato.
- Inietta `ICurrentOperatore Op` per verificare `Op.OperatoreId > 0`.

### `RedirectToLogin.razor`

```razor
@inject NavigationManager Nav
@code {
    protected override void OnInitialized()
        => Nav.NavigateTo("/accesso", forceLoad: true);
}
```

`forceLoad: true` — full page reload, necessario perché il cookie di sessione è gestito da ASP.NET Core, non da Blazor.

### `ComuneAutocomplete.razor`

Componente a doppia modalità:

**Modalità full** (default, `SoloNome=false`):
- Parametri: `ComuneId` (int?), `ComuneIdChanged`, `Comune` (string?), `ComuneChanged`, `Prov` (string?), `ProvChanged`, `Cap` (string?), `CapChanged`.
- Selezione: popola tutti e 4 i campi. `_inputTesto = c.NomeCompleto` ("Catania (CT)").
- Clear button (×): resetta tutti i campi a null.
- Input con `cmn-selected` class (bordo accent) quando `ComuneId.HasValue`.

**Modalità SoloNome** (`SoloNome=true`):
- Parametri: `Valore` (string?), `ValoreChanged`.
- Selezione: `_inputTesto = c.Nome` ("Catania", non "Catania (CT)"). Non tocca FK/Prov/CAP.
- Testo libero sempre salvato (ogni battitura → `ValoreChanged`). Consente nomi stranieri ("Zurigo").
- Nessun clear button.

**Ricerca**: `GeoSvc.SearchComuniAsync` → `GEO.sp_Comuni_Search`, `silent:true`, debounce 250ms, `CancellationToken`.

**Anti-blur**: `@onmousedown:preventDefault="true"` su ogni `<li>` — impedisce il `blur` sull'input prima che il click venga registrato, evitando la chiusura prematura del dropdown.

**Sentinelle round-trip**: `_syncedComuneId = -1` (sentinel iniziale) e `_syncedValore = null`. `OnParametersSet` aggiorna `_inputTesto` solo quando il valore esterno cambia davvero (distingue caricamento DB da feedback del proprio `InvokeAsync`).

**CSS** (`ComuneAutocomplete.razor.css`): dropdown `position:absolute`, `z-index:1000`, `max-height:14rem`, scroll interno. Voce lista: nome (flex:1 bold) + sigla provincia (right, monospace-like) + CAP (nascosto in SoloNome).

### `ReconnectModal.razor`

Dialogo nativo Blazor (`<dialog id="components-reconnect-modal">`). Gestito da JS Blazor (`ReconnectModal.razor.js`). Mostra stati: rejoining / repeated attempt / failed / paused / resume failed. Pulsanti Retry e Resume. Testi in inglese (template Blazor, non localizzato).

---

## 9. Design system e stile — `wwwroot/app.css`

### Palettes (6 temi)

| Nome | `--bg` | `--accent` | Sidebar |
|---|---|---|---|
| `avorio` (default) | `#FAF9F6` | `#BA7517` (oro) | `#16242E` (petrolio scuro) |
| `notte` | `#16242E` | `#EF9F27` (arancio) | `#0F1922` |
| `ambra` | `#FBF2E3` | `#BA7517` | `#4A2F0A` |
| `mare` | `#EAF1FB` | `#185FA5` (blu) | `#0C2C4A` |
| `foresta` | `#EEF4E6` | `#3B6D11` (verde) | `#1F3B0A` |
| `ardesia` | `#ECEFF1` | `#527084` (grigio-blue) | `#263238` |

### Token CSS per componente

| Token | Uso |
|---|---|
| `--bg` | Background pagina |
| `--surface` | Card, input, dropdown |
| `--surface-hover` | Hover riga tabella, card-header |
| `--text` | Testo principale |
| `--text-soft` | Label, placeholder, breadcrumb |
| `--border` | Bordi input, tabella, card |
| `--accent` | Primary button, link attivo, focus ring |
| `--accent-text` | Testo su sfondo accent |
| `--accent-soft` / `--accent-soft-text` | Badge/highlight soft |
| `--success-bg` / `--success-text` | Stato ok, badge attivo |
| `--danger-bg` / `--danger-text` | Stato errore, badge inattivo |
| `--warning-bg` / `--warning-text` | `#blazor-error-ui` |
| `--sidebar-bg` | Sfondo sidebar |
| `--sidebar-text` | Testo voci non attive |
| `--sidebar-active-bg` / `--sidebar-active-text` | Voce corrente |

### Overrides Bootstrap

Regole prefissate `[data-theme]` per vincere la specificità di Bootstrap senza `!important`:
- `.form-control`, `.form-select`, `textarea` → colori da token.
- `.btn-primary` → `--accent` / `--accent-text`.
- `.btn-outline-primary` → bordo + testo `--accent`.
- `.btn-outline-secondary` → `--text-soft` / `--border`.
- `.table`, `.table-hover` → `--text`, `--border`, `--surface-hover`.
- `.card`, `.card-header`, `.card-footer` → token surface/border.
- Tema `notte`: `option` in select → colori scuri; `.btn-close` invertito.

### Classi utility del DS

| Classe | Uso |
|---|---|
| `.thead-ds` | Intestazione tabelle (surface-hover + text-soft) |
| `.row-inactive` | Riga anagrafica inattiva (text-soft) |
| `.badge-attivo` | Badge verde chiaro (`--success-*`) |
| `.badge-inattivo` | Badge grigio (`--border` / `--text-soft`) |
| `.alert-ds-danger/success/warning` | Alert con colori token (accoppiato a `.alert` Bootstrap) |
| `.btn-ds-danger` | Pulsante contornato danger (es. Disattiva) |
| `.btn-ds-success` | Pulsante contornato success (es. Riattiva) |

---

## 10. Theme JS — `wwwroot/js/theme.js`

```js
window.GigaTheme = {
    get: () => localStorage.getItem('giga-theme') || 'avorio',
    set: (name) => {
        localStorage.setItem('giga-theme', name);
        document.documentElement.setAttribute('data-theme', name);
    }
};

window.GigaUtils = {
    submitForm:   (id) => document.getElementById(id)?.submit(),
    focusElement: (id) => document.getElementById(id)?.focus()
};
```

- `GigaTheme.get()` — letto da `ThemeSwitcher` via `IJSRuntime` al primo render.
- `GigaTheme.set(name)` — chiamato da `ThemeSwitcher.ApplicaAsync` e dallo stesso `get` per sincronizzare.
- `GigaUtils.submitForm` — usato da `Accesso.razor` per il POST OTP (il form HTML va fuori da Blazor verso `/accesso/conferma`).
- `GigaUtils.focusElement` — utility generica, disponibile per qualsiasi componente.

---

## 11. `_Imports.razor`

```razor
@using System.Net.Http
@using System.Net.Http.Json
@using Microsoft.AspNetCore.Components.Forms
@using Microsoft.AspNetCore.Components.Routing
@using Microsoft.AspNetCore.Components.Web
@using static Microsoft.AspNetCore.Components.Web.RenderMode
@using Microsoft.AspNetCore.Components.Web.Virtualization
@using Microsoft.JSInterop
@using GigaCommesse.Web
@using GigaCommesse.Web.Components
@using GigaCommesse.Web.Components.Layout
@using GigaCommesse.Web.Components.Shared
@using GigaCommesse.Domain
@using GigaCommesse.Domain.Dtos
@using GigaCommesse.Domain.Exceptions
@using GigaCommesse.Services
@using Microsoft.AspNetCore.Authorization
@using Microsoft.AspNetCore.Components.Authorization
```

`RenderMode` importato come `static` → uso diretto di `InteractiveServer` nelle direttive `@rendermode`.

---

## 12. CLAUDE.md (contenuto al 2026-06-21)

```markdown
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

1. **DISCOVERY PRIMA, CODICE POI.**
2. **MAI HARDCODED.**
3. **NIENTE ENTITY FRAMEWORK.**
4. **ENFORCEMENT LATO SERVER.**
5. **ACCOUNT ≠ ANAGRAFICA.**
6. **AI ASSISTITA, NON ORACOLO.**
7. **DATO CORRENTE SI PUNTA, DOCUMENTO EMESSO SI CONGELA.**
8. **SEGRETI FUORI DAL DB O CIFRATI.**

## Pattern stored procedure (AtomSoft)
`SET NOCOUNT ON`, `TRY/CATCH`, contract `SELECT @Status AS Status, @MsgOut AS Messaggio [, @Id]`,
`@OperatoreId INT` per l'audit, logging via `sp_LogAudit` / `sp_LogErrore`, soft-delete via `_SetAttivo`.

## Cartelle
- `src/` — soluzione .NET
- `sql/` — script numerati del DB
- `discovery/` — snapshot datati dello schema reale
- `docs/` — documentazione `.md` numerata
```

*(Testo integrale: vedi `CLAUDE.md` in root del repository.)*

---

## 13. Stato del NavMenu — gap rilevato

Il menu è **hardcoded**. Implicazioni:
- Aggiungere una sezione (es. Commesse, Vendita, Impostazioni) richiede modifica manuale di `NavMenu.razor`.
- Non c'è visibilità condizionata per ruolo: tutti gli utenti autenticati vedono le stesse voci.
- In `Program.cs` sono definite policy claims-based (`perm` = `area:R|W`) e `ICurrentOperatore` espone `PuoLeggere`/`PuoScrivere`, ma il menu non le consulta ancora.

**Strade percorribili** (non implementate): generare le voci da un servizio che legge i permessi dell'operatore corrente, o mantenere il markup ma avvolgere ogni `nav-item` in un controllo `@if (Op.PuoLeggere("area"))`.

---

*Fine discovery. Nessun file modificato durante questa sessione.*
