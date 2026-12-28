# Procesbeschrijving: Locatie, Tijdzone (GMT-verschuiving), Zomertijd (DST) & Transits

**Project:** MCA-ASTRO (`MCA_HOROSCOPE_CS`)  
**Versie:** `01.01.064`  
**Datum:** 2026-12-27  

---

## 1. Doel

Bij zowel **Secundaire Progressies** (waarbij de eerste ~80–100 dagen na de geboorte via `1 dag = 1 jaar` de levensjaren weerspiegelen) als **Transits** (actuele planetaire standen op een verblijfslocatie) kan een persoon zich op een andere plaats bevinden dan de geboorteplaats.

Elke verplaatsing beïnvloedt:
1. **Latitude & Longitude:** bepalen de exacte ascendant (`ASC`), het Medium Coeli (`MC`) en de huizenindeling.
2. **Tijdzone (GMT-offset):** verschuift wanneer iemand naar een ander land/tijdzone reist.
3. **Zomertijd (DST):** wisselt per land én per datum (bijv. 28 maart 2020 in Syrië wel zomertijd, in Nederland nog niet; vanaf 29 maart 2020 in Nederland wel zomertijd).

Dit proces borgt dat **voor elke specifieke dag** altijd exact te achterhalen is welke locatie, GMT-verschuiving en DST-instelling zijn gebruikt.

---

## 2. Datamodel

### A. Verblijfslocaties per Birth Radix (`[HOR].[tbl_HOR_URL_UserRadixLocations]`)
Gekoppeld aan de geboortehoroscoop (`URL_Birth_URD_ID` → `[HOR].[tbl_HOR_URD_UserRadixData].[URD_ID]`):
- **Automatische startlocatie:** Bij het opslaan of wijzigen van een Birth Radix (`URD_HTY_Number = 1`) zorgt trigger `[HOR].[trg_HOR_URD_SyncBirthLocation]` er automatisch voor dat de geboorteplaats als startrecord (`URL_IsBirthLocation = 1`, `URL_ValidFromDate = geboortedatum + geboortetijd`) in deze tabel staat.
- **Reis-/verblijfshistorie:** Via `[HOR].[prc_HOR_URL_UserRadixLocations]` kunnen extra verblijfslocaties worden toegevoegd, gewijzigd, verwijderd of als standaard (`URL_IsDefault = 1`) ingesteld.
- **Belangrijke velden per locatie:**
  - `URL_WCC_ID`: koppeling naar de wereldstad voor historische tijdzone- en DST-regels.
  - `URL_Latitude_Decimal`, `URL_Longitude_Decimal`, `URL_Long_EW`: exacte coördinaten.
  - `URL_TimeZoneOffset`: standaard GMT-offset (fallback als DST-gegevens ontbreken).
  - `URL_UseDST` (`BIT`): geeft aan of voor deze locatie zomertijd wordt toegepast (`1` = automatisch bepalen op basis van datum & `WCC_ID`, `0` = geen zomertijd toepassen).
  - `URL_DSTOffset`: DST-verschuiving (standaard `1.00` uur).
  - `URL_ValidFromDate`: datum/tijd vanaf wanneer de persoon op deze locatie verblijft.

### B. Transit-metadata (`[HOR].[tbl_HOR_UTD_UserTransitData]`) & Aspecten (`[HOR].[tbl_HOR_UTA_UserTransitAspects]`)
- De Transit-radix zelf wordt opgeslagen als `URD_HTY_Number = 3` in `[HOR].[tbl_HOR_URD_UserRadixData]`, zodat alle bestaande planeet- (`UHP`), huis- (`UHR`), interne aspect- (`UHA`) en wiel-componenten (`Chart_v5`) direct herbruikbaar zijn.
- `[HOR].[tbl_HOR_UTD_UserTransitData]` bewaart de transit-specifieke context:
  - `UTD_Birth_URD_ID`, `UTD_Progress_URD_ID`, `UTD_URL_ID` (gekozen verblijfslocatie)
  - `UTD_TransitDateTime`, `UTD_EffectiveDate`, `UTD_GMTTime`
  - `UTD_TimeZoneOffset`, `UTD_IsDST`, `UTD_DSTOffset`, `UTD_DstWarning` (wordt `1` als geen DST-data beschikbaar was en alleen GMT is gebruikt).
