// =============================================================================
// Created: 2024-12-30
// File: RadixModels.cs
// Location: /Models/RadixModels.cs
// Purpose: Data models for horoscope calculations (Houses, Planets, Aspects)
// =============================================================================

namespace MCA_HOROSCOPE_SC.Models
{
    /// <summary>
    /// Complete radix calculation result
    /// </summary>
    public class RadixData
    {
        public List<House> Houses { get; set; } = new();
        public List<Planet> Planets { get; set; } = new();
        public List<Aspect> Aspects { get; set; } = new();
        public ChartSettings Settings { get; set; } = new();
    }

    /// <summary>
    /// Chart calculation settings
    /// </summary>
    public class ChartSettings
    {
        public DateTime BirthDateTime { get; set; }
        public string CityName { get; set; } = string.Empty;
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public string HouseSystemName { get; set; } = string.Empty;
        public int HouseSystemType { get; set; }
        public string LanguageName { get; set; } = string.Empty;
        public int LanguageCode { get; set; }
        public bool IsDST { get; set; }
        public double TimeZoneOffset { get; set; }
        public double LocalSiderealTime { get; set; }  // Sidereal time in hours
    }

    /// <summary>
    /// House cusp data with zodiac position
    /// </summary>
    public class House
    {
        public int HouseNumber { get; set; }
        public double Longitude { get; set; }
        public string SignName { get; set; } = string.Empty;
        public string SignSymbol { get; set; } = string.Empty;
        public int SignNumber { get; set; }
        public string FormattedPosition { get; set; } = string.Empty;  // e.g. "♈ 25°38'12""
        public bool IsIntercepted { get; set; }
    }

    /// <summary>
    /// Planet position data
    /// </summary>
    public class Planet
    {
        public int PlanetNumber { get; set; }
        public string PlanetName { get; set; } = string.Empty;
        public string PlanetSymbol { get; set; } = string.Empty;
        public double Longitude { get; set; }
        public string SignName { get; set; } = string.Empty;
        public string SignSymbol { get; set; } = string.Empty;
        public int SignNumber { get; set; }
        public string FormattedPosition { get; set; } = string.Empty;  // e.g. "♈ 25°38'12""
        public double Speed { get; set; }
        public string Direction { get; set; } = string.Empty;  // Retrograde/Direct
        public bool IsRetrograde { get; set; }
    }

    /// <summary>
    /// Aspect between two planets
    /// </summary>
    public class Aspect
    {
        public int AspectNumber { get; set; }
        public string AspectName { get; set; } = string.Empty;
        public string AspectSymbol { get; set; } = string.Empty;
        public int Planet1Number { get; set; }
        public string Planet1Name { get; set; } = string.Empty;
        public string Planet1Symbol { get; set; } = string.Empty;
        public double Planet1Longitude { get; set; }
        public int Planet2Number { get; set; }
        public string Planet2Name { get; set; } = string.Empty;
        public string Planet2Symbol { get; set; } = string.Empty;
        public double Planet2Longitude { get; set; }
        public double Angle { get; set; }
        public double Orb { get; set; }
        public double MaxOrb { get; set; }
        public string Color { get; set; } = string.Empty;  // For rendering
        public bool IsApplying { get; set; }
    }

