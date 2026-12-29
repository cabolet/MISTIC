# Overdrachtsdocument — MCA-Astro (MISTIC) & MCA-MX-LOGI Ecosysteem

**Datum:** 2026-12-29  
**Doel:** Directe context-overdracht voor een nieuwe chatsessie om naadloos verder te gaan met **MCA-Astro (`MISTIC`)** en de gekoppelde **Logitech MX Creative Console (`MX-Astro`)** integratie.

---

## 1. Actieve `AGENTS.md` & Verplichte Standaarden (Altijd eerst meenemen)

1. **Globale Werkinstructies (`user_global`):**
   - **Conversatie:** Altijd in het **Nederlands**.
   - **Code, SQL, identifiers, commando's & commits:** Altijd in het **Engels**.
   - **Vragen met meerdere punten (1, 2, 3):** Eerst ontleden, **uitsluitend Punt 1** aanpakken en pas na goedkeuring door Mike naar Punt 2.
   - **Lokaal testen first:** Mike test altijd eerst lokaal in Visual Studio (`localhost`). **Nooit** zomaar naar IIS/`win2022` deployen tenzij Mike expliciet zegt *"maak een deploy"*.
   - **Bestandscodering:** Alle `.sql`, `.cs`, `.cshtml`, `.json`, `.md`, `.ps1` bestanden opslaan als **UTF-8 met BOM**. In SQL niet-ASCII tekens via `NCHAR(...)` of HTML-entities; `sqlcmd` altijd met `-f 65001`.
   - **Versiebeheer & Git:** Elk project heeft `build_version.txt`; elke aangepaste code-/SQL-file krijgt `Version : XX.YY.ZZZ` in de header; elke Git commit gebruikt `vXX.YY.ZZZ - <korte omschrijving>`.

