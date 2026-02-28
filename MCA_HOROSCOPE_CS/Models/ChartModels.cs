// =============================================================================
// Created: 2025-01-31
// File: ChartModels.cs
// Location: /Models/ChartModels.cs
// Purpose: Data models for horoscope chart visualization
// =============================================================================

namespace MCA_HOROSCOPE_CS.Models
{
    /// <summary>
    /// Complete chart data for rendering
    /// </summary>
    public class HoroscopeChartData
    {
        public int URD_ID { get; set; }
        public string PersonName { get; set; } = "";
        public DateTime BirthDate { get; set; }
        public TimeSpan BirthTime { get; set; }
        public string CityName { get; set; } = "";
        
        // STAP 1: Alleen 12 equal houses (elk 30°)
        // Later: Echte house cusps uit database
        public List<ChartHouse> Houses { get; set; } = new();
        
        // STAP 2: Planeten (komt later)
        public List<ChartPlanet> Planets { get; set; } = new();
        
        // STAP 3: Aspecten (komt later)
        public List<ChartAspect> Aspects { get; set; } = new();
    }

    /// <summary>
    /// House cusp data for chart - direct from database, NO calculations!
    /// </summary>
    public class ChartHouse
    {
        public int HouseNumber { get; set; }             // 1-12
        public string SignSymbol { get; set; } = "";     // ♈ ♉ ♊ etc. (from ASI_Symbol)
        public string CoordinateString { get; set; } = ""; // " 05° 38' 44"" (from UHR_str_PlanetCoordinate)
    }

    /// <summary>
    /// Planet position data for chart (STAP 2)
    /// </summary>
    public class ChartPlanet
    {
        public int PlanetNumber { get; set; }         // 1-13 (Sun-Pars Fortuna)
        public string Symbol { get; set; } = "";      // ☉ ☽ ☿ etc.
        public string Name { get; set; } = "";        // Sun, Moon, etc.
        public decimal Longitude { get; set; }        // 0-360°
        public int SignNumber { get; set; }           // 1-12
        public string SignSymbol { get; set; } = "";
        public string Direction { get; set; } = "D";  // D/R (Direct/Retrograde)
        public int HouseNumber { get; set; }          // 1-12
    }

    /// <summary>
    /// Aspect line data for chart (STAP 3)
    /// </summary>
    public class ChartAspect
    {
        public int Planet1Number { get; set; }
        public int Planet2Number { get; set; }
        public decimal Planet1Longitude { get; set; }
        public decimal Planet2Longitude { get; set; }
        public string AspectSymbol { get; set; } = "";  // ☌ ⚹ □ △ ☍
        public string AspectName { get; set; } = "";
        public string CssClass { get; set; } = "";      // aspect-conjunction, etc.
    }
}
