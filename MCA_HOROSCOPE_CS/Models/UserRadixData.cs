using System;
using System.ComponentModel.DataAnnotations;

namespace MCA_HOROSCOPE_CS.Models
{
    /// <summary>
    /// Model voor opslaan van radix berekenings settings per gebruiker
    /// Mapped naar HOR.tbl_HOR_URD_UserRadixData
    /// All column names in English (coding standard)
    /// </summary>
    public class UserRadixData
    {
        // Identity Primary Key
        public int URD_ID { get; set; }
        public int? URD_HTY_Number { get; set; } = 1;

        // User identificatie (email of username van ingelogde user)
        [Required]
        [MaxLength(50)]
        public string URD_User { get; set; } = string.Empty;

        // Person name fields
        [MaxLength(100)]
        public string? URD_Name { get; set; }

        [MaxLength(100)]
        public string? URD_MiddleName { get; set; }

        [MaxLength(100)]
        public string? URD_LastName { get; set; }

        // Birth date/time data
        [Required]
        public DateTime URD_BirthDay { get; set; }

        public TimeSpan? URD_BirthTime { get; set; }

        public TimeSpan? URD_GMT { get; set; }

        public DateTime? URD_EffectiveDate { get; set; }

        // Birth location data
        [MaxLength(100)]
        public string? URD_BirthCity { get; set; }

        [MaxLength(100)]
        public string? URD_Country { get; set; }

        [MaxLength(100)]
        public string? URD_Region { get; set; }

        // Coordinates (Latitude/Longitude in DMS format)
        [MaxLength(50)]
        public string? URD_Latitude_DMS { get; set; }

        [MaxLength(1)]
        public string? URD_Lat_NS { get; set; }

        [MaxLength(50)]
        public string? URD_Longitude_DMS { get; set; }

        [MaxLength(1)]
        public string? URD_Long_EW { get; set; }

        // Decimal coordinates for calculations
        public decimal? URD_Latitude_Decimal { get; set; }

        public decimal? URD_Longitude_Decimal { get; set; }

        // Timezone data
        public decimal? URD_TimeZone { get; set; }

        public bool URD_IsDST { get; set; }

        public decimal? URD_DSTOffset { get; set; }

        // House system & wheel projection mode (1 = Equal 30° Houses, 2 = Zodiac 30°)
        public int? URD_HouseSystem { get; set; }

        public int URD_WheelMode { get; set; } = 0;

        // Language ID
        public int? URD_LNG_ID { get; set; }

        // WCC lookup and manual coordinate flag
        public int? URD_WCC_ID { get; set; }

        public bool URD_ManualCoordinate { get; set; }

        // Sidereal Time (Swiss Ephemeris calculated)
        public decimal? URD_SiderealTime { get; set; }

        // Audit fields
        public DateTime URD_Created_Date { get; set; } = DateTime.Now;

        public DateTime URD_Modified_Date { get; set; } = DateTime.Now;
    }

    public class WheelTypeItem
    {
        public int WTY_ID { get; set; }
        public int WTY_Number { get; set; }
        public int WTY_LNG_Number { get; set; }
        public string WTY_Name { get; set; } = string.Empty;
        public string? WTY_Description { get; set; }
    }
}
