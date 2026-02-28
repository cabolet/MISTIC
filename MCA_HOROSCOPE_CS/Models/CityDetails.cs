// =============================================================================
// Created: 2025-03-09
// File: CityDetails.cs
// Location: /Models/CityDetails.cs
// Purpose: Model for detailed city information
// =============================================================================

using System.Text.Json.Serialization;

namespace MCA_HOROSCOPE_CS.Models
{
    public class CityDetails
    {
        [JsonPropertyName("wccId")]
        public int WCC_ID { get; set; }

        [JsonPropertyName("city")]
        public string City { get; set; } = string.Empty;

        [JsonPropertyName("region")]
        public string? Region { get; set; }

        [JsonPropertyName("country")]
        public string Country { get; set; } = string.Empty;

        [JsonPropertyName("isoCode2")]
        public string? IsoCode2 { get; set; }

        [JsonPropertyName("isoCode3")]
        public string? IsoCode3 { get; set; }

        [JsonPropertyName("latDMS")]
        public string LatDMS { get; set; } = string.Empty;

        [JsonPropertyName("lat_NS")]
        public string Lat_NS { get; set; } = string.Empty;

        [JsonPropertyName("lat")]
        public decimal Lat { get; set; }  // Decimal latitude

        [JsonPropertyName("longDMS")]
        public string LongDMS { get; set; } = string.Empty;

        [JsonPropertyName("long_EW")]
        public string Long_EW { get; set; } = string.Empty;

        [JsonPropertyName("long")]
        public decimal Long { get; set; }  // Decimal longitude

        [JsonPropertyName("utGmt")]
        public DateTime UT_GMT { get; set; }

        [JsonPropertyName("siderealHrs")]
        public decimal SiderealHrs { get; set; }

        [JsonPropertyName("standardOffset")]
        public decimal StandardOffset { get; set; }

        [JsonPropertyName("dstOffset")]
        public decimal DSTOffset { get; set; }
    }
}
