# Voortgangsdocumentatie — MCA MISTIC (`MCA_HOROSCOPE_CS` & `LCM_MISTIC`)

---

## 2026-12-10 / 2026-12-11

### 1. Proxmox Astrology LLM & Serverherstel
- LXC `103` (`llm-astrology`, Ubuntu 24.04) op `192.168.4.40` ingericht met `ollama/ollama:rocm` (`qwen2.5:14b`, `7b`, `3b`) en Open WebUI (`:3000`).
- IIS-deployprobleem op `win2022` (`MCA-ASTRO.Cabolet.net`) opgelost door `MCA_Shared` als host-publish inclusief `MCA_HOROSCOPE_CS`, `MCA_KABALL_CS` en `wwwroot` (CSS/JS/SVG) naar `D:\PUBLISH\MISTIC_SHARED` te bundelen.

### 2. Radix, BirthDateTime, Stadszoeker & Planeten-fixes (`MCA_HOROSCOPE_CS` & SQL)
- Nieuwe stored procedure `[HOR].[prc_CBD_CalcBirthDateTime]` (`GET_TIMEZONE`, `GET_GMT`, `GET_EFFECTIVE_DATE`) gebouwd en kolom `URD_EffectiveDate` toegevoegd aan `[HOR].[tbl_HOR_URD_UserRadixData]`.
- `Calculate.cshtml(.cs)` voorzien van `[ResponseCache(NoStore=true)]`, correcte `-12..+12` tijdzone-validatie, en Excel-achtige sorteerbare/filterbare `#citySearchModal`.
- `[HOR].[prc_GetCityTimeDetails]` (`GET_CITY_LIST`) uitgebreid met `TOP 200` en `LIKE '%' + @vCleanCity + '%'`.
- `[HOR].[prc_HOR_GetHoroscopePlanets]` voorzien van `ASI_SVG_XML` voor `GET_SAVED_PLANETS`.
- `RadixService.cs` gecorrigeerd (zodiac SVG i.p.v. `"test"`).
- Nederlandse huisnamen in `[HOR].[tbl_APN_PlanetNames]` gecorrigeerd (`2de Huis`, `3de Huis`, etc.) via `FIX_APN_Dutch_HouseNames.sql`.

### 3. Nieuwe SVG Horoscoop Chart (`Chart_v5`)
- Pure SVG-chart gebouwd in `Chart_v5.cshtml` & `Chart_Wrapper.cshtml` met 30° gelijke huizen, buitenste cusp-labels, element-kleuring op exacte tekengrenzen, DB-gevalideerde aspecten (`UHA_IsValidAspect = 1`), highlight-toggles, `👁️ Lijnen` toggle en inline 8-aspect filter.

### 4. Volledige LCM-migratie (`LCM_MISTIC` & `MCA_HOROSCOPE_CS`)
- Structuur van `LCM_HA_Admintools` overgezet naar `LCM_MISTIC` (`MIGRATE_LCM_MISTIC_From_HA.sql`).
- Projecten (`1=Horoscope`, `2=Kaballa`, `3=iChing`, `4=Tarot`) en Horoscope Forms geregistreerd.
- `MCA_Shared.Services.LcmService` gebouwd met Fail Fast `GetLabel` en uniforme taalresolutie via **één enkele cookie** (`MCA_Language`) in `LcmService.ResolveLanguageId(HttpContext)` (oude `SelectedLanguage` conflicten verwijderd uit `Program.cs`, `LanguageController.cs`, `SetLanguage.cshtml.cs`, `LanguageMiddlewareExtensions.cs`, `FlagSelectorViewComponent.cs` en `FlagSelector\Default.cshtml`).
- Alle bestaande Horoscope Forms omgezet naar LCM (EN/NL/FR/DE):
  - Form `1` + `1002` (`Calculate` & `CitySearchPopup`) — Cards `1..4`
  - Form `1001` (`RadixResult`) — Cards `5..7`
  - Form `2` (`Planets`) — Cards `8..10`
  - Form `3` (`Aspects`) — Cards `11..13`
  - Form `4` (`Aspect Matrix` + dynamische legenda uit `tbl_HOR_UAT_UserAspectType`) — Cards `14..16`
  - Forms `5` / `5001` / `5002` (`Chart_Wrapper`, `Chart_v5`, `ChartAspectsPopup`) — Cards `17..20`
  - Form `7` (`Calendar` / `ProgressionCalculator`) — Card `21`

