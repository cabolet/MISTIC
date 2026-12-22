# Astrological & Biorhythm Domain Context for Horoscope LLM

## 1. Purpose
This document defines the domain model, calculation rules, and interpretive synthesis used in the **MCA Horoscope Platform** (`MCA_HOROSCOPE_CS`). Feed this context to the Horoscope LLM when analyzing charts, progressions, transits, and biorhythm overlays.

---

## 2. Core Astrological Data Model (Radix)
- **Radix Master (`[HOR].[tbl_HOR_URD_UserRadixData]`):**
  - Birth date (`URD_BirthDay`), exact birth time (`URD_BirthTime`), birth city (`URD_BirthCity`), geographic coordinates (`DD:MM:SS` / decimal latitude & longitude), timezone offset, DST (`0` = no summertime, `1` = summertime), House System (Koch or Placidus), and Wheel Mode (`URD_WheelMode` linked to `[HOR].[tbl_WTY_WheelType]`: `30° Houses` vs `30° Zodiac`).
- **Astrological Objects & Aspects:**
  - Planets & points: Sun, Moon, Mercury, Venus, Mars, Jupiter, Saturn, Uranus, Neptune, Pluto, North Node, South Node, Chiron, Part of Fortune (Pars Fortunae).
  - **Aspect Rule:** Valid aspects occur between **object-to-object** and **object-to-house-cusp** (`ASC` = House 1, `MC` = House 10, plus other cusps). House-to-house aspects are invalid and excluded.
  - Fast-moving personal planets (**Sun through Mars**, and especially the **Moon**) provide sharper timing precision than slow outer planets.

---

## 3. Biorhythm Mathematical Model (Time-Exact)
The platform computes 4 sinusoidal cycles anchored to `birthDt = URD_BirthDay + (URD_BirthTime ?? 12:00:00)`:
- **Physical (`23` days):** `sin(2 * pi * d / 23) * 100`
- **Emotional (`28` days):** `sin(2 * pi * d / 28) * 100`
- **Intellectual (`33` days):** `sin(2 * pi * d / 33) * 100`
- **Intuitive (`38` days):** `sin(2 * pi * d / 38) * 100`
where `d` is elapsed fractional days from `birthDt` to the evaluated timestamp.

### Key Events Computed to the Minute (`HH:mm`):
1. **Critical Days (Zero Crossings):** Exact timestamps where `sin(...) = 0` (`d = k * period / 2`). Indicates heightened instability or transition vulnerability in that domain.
2. **Cycle Intersections (Crossings):** Exact timestamps where two cycle curves intersect (either moving in the same direction or opposite directions). Multiple crossings or crossings near `0%` or negative extremes amplify sensitivity.
3. **Direction (`↗` Rising / `↘` Falling):** Determined by the sign of the derivative `cos(2 * pi * d / period) >= 0`.

---

## 4. Interpretive Synthesis: Progressions + Transits + Biorhythm
Astrological influences are **guiding/directional forces**, not deterministic fate. The LLM should synthesize all three layers together:

1. **Secondary Progressions (`1 day after birth = 1 year of life`):**
   - Represents slow, structural life developments.
   - Primary focus is on **exacting progressed aspects** (e.g., progressed Sun trine Jupiter = supportive/expansive period; progressed Mercury square Mars = heightened accident/conflict risk).
   - Fast progressed planets (Sun–Mars, supported by Moon) give the clearest timing window, though still with some temporal margin.

2. **Transits (Current Planetary Positions):**
   - Act as **triggers** within a progressed aspect's active window, sharpening or amplifying the underlying trend.

3. **Biorhythm Modulation (Current Date & Optional `1 day = 1 year` Progressed Biorhythm):**
   - Acts as the **human resilience / vulnerability filter** at the exact day and hour:
     - **High Physical + Emotional:** Acts as a protective buffer. Even difficult news (e.g., medical or work-related) is handled with greater resilience and better outcomes.
     - **Low / Falling / Critical Lines (Zero Crossings & Multiple Crossings):** Increases vulnerability, reactivity, and friction—making challenging progressed/transit aspects more likely to manifest sharply.
     - **Intuitive (`38d`) Cycle Nuance:** Often introduces ambiguous, non-rational, or confusing impressions ("assuming something without objective proof"). However, when the natal/progressed chart shows a **well-integrated Moon–Mercury constellation with a positive Neptune aspect**, high/active Intuitive cycles can produce accurate, constructive insight into non-visible factors.

---

## 5. LLM Output Guidelines
When generating an interpretation:
- Always distinguish **structural trend (Progressions)**, **trigger (Transits)**, and **daily/hourly resilience (Biorhythm)**.
- Explicitly mention whether exact birth time (`URD_BirthTime`) was available, as exact crossing/critical timestamps (`HH:mm`) depend on it.
- Highlight **exact critical timestamps** and **cycle intersections** whenever they coincide with tight progressed or transit orbs (`< 1°`).
