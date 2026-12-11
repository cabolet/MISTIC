# LIVE PROJECT STATUS — MCA MISTIC (`MCA_HOROSCOPE_CS` / `MCA_Shared`)

**Laatste update:** 2026-12-11 02:40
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
    - Form `7` (`Calendar` / `ProgressionCalculator`)

- **Lokale Astrology LLM Server (Proxmox):**
  - LXC `103` (`llm-astrology`, Ubuntu 24.04) op `192.168.4.40`: Docker met `ollama/ollama:rocm` (poort `11434`, modellen `qwen2.5:14b`, `7b`, `3b`) en Open WebUI (poort `3000`).

---

## 2. Waar we gebleven zijn

- Alle bestaande `MCA_HOROSCOPE_CS` schermen zijn omgezet naar de LCM-standaard en lokaal én live op `https://mca-astro.cabolet.net` getest en werkend bevonden.
- Documentatie (`LIVE_PROJECT_STATUS.md`, `DOC\VOORTGANG_MISTIC.MD`) is bijgewerkt en klaar voor Git commit.

---

## 3. Directe Volgende Stappen

1. **Astrology LLM-koppeling (`OllamaService.cs`):**
   - Integratie bouwen tussen `MCA_HOROSCOPE_CS` en Ollama op `192.168.4.40:11434` voor horoscoopduiding op basis van opgeslagen radix-, planeet- en aspectdata.
2. **Nog niet gebouwde Horoscope Forms (optioneel later):**
   - Form `6` (`Horoscope`) en Form `8` (`Timeconverter`).
3. **Overige MISTIC-projecten (optioneel later):**
   - `MCA_Kaballa_CS` (`PRJ_ID = 2`), `iChing` (`PRJ_ID = 3`), `Tarot` (`PRJ_ID = 4`) naar `LCM_MISTIC` overzetten.

---

## 4. Machine & Omgevingsinstellingen

- **Werkstation / Visual Studio:** Lokaal testen op `localhost` (Visual Studio), build met `-p:SolutionDir="D:\GIT\GIT-PROJECTS\WEB\WWWROOT\\"`.
- **SQL Server:** `win2022\SQL25` (databases `MCA_HOROSCOPE_CS`, `LCM_MISTIC`, `MCA_SHARED`, `sqlcmd` altijd met `-f 65001`).
- **Productieserver (`win2022`):** IIS site `MCA-ASTRO.Cabolet.net` (`W:\WEB\WWWROOT\MCA-ASTRO`), publish staging in `D:\PUBLISH\MISTIC_SHARED`.
- **LLM Server:** Proxmox LXC `103` (`192.168.4.40`, Ollama `11434`, Open WebUI `3000`).