### 5. Productie-deploy & HTTPS SSL (`https://mca-astro.cabolet.net`)
- `Release`-publish succesvol uitgevoerd naar `D:\PUBLISH\MISTIC_SHARED` en uitgerold naar `win2022` (`W:\WEB\WWWROOT\MCA-ASTRO`).
- SSL-certificaat aangevraagd en gekoppeld op IIS site `15` (`https *:443:MCA-ASTRO.Cabolet.net`, SNI) via `win-acme` (`C:\Tools\win-acme\wacs.exe`, ZeroSSL ACME) met automatische verlenging (`win-acme renew`, volgende vernieuwing na `2027-02-04`).


---

## 2026-12-13

### 1. Klassieke Astrologie LLM (`mca-astro`) & SQL Opslag (Form 6)
- Eigen Ollama-model `mca-astro` ingericht op `192.168.4.40:11434` (`temperature: 0.2`, strikte `OUTPUT_LANGUAGE`).
- `OllamaService.cs` (`MCA_Shared`) en `HoroscopeAnalysisContextService.cs` (`MCA_HOROSCOPE_CS`) gebouwd om deterministische radix-, heerser-, waardigheids- en aspectfeiten aan het model mee te geven.
- Versiebeheer en opslag ingericht via `[HOR].[tbl_CAR_ChartAnalyseResults]` en `[HOR].[prc_HOR_CAR_ChartAnalyseResults]` (`SAVE_ANALYSIS`, `GET_LATEST`, `GET_VERSIONS`, `GET_BY_ID`), plus LCM Cards `22..23` in `LCM_MISTIC`.

### 2. Compacte Popups & `MCA_ASTRO_Desktop` (WebView2)
- `Chart_Wrapper.cshtml`, `Chart_v5.cshtml`, `AspectMatrix.cshtml` en `Horoscope.cshtml` uitgebreid met `?popup=1` modus, automatische vensterschaling bij zoom, losse child-popups (Aspects & Planets/Houses met auto-close) en Browser Link `\x3C/body>`-fix.
- Nieuw .NET 10 WinForms WebView2-project `MCA_ASTRO_Desktop` aangemaakt om `MCA-ASTRO` en alle popups als echte Windows-vensters zonder adresbalk/browserframes te draaien (`https://localhost:59850` met automatische fallback naar `https://mca-astro.cabolet.net`).

### 3. Productie-deploy
- `Release`-publish naar `D:\PUBLISH\MISTIC_SHARED` en uitrol naar `win2022` (`W:\WEB\WWWROOT\MCA-ASTRO` / `https://mca-astro.cabolet.net`) succesvol afgerond.

### 4. Aspects, Planets/Houses & Help Popups (`tbl_HLP_Helptext`)
- Planeet-naar-huis aspecten (`APN 101..112` met **`ASC`** voor huis 1 en **`MC`** voor huis 10) toegevoegd aan `Chart_v5.cshtml(.cs)` en de Aspects-popup in `Chart_Wrapper.cshtml`, inclusief een **`H Lijnen`**-togglebutton.
- Excel-achtige kolomsortering (`↕`/`▲`/`▼`), **`Alles / Wis`**-knop en **`Objecten`** (`Pl.1`) bulk-selectie toegevoegd aan de Aspects-popup.
- Planets/Houses-popup voorzien van checkboxes om planeten of fictieve punten (zoals Chiron, Maansknopen, Gelukspunt) hard uit te sluiten van alle aspectlijnen.
- `[LCM_MISTIC].[dbo].[tbl_HLP_Helptext]` gevuld met Engelstalige helpteksten voor Forms `4`, `5`, `1002`, `5002` en `5003` (`SEED_LCM_HLP_Popups.sql`), ontsloten via `LcmService.GetHelpTextAsync`, `/api/lcm/help` en `lcm-help.js` (opent als losse Help-popup naast elk scherm).
- Nieuwe Release-bundel klaargezet op `\\win2022\MCA-DEPLOY\MCA-ASTRO\bundle` voor `Deploy-MCA-ASTRO.ps1`.

---

## 2026-12-24

### 1. Bi-Wheel (Geboorte + Progressie) & Exacte Dagberekening
- `ProgressionBirthPopup` uitgebreid met een toggle tussen **Jaar (1 jan – 31 dec)** en **Verjaardag – Verjaardag**, en live klikbare aspectrijen via `BroadcastChannel('mca-chart-biwheel')`.
- `Chart_v5` uitgebreid tot **Bi-Wheel** met dikke buitenring voor progressieve huizen (`P-ASC`, `P-MC`, `P2..P12`), progressieve planeten en on-the-fly dagberekening (`OnGetProgressionSnapshotAsync`) inclusief 3-punts kwadratische Swiss Ephemeris-iteratie in `ProgressionAspectService`.
- `Chart_Wrapper` uitgebreid met een progressie-dropdown en een live tabel van alle actuele progressieve planeten en huizen op de gekozen aspectdatum.

