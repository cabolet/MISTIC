// =============================================================================
// Created: 2024-12-30
// File: RadixModels.cs
// Location: /Models/RadixModels.cs
// Purpose: Data models for horoscope calculations (Houses, Planets, Aspects)
// =============================================================================

namespace MCA_Horoscope_Web.Models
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
    /// Radix calculation request parameters
    /// </summary>
    public class RadixRequest
    {
        public DateTime BirthDateTime { get; set; }
        public string CityName { get; set; } = string.Empty;
        public int HouseSystemType { get; set; } = 1;  // Default: Placidus
        public int LanguageCode { get; set; } = 2;     // Default: Dutch
        public bool IsDST { get; set; } = false;
        public double? TimeZoneOffset { get; set; }    // Optional, will be looked up if not provided
    }
}
