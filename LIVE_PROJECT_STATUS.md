# LIVE PROJECT STATUS — MCA MISTIC (`MCA_HOROSCOPE_CS` / `MCA_Shared`)

**Laatste update:** 2026-12-30 17:56 (v01.01.200)
**Actieve branch / repositories:**
- Web/C#: `D:\GIT\GIT-PROJECTS\WEB\WWWROOT`
- SQL: `D:\GIT\MISTIC_SQL` (`LCM_MISTIC`, `MCA_HOROSCOPE_CS`)

---

## 1. Huidige Functionele Status (Live & Lokaal)

- **Productie / IIS (`win2022`):**
  - URL: **`https://mca-astro.cabolet.net`** (HTTP → HTTPS redirect actief via `UseHttpsRedirection`).
  - IIS Site: `MCA-ASTRO.Cabolet.net` (ID `15`, `W:\WEB\WWWROOT\MCA-ASTRO`).
  - SSL-certificaat: Geïnstalleerd via `win-acme` (`C:\Tools\win-acme\wacs.exe`, ZeroSSL ACME, Scheduled Task `win-acme renew`, volgende vernieuwing na `2027-02-04`).
  - Publish-bundel: `D:\PUBLISH\MISTIC_SHARED` (`MCA_Shared.dll`, `MCA_HOROSCOPE_CS.dll`, `MCA_KABALL_CS.dll`, `web.config` en volledige `wwwroot`).

- **Horoscope Module (`MCA_HOROSCOPE_CS`) — Bugfixes & Features:**
  - `URD_EffectiveDate` toegevoegd en geïntegreerd via `[HOR].[prc_CBD_CalcBirthDateTime]` (`GET_TIMEZONE`, `GET_GMT`, `GET_EFFECTIVE_DATE`).
  - Stadszoekfunctie uitgebreid met sorteerbare/filterbare popup (`#citySearchModal`) en `LIKE '%...%'` zoekresultaten (`TOP 200`).
  - `Chart_v5` gebouwd in pure responsieve SVG met 30° gelijke huizen, buitenste cusp-labels, element-kleuring op werkelijke tekengrenzen, DB-gevalideerde aspecten (`UHA_IsValidAspect = 1`), highlight-toggles (planeten/huizen/aspecten), `👁️ Lijnen` toggle en inline 8-aspect filter.
  - Nederlandse huisnamen gecorrigeerd in `[HOR].[tbl_APN_PlanetNames]` (`2de Huis`, `3de Huis`, etc., met behoud van Ascendant/Imum Coeli/Descendant/Medium Coeli).

- **LCM Standaard (`LCM_MISTIC`) — Meertaligheid (EN / NL / FR / DE):**
  - Structuur gemigreerd naar `LCM_MISTIC` (`PRJ_ID = 1`: Horoscope, `2`: Kaballa, `3`: iChing, `4`: Tarot).
  - Centrale `MCA_Shared.Services.LcmService` met Fail Fast `GetLabel` en uniforme taalresolutie via één enkele cookie (`MCA_Language`) in `LcmService.ResolveLanguageId(HttpContext)`.
  - Volledig omgezet naar LCM:
    - Form `1` (`Radix` / `Calculate`) + Subform `1002` (`CitySearchPopup`)
    - Form `1001` (`RadixResult`)
    - Form `2` (`Planets`)
    - Form `3` (`Aspects`)
    - Form `4` (`Aspect Matrix`, inclusief dynamische legenda uit `tbl_HOR_UAT_UserAspectType`)
    - Forms `5` / `5001` / `5002` (`Chart_Wrapper`, `Chart_v5`, `ChartAspectsPopup`)
    - Form `6` (`Horoscope` — Klassieke Astrologie LLM Analyse + versiebeheer) — Cards `22..23`
    - Form `7` (`Calendar` / `ProgressionCalculator`)