### 2. Versiebeheer in Footer & Deploy (`v01.01.005`)
- `build_version.txt` en MSBuild-target `IncrementBuildVersion` (`MCA_Shared.csproj`) ingericht zodat het versienummer + buildtijd (`vXX.YY.ZZZ (dd-MM-yyyy HH:mm:ss)`) altijd zichtbaar is in `_Global_Layout.cshtml`.
- Release-publish (`v01.01.005`) uitgevoerd naar `D:\PUBLISH\MISTIC_SHARED` en klaargezet op `\\win2022\MCA-DEPLOY\MCA-ASTRO\bundle` voor `Deploy-MCA-ASTRO.ps1`.

### 3. Bi-Wheel, Exact-Date Progressions & Progress Chart Deploy (`v01.01.026`)
- Bi-Wheel (`Chart_v5.cshtml`, `Chart_Wrapper.cshtml`), `1-1 + G` / `1-1` / `G` toggles, `Jan–Dec` / `Bday–Bday` toggles, `P<H> / B<H>` huizennotatie, exacte 3-punts kwadratische Swiss Ephemeris aspectdatums (`ProgressionAspectService.cs`), standalone `Progress Chart` (`Horoscope.cshtml`), verstelbaar aspectenpaneel (`#cwLeftResizer`) en LCM seeds `48..54` (`LCM_MISTIC`) afgerond.
- Release-publish (`v01.01.026`) uitgevoerd naar `D:\PUBLISH\MISTIC_SHARED` en gespiegeld naar `\\win2022\MCA-DEPLOY\MCA-ASTRO\bundle` voor `Deploy-MCA-ASTRO.ps1`.

### 4. MX-Astro Browser WebSocket Bridge (`v01.01.028` / `v01.01.030`)
- `mx_astro_bridge.js` toegevoegd aan `MCA_Shared\wwwroot\js` en gekoppeld in `_Global_Layout.cshtml` voor 2-weg navigatie en directe `Chart` / `Progressions` / `Progress Chart`-acties vanuit de Logitech MX Creative Keypad plugin (`MX-Astro`).
- Release-publish (`v01.01.030`) uitgevoerd naar `D:\PUBLISH\MISTIC_SHARED` en gespiegeld naar `\\win2022\MCA-DEPLOY\MCA-ASTRO\bundle`.

### 5. Default Open Chart Panels, SQL `URD_IsSelected` & Multi-Year Exact Dates (`v01.01.043`)
- `Chart_Wrapper.cshtml`: linker aspectenpaneel en rechter Huizen/Planeten-paneel staan voortaan altijd direct open bij zowel Chart als Progress Chart (en halen zonder dubbele rijen voor alle geselecteerde progressiejaren `0` en `-1` de exacte datums op).
- `SQL\FIX_UQ_HOR_URD_FilterBirthRadix.sql`: `UQ_HOR_URD_User_BirthDate_Location` gefilterd op `URD_HTY_Number = 1`, zodat progressiejaren met dezelfde berekende datum (zoals 2026 `0` en 2027 `-1`) probleemloos opgeslagen kunnen worden.
- `SQL\ADD_URD_IsSelected_Progression.sql` & `Horoscope.cshtml.cs`: geselecteerde progressiejaren worden opgeslagen in SQL Server (`URD_IsSelected`) i.p.v. in een browser-cookie.
- Release-publish (`v01.01.043`) uitgevoerd naar `D:\PUBLISH\MISTIC_SHARED` en gespiegeld naar `\\win2022\MCA-DEPLOY\MCA-ASTRO\bundle`.

### 6. MX Dialpad Zoom, Chart Type Badges & Pastel Backgrounds (`v01.01.063`)
- `CREATESCRIPT\SEED_LCM_FRM5_CRD17_ChartTypeBadges.sql`: LCM labels `35` (`Birth-Progression`) en `36` (`Progression Day`) geregistreerd voor EN/NL/FR/DE.
- `Chart_Wrapper.cshtml` & `Chart_v5.cshtml`: opvallende type-badges (`Birth-Progression` wit op blauw / `Progression Day` geel op donkerblauw), zachte pastelgele/pastelblauwe achtergronden, en popup-integratie met `mx_astro_bridge.js` (`zoomReady`, `activeTab`, `closeAllPopups`).
- Release-publish (`v01.01.063`) uitgevoerd naar `D:\PUBLISH\MISTIC_SHARED` en gespiegeld naar `\\win2022\MCA-DEPLOY\MCA-ASTRO\bundle`.