- `[HOR].[tbl_HOR_UTA_UserTransitAspects]` slaat de berekende aspectsets op onder `UTA_CompareMode`:
  - `T_TRANSIT` (Transit ↔ Transit)
  - `T_PROG` (Transit ↔ Progress Year)
  - `T_BIRTH` (Transit ↔ Birth Radix)

---

## 3. Stap-voor-stap Berekeningsproces (Traceerbaar per Dag)

Voor **elke doeldatum** (een progressiedag binnen de eerste ~100 levensdagen óf een gekozen transitdatum):

1. **Locatie bepalen voor de doeldatum (`RESOLVE_FOR_DATE`):**
   - `[HOR].[prc_HOR_URL_UserRadixLocations]` met `@iMethod = 'RESOLVE_FOR_DATE'` en `@TargetDateTime` selecteert uit `tbl_HOR_URL_UserRadixLocations` de meest recente locatie waarvan `URL_ValidFromDate <= @TargetDateTime` (of een expliciet gekozen locatie `URL_ID`).
2. **Tijdzone & DST bepalen op die exacte datum (`GET_TIMEZONE`):**
   - Heeft de locatie een `URL_WCC_ID` en staat `URL_UseDST = 1`, dan wordt `[HOR].[prc_CBD_CalcBirthDateTime]` (`GET_TIMEZONE`) aangeroepen met `@BirthDate = Doeldatum`, `@BirthTime = Doeltijd`, `@WCC_ID = URL_WCC_ID`.
   - Hierdoor wordt voor **dát land op díe exacte kalenderdag** bepaald wat de geldende `TimeZoneOffset` is én of `IsDST` (`0` of `1`) + `DSTOffset` actief zijn.
   - *Voorbeeld Damascus → Nederland (maart 2020):*
     - **20 mrt 2020 (Damascus):** `ValidFromDate = 2020-03-20` → Syrië tijdzone, geen zomertijd (`IsDST = 0`).
     - **28 mrt 2020 (Damascus):** Syrië zomertijd actief (`IsDST = 1`), maar verhuizing naar NL op 28 mrt (`ValidFromDate = 2020-03-28`) schakelt over naar NL-locatie → NL heeft op 28 mrt nog géén zomertijd (`IsDST = 0`).
     - **29 mrt 2020 (Nederland):** NL schakelt over op zomertijd (`IsDST = 1`, `+1` uur).
   - **Geen DST-data beschikbaar** (bijv. handmatige locatie zonder `WCC_ID` of te vroege historische datum):
     - `IsDST = 0`, `DSTOffset = 0`, we rekenen uitsluitend met de `URL_TimeZoneOffset` (GMT) en markeren `DstWarning = 1` met een melding in de UI.
   - **Handmatig `URL_UseDST = 0`:** DST wordt bewust uitgeschakeld (`IsDST = 0`, `DSTOffset = 0`).
3. **GMT & EffectiveDate berekenen (`GET_GMT`):**
   - `[HOR].[prc_CBD_CalcBirthDateTime]` (`GET_GMT`) rekent de lokale tijd om naar `GMTTime` en `EffectiveDate` (rekening houdend met eventuele datumovergang over middernacht).
4. **Vastlegging bij de berekende Radix / Transit:**
   - Alle gebruikte waarden (`Latitude`, `Longitude`, `EffectiveDate`, `GMTTime`, `TimeZone`, `IsDST`, `DSTOffset`, `URL_ID`, `DstWarning`) worden opgeslagen in `tbl_HOR_URD_UserRadixData` (en voor Transits in `tbl_HOR_UTD_UserTransitData`).
   - Daardoor is achteraf altijd exact te controleren welke verblijfplaats, coördinaten, tijdzone en zomertijd voor een specifieke dag gebruikt zijn.