- **Klassieke Astrologie LLM (`mca-astro` op `192.168.4.40:11434`) & Desktop Wrapper:**
  - `OllamaService.cs` (`MCA_Shared`) en `HoroscopeAnalysisContextService.cs` (`MCA_HOROSCOPE_CS`) gekoppeld aan het eigen Ollama-model `mca-astro` (`temperature: 0.2`, strikte `OUTPUT_LANGUAGE`).
  - Versiebeheer en SQL-opslag via `[HOR].[tbl_CAR_ChartAnalyseResults]` en `[HOR].[prc_HOR_CAR_ChartAnalyseResults]`.
  - Compacte popups (`?popup=1`) voor `Chart_Wrapper` (met losse `Aspects` en `Planets/Houses` child-popups + auto-close), `Chart_v5` en `AspectMatrix` (tweerichtings zoom/scroll).
  - Aspects-popup uitgebreid met planeet-naar-huis aspecten (`ASC`, `MC`, `H2..H12`), Excel-achtige kolomsortering (`↕`/`▲`/`▼`), `Alles / Wis` en `Objecten` (`Pl.1`) bulk-selectie, en een `H Lijnen`-toggle in de Chart-header.
  - Planets/Houses-popup uitgebreid met aspect-zichtbaarheid checkboxes (harde override voor fictieve punten en planeten op alle aspectlijnen).
  - Alle popups (`Chart`, `Aspects`, `Planets/Houses`, `Aspect Matrix`, `City Search`) voorzien van een **`?`** Help-knop die een losse Help-popup opent vanuit `[LCM_MISTIC].[dbo].[tbl_HLP_Helptext]` (`LcmService.GetHelpTextAsync` + `/api/lcm/help`).
  - Nieuw project `MCA_ASTRO_Desktop` (.NET 10 WinForms + `Microsoft.Web.WebView2`): opent `https://localhost:59850` (met automatische fallback naar `https://mca-astro.cabolet.net`) zonder browserframes of adresbalk.

- **Lokale Astrology LLM Server (Proxmox):**
  - LXC `103` (`llm-astrology`, Ubuntu 24.04) op `192.168.4.40`: Docker met `ollama/ollama:rocm` (poort `11434`, modellen `qwen2.5:14b`, `7b`, `3b`) en Open WebUI (poort `3000`).

---

## 2. Waar we gebleven zijn

