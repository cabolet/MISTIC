// =============================================================================
// Created: 2025-01-XX
// File: HouseSystem.cs
// Location: /Models/HouseSystem.cs
// Purpose: Model for house system data from database
// =============================================================================

namespace MCA_HOROSCOPE_CS.Models
{
    /// <summary>
    /// House system configuration from database
    /// Retrieved via [HOR].[prc_HOR_RadixData] with @iMethod = 'GET_HOUSE_SYSTEM'
    /// </summary>
    public class HouseSystem
    {
        /// <summary>
        /// House system ID (HST_ID from database)
        /// </summary>
        public int HST_ID { get; set; }

        /// <summary>
        /// House system name (localized based on language)
        /// </summary>
        public string? HST_Name { get; set; }

        /// <summary>
        /// Display order
        /// </summary>
        public int? HST_Order { get; set; }

        /// <summary>
        /// Whether this is the default house system
        /// </summary>
        public bool IsDefault { get; set; }
    }
}