    /// <summary>
    /// User horoscope aspect from database (tbl_HOR_UHA_UserHoroscopeAspects)
    /// </summary>
    public class UserAspect
    {
        public long UHA_ID { get; set; }
        public int UHA_URD_ID { get; set; }
        public int UHA_Base_ASI_Number { get; set; } 
        public string UHA_Base_ASI_Name { get; set; } = string.Empty;
        public int UHA_Target_ASI_Number { get; set; }
        public int UHA_Base_APN_Number { get; set; }
        public int UHA_Target_APN_Number { get; set; }
        public string UHA_BaseSign { get; set; } = string.Empty;
        public string UHA_TargetSign { get; set; } = string.Empty;
        public string UHA_AspectSymbol { get; set; } = string.Empty;
        public string UHA_AspectName { get; set; } = string.Empty;
        public int? UHA_BaseHouse_Number { get; set; }
        public int? UHA_TargetHouse_Number { get; set; }
        public string UHA_BaseCoordinate { get; set; } = string.Empty;
        public decimal? UHA_BaseLongitude { get; set; }
        public string UHA_TargetCoordinate { get; set; } = string.Empty;
        public decimal? UHA_TargetLongitude { get; set; }
        public decimal? UHA_RealDistance { get; set; }
        public decimal? UHA_OrbDistance { get; set; }
        public int? UHA_IsValidAspect { get; set; }
        public int? UHA_LNG_Number { get; set; }
        public byte UHA_AspectType { get; set; } = 0;  // ✅ NIEUW: 0 = Planet-Planet, 1 = Planet-House

        // Extra properties voor display
        public string BasePlanetName { get; set; } = string.Empty;
        public string BasePlanetSymbol { get; set; } = string.Empty;
        public string BasePlanetDirection { get; set; } = string.Empty;  // ✅ "D" or "R"
        public string TargetPlanetName { get; set; } = string.Empty;
        public string TargetPlanetSymbol { get; set; } = string.Empty;
        public string TargetPlanetDirection { get; set; } = string.Empty;  // ✅ "D" or "R"
        public string AspectColor { get; set; } = string.Empty;
    }

    /// <summary>
    /// Radix calculation request parameters
    /// </summary>
    /// <summary>
    /// Radix calculation request parameters
    /// BirthDateTime should be GMT/UTC time for accurate house calculations
    /// </summary>
    public class RadixRequest
    {
        public DateTime BirthDateTime { get; set; }  // GMT/UTC birth time for calculations
        public string CityName { get; set; } = string.Empty;
        public int HouseSystemType { get; set; } = 1;  // Default: Placidus
        public int LanguageId { get; set; } = 2;        // Resolved language ID from cookie/session
        public bool IsDST { get; set; } = false;
        public double? TimeZoneOffset { get; set; }    // Optional, will be looked up if not provided
        public decimal? LatitudeDecimal { get; set; }  // Decimal latitude (required for house calculation)
        public decimal? LongitudeDecimal { get; set; } // Decimal longitude (required for house calculation)
    }

    /// <summary>
    /// City search result
    /// </summary>
    public class CitySearchResult
    {
        public int WCC_ID { get; set; }
        public string ISO2 { get; set; } = string.Empty;
        public string ISO3 { get; set; } = string.Empty;
        public string Country { get; set; } = string.Empty;
        public string City { get; set; } = string.Empty;
        public string? RegionName { get; set; }
        public string Lat_NS { get; set; } = string.Empty;
        public double Lat { get; set; }
        public string Long_EW { get; set; } = string.Empty;
        public double Long { get; set; }

        public string DisplayName => string.IsNullOrEmpty(RegionName)
            ? $"{City}, {Country}"
            : $"{City}, {RegionName}, {Country}";

        public string IsoCode2 { get; internal set; }
        public string IsoCode3 { get; internal set; }
    }

    /// <summary>
    /// Complete city details with timezone and sidereal time
    /// </summary>
    public class CityDetails
    {
        public int WCC_ID { get; set; }
        public string ISO2 { get; set; } = string.Empty;
        public string ISO3 { get; set; } = string.Empty;
        public string Country { get; set; } = string.Empty;
        public string City { get; set; } = string.Empty;
        public string? Region { get; set; }
        public string Lat_NS { get; set; } = string.Empty;
        public string LatDMS { get; set; } = string.Empty;   // Degrees Minutes Seconds format
        public string Long_EW { get; set; } = string.Empty;
        public string LongDMS { get; set; } = string.Empty;
        public DateTime UT_GMT { get; set; }
        public decimal SiderealHrs { get; set; }
        public decimal StandardOffset { get; set; }
        public decimal DSTOffset { get; set; }
        public string IsoCode2 { get; internal set; }
        public string IsoCode3 { get; internal set; }
    }