- **Alle recente `Calculate` & `Chart` verbeteringen lokaal gebouwd en getest:**
  - `Calculate.cshtml` / `.cs`: volledige decimale precisie uit City Search (`.toFixed(6)` / `.toFixed(8)` + DMS-omrekening), regex-fix in `parseDMSAndFillFields`, en bij opslaan/calculeren eerst opschonen + opnieuw berekenen van huizen (`tbl_HOR_UHR_UserHoroscopeRadix`), planeten (`tbl_HOR_UHP_UserHoroscopePlanets`), aspecten (`tbl_HOR_UHA_UserHoroscopeAspects`) en verouderde analyses (`tbl_CAR_ChartAnalyseResults`).
  - `[HOR].[prc_HOR_RadixData]`: `urd.URD_BirthCity = @URD_BirthCity` toegevoegd aan het `UPDATE`-statement (`CREATESCRIPT\FIX_prc_HOR_RadixData_BirthCity.sql`).
  - `Chart_v5.cshtml` & `Chart_Wrapper.cshtml(.cs)`: titelregel boven de radix verwijderd, SVG `viewBox` verruimd naar `15 45 930 870` voor volledige `ASC`/`DSC` graden, inklapbare **Birth Data** kaart (`#cwRadixCard`, ook in `popup=1` standaard ingeklapt) met live update bij wisselen van radix, `DD:MM:SS` coördinaten, aparte `GMT` (`hh:mm:ss`) regel, numerieke `Summertime`/`Zomertijd` (`0`/`1`) en `House System` (`Placidus`/`Koch`) via LCM (`SEED_LCM_FRM5_RadixInfo_GMT.sql`, `UPDATE_LCM_FRM5_RadixInfo_Summertime.sql`, `SEED_LCM_FRM5_RadixInfo_HouseSystem.sql`), en schakelbare wielmodus (`30° Huizen` ↔ `30° Dierenriem`) opgeslagen per radix in `URD_WheelMode` met meertalige definities in `[HOR].[tbl_WTY_WheelType]` (`CREATE_tbl_WTY_WheelType.sql`, `ADD_URD_WheelMode.sql`, `SEED_LCM_FRM5_WheelMode.sql`, gesynchroniseerd naar `D:\GIT\MISTIC_SQL`).

  - `Planets.cshtml(.cs)`, `Aspects.cshtml(.cs)` & `AspectMatrix.cshtml`: omgezet naar dezelfde vaste 2-regelige layout als `Calculate.cshtml` (gecentreerde blauwe `.content-title`, naam-badge, compacte dropdown en actieknoppen; aparte scrollbare viewport; oude info-boxen en overbodige "loaded"-melding verwijderd).
  - `Planets.cshtml` & `Aspects.cshtml`: alle kolommen sorteerbaar gemaakt (incl. numerieke sortering van huizen `101..112`, DMS-posities en tekens `1..12`), bold SVG-iconen zonder losse tekstnamen, en dubbele sticky tabelkop (`position: sticky` op `<th>` zonder `overflow-x: hidden`).
  - Huis-naar-huis aspecten (`>= 101` onderling) expliciet uitgesloten in `Aspects.cshtml.cs`, `AspectMatrix.cshtml.cs`, `Chart_Wrapper.cshtml` en `Chart_v5.cshtml`.
  - Release-bundel gepubliceerd naar `D:\PUBLISH\MISTIC_SHARED` en gestaged op `\\win2022\MCA-DEPLOY\MCA-ASTRO\bundle` voor uitrol met `Deploy-MCA-ASTRO.ps1`.

