# Voortgang & Bespreking — MCA_HOROSCOPE_CS (13–14 december 2026)

## 1. Overzicht van gerealiseerde functionaliteit

### 1.1 Radix-berekening & Gegevensopslag
- **Geboortestad (`URD_BirthCity`):** Stored procedure `HOR.prc_HOR_RadixData` bijgewerkt (`FIX_prc_HOR_RadixData_BirthCity.sql`) zodat `URD_BirthCity` correct wordt bijgewerkt bij een `UPDATE`.
- **Volledige herberekening bij opslaan:** In `Calculate.cshtml.cs` worden bij het opslaan/herberekenen van een radix verouderde `UHA`-, `UHP`-, `UHR`- en `CAR`-records opgeschoond en worden huizen, planeten en aspecten opnieuw berekend.

### 1.2 Chart (`Chart_Wrapper` & `Chart_v5`)
- **Birth Data weergave & inklapbaarheid:**
  - `LAT` en `LONG` worden weergegeven in `DD:MM:SS`-formaat.
  - `GMT` staat op een eigen regel in `hh:mm:ss`.
  - `Summertime` / `Zomertijd` (DST) wordt getoond als getal (`0` / `1`).
  - `House System` (Koch / Placidus) toegevoegd aan de Birth Data kaart.
  - `#cwRadixCard` is inklapbaar gemaakt naar links in zowel de normale `Chart_Wrapper` als de popup-modus.
- **Radix SVG-layout (`Chart_v5.cshtml`):**
  - Bovenste titelregel verwijderd zodat de radix hoger op het scherm staat.
  - SVG `viewBox` verruimd naar `15 45 930 870` zodat graden rondom de Ascendant (`ASC`) niet worden afgesneden.
- **Wheel Mode (`30° Huizen` ↔ `30° Dierenriem`):**
  - Nieuwe tabel `[HOR].[tbl_WTY_WheelType]` en kolom `URD_WheelMode` toegevoegd (`CREATE_tbl_WTY_WheelType.sql`, `ADD_URD_WheelMode.sql`, `SEED_LCM_FRM5_WheelMode.sql`).
  - Toggle toegevoegd in `Chart_Wrapper` zodat het gekozen wieltype wordt opgeslagen en als standaard wordt gebruikt bij een nieuwe radix.

### 1.3 Planets, Aspects & Aspect Matrix
- **Uniforme layout:** `Planets.cshtml(.cs)`, `Aspects.cshtml(.cs)` en `AspectMatrix.cshtml` gelijkgetrokken aan de vaste 2-regelige header en scrollbare viewport.
- **Tabellen & Sortering:**
  - Dubbele sticky headers in `PLANET POSITIONS - FULL OVERVIEW` en `ASPECTS - FULL OVERVIEW`.
  - Bold SVG-iconen gebruikt voor planeten en tekens.
  - Numerieke sortering voor huizen en tekens (i.p.v. alfabetisch).
  - Foutieve huis-tot-huis aspecten uitgesloten (alleen object-tot-object en object-tot-huis-cusp).

### 1.4 Nieuwe Module: Biorhythm (`FRM_ID = 9`)
- **Navigatie & Compacte Sidebar:**
  - `Biorhythm` toegevoegd aan `LN_Horoscope.cshtml` (`MCA_Shared\Pages\FRAMESET\LEFT_NAV\LN_Horoscope.cshtml`).
  - Knoppen in `LEFT_NAV` compacter gemaakt in `Global_Layout.css` (tablet-vriendelijker).
- **LCM & Helptekst:**
  - `SEED_LCM_FRM9_Biorhythm.sql` toegevoegd (Cards `24` & `25`, incl. `lbl_DaysWindow` `(24, 14)` en `HLP_FRM_ID = 9`) en uitgevoerd op `LCM_MISTIC`.
- **Berekening & UI (`Pages/BIORHYTHM/Biorhythm.cshtml(.cs)`):**
  - 4 cycli: **Physical (23d)**, **Emotional (28d)**, **Intellectual (33d)** en **Intuitive (38d)**.
  - Exacte geboortetijd (`URD_BirthTime`, met fallback `12:00` indien onbekend) meegenomen voor exacte analytische **nuldoorgangen** (`FindZeroCrossings`) en **golfkruisingen** (`FindCrossings`, gelijkgericht én tegengesteld gericht) tot op de minuut (`HH:mm`).
  - **4 compacte statuscards** met percentage, richtingpijltje (`↗` / `↘`) en kritische tijdstip-badge (`⚠ HH:mm`).
  - **Dagenslider (`7..91` dagen, stap `2`, standaard `31`):** zoomt het venster symmetrisch uit of in rondom de geselecteerde `TargetDate`.
  - **Full-width interactieve SVG-grafiek:** past de `viewBox` dynamisch aan op de volledige breedte van de grafiek-card (vaste hoogte `336px`, `resize`-listener), met adaptieve X-as daglabels en een live crosshair (`#bioCrosshair`) + tooltip (`#bioHoverTip`) die bij hover exact **datum, tijd (`DD-MM-YYYY HH:mm`)** en **percentages** toont.
  - **Daily Biorhythm Overview tabel:** datum- en percentagekolommen op één vaste regel (`white-space: nowrap`), klikbaar om direct naar een dag te springen met behoud van `windowDays`.

### 1.5 Deploy Staging
- Release bundle gepubliceerd naar `D:\PUBLISH\MISTIC_SHARED` en `MCA_HOROSCOPE_CS.dll` gestaged naar `\\win2022\MCA-DEPLOY\MCA-ASTRO\bundle`.

---

## 2. Besproken Methodologie: Progressies + Transits + Bioritme
- **Secundaire progressies (`1 dag na geboorte = 1 jaar`):** geven de geleidelijke, structurele ontwikkeling en het tijdsvenster aan waarin progressieve aspecten exact worden.
- **Transits (actuele planetenstand):** fungeren als trigger die een trend binnen dat progressieve venster versterken of activeren.
- **Bioritme als duidingslaag (actueel én eventueel `1 dag = 1 jaar`):**
  - Geeft aan hoeveel fysieke, emotionele, intellectuele en intuïtieve draagkracht of kwetsbaarheid er op dat moment is.
  - Sterke **Physical + Emotional** lijnen werken als buffer bij zware/lastige momenten; **kritische dagen** of lage/kruisende lijnen verhogen de kwetsbaarheid rond exacte aspecten.
  - De **Intuitive (38d)** lijn kan extra verwarring geven bij zwakke ondersteuning, maar juist zeer constructief uitpakken bij bijvoorbeeld een sterke **Maan–Mercurius**-constellatie met een positief **Neptunus**-aspect.
