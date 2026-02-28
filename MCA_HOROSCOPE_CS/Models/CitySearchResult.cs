// =============================================================================
// Created: 2025-03-09
// File: CitySearchResult.cs
// Location: /Models/CitySearchResult.cs
// Purpose: Model for city search results from database
// =============================================================================

using System.Text.Json.Serialization;

namespace MCA_HOROSCOPE_CS.Models
{
    public class CitySearchResult
    {
        [JsonPropertyName("wccId")]
        public int WCC_ID { get; set; }
        
        [JsonPropertyName("city")]
        public string City { get; set; } = string.Empty;
        
        [JsonPropertyName("regionName")]
        public string? RegionName { get; set; }
        
        [JsonPropertyName("country")]
        public string Country { get; set; } = string.Empty;
        
        [JsonPropertyName("isoCode2")]
        public string? IsoCode2 { get; set; }
        
        [JsonPropertyName("isoCode3")]
        public string? IsoCode3 { get; set; }
        
        [JsonPropertyName("lat")]
        public decimal Lat { get; set; }
        
        [JsonPropertyName("long")]
        public decimal Long { get; set; }
        
        [JsonPropertyName("latNS")]
        public string Lat_NS { get; set; } = string.Empty;
        
        [JsonPropertyName("longEW")]
        public string Long_EW { get; set; } = string.Empty;
    }
}