    /// <summary>
    /// Aspect Grid Data - Matrix weergave van alle aspecten tussen planeten
    /// 25 rows × 13 columns: Planets (rows) × Planets (columns), Houses (rows) × Planets (columns)
    /// </summary>
    public class AspectGridData
    {
        public List<GridPlanet> Planets { get; set; } = new();  // Alle objecten (rijen): 1-13 + 101-112 = 25
        public List<GridPlanet> ColumnPlanets { get; set; } = new();  // Alleen planeten (kolommen): 1-13 = 13
        public Dictionary<string, AspectGridCell> Grid { get; set; } = new();

        /// <summary>
        /// Get aspect cell for given row/column planet numbers
        /// Key format: "rowPlanetNumber_colPlanetNumber"
        /// </summary>
        public AspectGridCell? GetCell(int rowPlanetNumber, int colPlanetNumber)
        {
            var key = $"{rowPlanetNumber}_{colPlanetNumber}";
            return Grid.ContainsKey(key) ? Grid[key] : null;
        }
    }

    /// <summary>
    /// Een planeet in de aspect grid (rij/kolom header)
    /// </summary>
    public class GridPlanet
    {
        public int PlanetNumber { get; set; }  // APN nummer (1-10 = planeten, 101+ = punten)
        public string Symbol { get; set; } = string.Empty;  // ☉ ☽ ☿ etc.
        public string Name { get; set; } = string.Empty;    // Zon, Maan, etc.
        public int DisplayOrder { get; set; }  // Volgorde in grid
    }

    /// <summary>
    /// Een cel in de aspect grid (intersection van 2 planeten)
    /// </summary>
    public class AspectGridCell
    {
        public int RowPlanetNumber { get; set; }
        public int ColPlanetNumber { get; set; }
        public string? AspectSymbol { get; set; }  // ☌ ⚹ □ △ ☍
        public string? AspectName { get; set; }    // Conjunctie, Sextiel, etc.
        public decimal? OrbDistance { get; set; }  // Orb in graden (bijv. 2.48)
        public bool IsValidAspect { get; set; }    // True als orb binnen limiet
        public bool IsDiagonal { get; set; }       // True voor diagonaal (planeet vs zichzelf)
        public string CssClass { get; set; } = string.Empty;  // Voor kleurcodering
    }

    /// <summary>
    /// User Horoscope Planet - Database model voor tbl_HOR_UHP_UserHoroscopePlanets
    /// </summary>
    public class UserHoroscopePlanet
    {
        public int UHP_ID { get; set; }
        public int UHP_URD_ID { get; set; }
        public int UHP_ASI_Number { get; set; }  // Zodiac sign number (1-12)
        public int UHP_APN_Number { get; set; }  // Planet number
        public decimal UHP_Longitude_Decimal { get; set; }
        public decimal UHP_Latitude_Decimal { get; set; }
        public string UHP_str_PlanetCoordinate { get; set; } = string.Empty;  // Formatted: "25° 25' 44""
        public string UHP_Direction { get; set; } = string.Empty;  // "D" or "R"
        public decimal UHP_Speed_Decimal { get; set; }
        public int UHP_Coordiname_Minute { get; set; }
        public int UHP_Coordiname_Degree { get; set; }
        public decimal UHP_Coordiname_Second { get; set; }

        // Extra properties voor display
        public string PlanetSymbol { get; set; } = string.Empty;
        public string PlanetName { get; set; } = string.Empty;
        public string SignSymbol { get; set; } = string.Empty;
        public string SignName { get; set; } = string.Empty;

        // ✅ House number (1-12) - van SP: GET_SAVED_PLANETS
        public int? HouseNumber { get; set; }
    }
}