2. **LCM Standaard (`C:\Users\mike\.gemini\LCM_AGENTS.md`):**
   - **Nul hardcoded UI-teksten** in Razor/HTML/C#/JS.
   - **Eerst SQL migratie (`CREATESCRIPT\`)**, daarna pas UI-code schrijven (`PRJ` -> `FRM` -> `CRD` -> `TFL`).
   - Basistaal altijd **Engels (`LNG_ID = 1`)**, plus NL (`2`), FR (`3`), DE (`4`).
   - **Geen silent fallbacks** (Fail Fast bij ontbrekende labels).

3. **SQL & `MISTIC_SQL` Standaard:**
   - Alle SQL-scripts uitsluitend in `D:\GIT\GIT-PROJECTS\MISTIC_SQL\MCA_HOROSCOPE_SQL\` (`CREATESTRUCTURE\TAB`, `PRC`, `FUN`, `VIE` en `CREATESCRIPT\`).
   - In `CREATESTRUCTURE\`: exact de objectnaam als bestandsnaam, altijd `DROP` + `CREATE` + `PRINT`, nooit `CREATE OR ALTER`.

4. **Project-specifieke `AGENTS.md` bestanden:**
   - `MX-Astro`: `D:\GIT\GIT-PROJECTS\MX-LOGI\ASTRO\AGENTS.md`
   - `MCA-Dashboard`: `D:\GIT\GIT-PROJECTS\MCA-Dashboard\AGENTS.md`
   - `WEB\WWWROOT` Live Status: `D:\GIT\GIT-PROJECTS\WEB\WWWROOT\LIVE_PROJECT_STATUS.md`

---

## 2. Huidige Status per Project (Per 2026-12-29)

### A. MCA-Astro / MISTIC (`D:\GIT\GIT-PROJECTS\WEB\WWWROOT`)
- **Actuele versie:** `01.01.141` (`build_version.txt`)
- **Laatste Git commit (`master`):** `cba3dbd` — `v01.01.141 - Transits exact moments, Excel grid, Radix modern card layout & MX bridge`
- **Live URL:** `https://mca-astro.cabolet.net`
- **Recent gerealiseerd:**
  - **Transits (`Transits.cshtml(.cs)` & `TransitService.cs`):** exacte transit-momenten (±7 dagen rond gekozen datum), aspecten onderling + t.o.v. Birth/Progress, dynamische huisberekening op exact GMT/DST-moment van het aspect, SVG-planeteniconen, compacte Excel-grid met dubbele headers, verticale/horizontale resize, huis-aspecten toggle (blauw + bold).
  - **Radix (`Calculate.cshtml`):** gemoderniseerde `.admin-card` layout i.p.v. brede uitgerekte tabel.
  - **MX Bridge (`mx_astro_bridge.js`):** WebSocket-client op `ws://127.0.0.1:58765/ws` voor 2-weg sync met MX Creative Keypad (incl. focus-fix voor heropende chart/transit popups).
  - **Deploy staging:** Release-bundel staat op `\\win2022\MCA-DEPLOY\MCA-ASTRO\bundle`.

### B. MX-Astro / MCA-MX-LOGI Plugin (`D:\GIT\GIT-PROJECTS\MX-LOGI\ASTRO`)
- **Actuele versie:** `00.001.114` (`build_version.txt`)
- **Laatste Git commit (`main`):** `753f582` — `v00.001.114 - Generalize multi-app bridge and add MC-Invoice Page 8 commands`
- **Architectuur:**
  - `AstroBrowserBridge.cs`: gegeneraliseerde WebSocket-bridge (`ws://127.0.0.1:58765/ws`) met `NavigateAppAsync` voor meerdere webapps (`astro`, `dashboard`, `invoice`) zodat elke webapp in zijn eigen bestaande browsertabblad navigeert.
  - **Page 2 (`AstroKeypadSlotCommand`):** 9 dynamische slots (`pad1..3`, `slot4..9`) voor alle Astro submenu's (`Main`, `Horoscope`, `HoroscopeRadix`, `HoroscopeCharts`, `AdminTools`, `Ai`).
  - **MCA Dashboard (`DashboardCommands.cs`):** 9 acties met vector-tegeliconen.
  - **MCA Apps & Links (`AppLauncherCommands.cs`):** 8 Page 4 launchers (Instagram, Threads, TikTok, Outlook in Edge, Tailscale, Speedtest, Visual Studio laatste project uit `ApplicationPrivateSettings.xml`, WhatsApp).
  - **MC Invoice (`InvoiceCommands.cs`):** 4 Page 8 acties met vector-tegeliconen (`Dashboard`, `Customer`, `New Invoice`, `Bookkeeping`).
  - **Losse 256x256 PNG iconen:** `D:\GIT\GIT-PROJECTS\MX-LOGI\ASTRO\Icons\` (`NavHome`, `NavPage4..8`, `AmazonMusic`, `SnagitEditor`, `SnagitCapture`, etc.).

### C. MCA-Dashboard (`D:\GIT\GIT-PROJECTS\MCA-Dashboard`)
- **Actuele versie:** `01.01.020` (`build_version.txt`)
- **Laatste Git commit (`main`):** `2c96289` (`mx_dashboard_bridge.js` gefixt naar `ws://127.0.0.1:58765/ws`).
- **Deploy bundel:** `\\win2022\MCA-DEPLOY\mca-dashboard-unified.zip`.

### D. MC-Invoice (`D:\GIT\GIT-PROJECTS\MCA-Invoice\W3K_WEB_006`)
- **Bridge integratie:** `INCLUDES\mca_mx_logi_bridge.js` (`data-mx-app="invoice"`) toegevoegd aan de 4 Classic ASP pagina's (`v1_009_DAS_Dashboard.asp`, `V1_064_XXX_CustomerSelectGrid.asp`, `v1_023_CreateNewInvoice.asp`, `V1_076_JOE_JournalEntries.asp`).
- **Gestaged voor `win2022` IIS:** `\\win2022\DEPLOY\MCA-MX-LOGI\MC-Invoice\`.

### E. Logi Options+ Backup
- **Backup map:** `\\win2022\DEPLOY\MCA-MX-LOGI\Backup\LogiOptionsPlus_2026-12-29_013203\`
- **Restore handleiding:** `\\win2022\DEPLOY\MCA-MX-LOGI\Backup\RESTORE_LOGI_OPTIONS_PLUS.md`

---

## 3. Directe Vervolgstappen (Volgende Sessie)

1. **Verifiëren op `win2022` / Live omgevingen:**
   - Controleren of `www.mc-invoice.com` de 5 gestagede bestanden (`\\win2022\DEPLOY\MCA-MX-LOGI\MC-Invoice\`) in de IIS-root heeft staan en na `Ctrl+F5` alle 4 de knoppen op Page 8 in één tabblad openen.
   - Controleren of `MCA-Astro` (`https://mca-astro.cabolet.net`) en `MCA-Dashboard` (`https://mca-dashboard.cabolet.net`) up-to-date zijn met de laatste `win2022` deploys.
2. **Verder ontwikkelen aan MCA-Astro (`WEB\WWWROOT`):**
   - Lokaal testen in Visual Studio (`https://localhost:59850`) en eventuele openstaande punten uit `LIVE_PROJECT_STATUS.md` (zoals `URD_User` -> `URD_SAP_ID`, Form `8` Timeconverter, of verdere Transits/Charts verfijningen) oppakken.