- **iChing Module (`MCA_ICHING_CS`) — `Consultation` & `QuestionHistoryPopup` (v01.01.180):**
  - Nieuw project `MCA_ICHING_CS` toegevoegd aan `MCA-ASTRO.sln` en dynamisch geladen via `MCA_Shared.csproj` & `Program.cs` (`ICHING` connectionstring in `appsettings.json` & `ConnectionHelper.cs`).
  - `LN_iChing.cshtml` & `iChing.cshtml` omgezet naar `LCM_MISTIC` (`PRJ=3, FRM=301, CRD=301`) met 5 navigatieknoppen.
  - `Consultation.cshtml(.cs)` (`FRM=302, CRD=302/304`): 3-regelig vraag-invoerveld gekoppeld aan gebruiker (`GUD_ID`) en actieve radix (`URD_ID`), compacte icon-buttons (`Save` rood/groen, `New`, `Clear`), 5-regelige scrollbare `History`-tabel (klik = vraag laden + cast reset, dubbelklik/klokje = History Popup, prullenbakje / vergrendeld slotje).
  - 3 worp-modi (`All` met `Run`/`Reset`, `1-Line`, `Manual` met `6/7/8/9`) + `IChingCalculator.cs` (exacte 1–64 King Wen matrix & Toekomsthexagram) + opslag van worp & methode (`ALL`/`STEP`/`MANUAL`) in `[ICH].[tbl_ICH_IHS_UserHistory]` via `[ICH].[prc_ICH_ICQ_UserQuestions]`.
  - `QuestionHistoryPopup.cshtml(.cs)` (`FRM=303, CRD=303`): sorteerbare historietabel, `ICQ_KeepHistory` vergrendeling, delete per uitkomstregel, en database-SVG (`HTG_SVG` in `[ICH].[tbl_ICH_HTG_Hextagram]`) uitgelijnd naast de opgeschoonde trigram-regels + keuze uit de 3 basisversies (`Richard Wilhelm EN`, `Frank Cabolet 1e DE`, `Frank Cabolet 2e NL`).
  - Nieuwe Release-bundel (`v01.01.200`) gepubliceerd naar `D:\PUBLISH\MISTIC_SHARED` en gestaged op `\\win2022\MCA-DEPLOY\MCA-ASTRO\bundle` (inclusief `CopyChildProjectDLLsToPublish` in `MCA_Shared.csproj`).
  - **Homepage & Globale Layout (`v01.01.200`):**
    - `Homepage.cshtml(.cs)`: 5 compacte, klikbare eye-catcher tegels (Kaballa `MYSTIC`, gevulde Horoscoop-radix, random iChing DB-SVG, 3 random Kleine Arcana Tarotkaarten, full-width Bioritme) gecentreerd op de totale paginabreedte.
    - `_Global_Layout.cshtml` & `Global_Layout.css`: `TOP_NAV` (gecentreerd) en `FOOTER_NAV` (`#0b1e36`, 34px) over volle 100% breedte; rustige zakelijke achtergrond (`#f1f5f9`) voor header, left-nav en content; `HideLeftNav` ondersteuning (iChing opent direct `/ICHING/Consultation` zonder `LEFT_NAV`); automatische `LEFT_NAV` verbreding bij verticale scrollbar.
    - `QuestionHistoryPopup`: onthoudt positie via `MCA_IcqHistPos`-cookie (initieel gecentreerd, 3/4 schermhoogte), scrollable tekstvakken tot 5 mm boven onderrand, standaard `NL` geselecteerd (`NL` | `DE` | `Richard Wilhelm (Original EN)`), externe links (`Frank Cabolet`, `Richard Wilhelm`) openen nieuw venster, en 24 ontbrekende Richard Wilhelm hexagrammen aangevuld via `SEED_ICH_HXT_Wilhelm_Missing24.sql`.

---

## 3. Directe Volgende Stappen

1. **Productie-deploy afronden op `win2022` (`https://mca-astro.cabolet.net`):**
   - `Deploy-MCA-ASTRO.ps1` uitvoeren op `win2022` en controleren op `https://mca-astro.cabolet.net`.
2. **Database-opschoning (`tbl_HOR_URD_UserRadixData`):**
   - `URD_User` omzetten naar `URD_SAP_ID` (`GUD_ID` uit `[MCA_SHARED_CS].[SHA].[tbl_SHA_GUD_GlobalUserDB]`).
3. **Nog niet gebouwde Horoscope Form (optioneel later):**
   - Form `8` (`Timeconverter`).
4. **Overige MISTIC-projecten (optioneel later):**
   - `MCA_Kaballa_CS` (`PRJ_ID = 2`), `iChing` (`PRJ_ID = 3`), `Tarot` (`PRJ_ID = 4`) naar `LCM_MISTIC` overzetten.

---

## 4. Machine & Omgevingsinstellingen

- **Werkstation / Visual Studio:** Lokaal testen op `localhost` (Visual Studio), build met `-p:SolutionDir="D:\GIT\GIT-PROJECTS\WEB\WWWROOT\\"`.
- **SQL Server:** `win2022\SQL25` (databases `MCA_HOROSCOPE_CS`, `LCM_MISTIC`, `MCA_SHARED`, `sqlcmd` altijd met `-f 65001`).
- **Productieserver (`win2022`):** IIS site `MCA-ASTRO.Cabolet.net` (`W:\WEB\WWWROOT\MCA-ASTRO`), publish staging in `D:\PUBLISH\MISTIC_SHARED` en UNC staging op `\\win2022\MCA-DEPLOY\MCA-ASTRO` (`Deploy-MCA-ASTRO.ps1`).
- **LLM Server:** Proxmox LXC `103` (`192.168.4.40`, Ollama `11434`, Open WebUI `3000`).
