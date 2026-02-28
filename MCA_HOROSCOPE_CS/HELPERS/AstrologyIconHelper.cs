// =============================================================================
// Created: 2025-01-02
// File: AstrologyIconHelper.cs
// Purpose: Helper class to map planet/sign numbers to SVG icon IDs (using purchased Etsy SVGs in sprite sheet)
// =============================================================================

namespace MCA_HOROSCOPE_CS.Helpers
{
    /// <summary>
    /// Helper class for rendering astrology SVG icons from sprite sheet
    /// </summary>
    public static class AstrologyIconHelper
    {
        /// <summary>
        /// Get SVG icon ID for planet by APN_Number
        /// </summary>
        public static string GetPlanetIconId(int apnNumber, bool bold = false)
        {
            var suffix = bold ? "-bold" : "";
            return apnNumber switch
            {
                1 => $"planet-sun{suffix}",
                2 => $"planet-moon{suffix}",
                3 => $"planet-mercury{suffix}",
                4 => $"planet-venus{suffix}",
                5 => $"planet-mars{suffix}",
                6 => $"planet-jupiter{suffix}",
                7 => $"planet-saturn{suffix}",
                8 => $"planet-uranus{suffix}",
                9 => $"planet-neptune{suffix}",
                10 => $"planet-pluto{suffix}",
                11 => $"planet-north-node{suffix}",   // Node (Ascending Node)
                12 => $"planet-chiron{suffix}",       // Chiron
                13 => $"planet-pars{suffix}",         // Pars Fortuna
                _ => $"planet-sun{suffix}" // Default fallback
            };
        }

        /// <summary>
        /// Get SVG icon ID for zodiac sign by ASI_Number
        /// </summary>
        public static string GetSignIconId(int asiNumber, bool bold = false)
        {
            var suffix = bold ? "-bold" : "";
            return asiNumber switch
            {
                1 => $"sign-aries{suffix}",
                2 => $"sign-taurus{suffix}",
                3 => $"sign-gemini{suffix}",
                4 => $"sign-cancer{suffix}",
                5 => $"sign-leo{suffix}",
                6 => $"sign-virgo{suffix}",
                7 => $"sign-libra{suffix}",
                8 => $"sign-scorpio{suffix}",
                9 => $"sign-sagittarius{suffix}",
                10 => $"sign-capricorn{suffix}",
                11 => $"sign-aquarius{suffix}",
                12 => $"sign-pisces{suffix}",
                _ => $"sign-aries{suffix}" // Default fallback
            };
        }

        /// <summary>
        /// Get SVG icon ID for zodiac sign by Unicode symbol
        /// </summary>
        public static string GetSignIconIdBySymbol(string symbol, bool bold = false)
        {
            var suffix = bold ? "-bold" : "";
            return symbol switch
            {
                "♈" => $"sign-aries{suffix}",
                "♉" => $"sign-taurus{suffix}",
                "♊" => $"sign-gemini{suffix}",
                "♋" => $"sign-cancer{suffix}",
                "♌" => $"sign-leo{suffix}",
                "♍" => $"sign-virgo{suffix}",
                "♎" => $"sign-libra{suffix}",
                "♏" => $"sign-scorpio{suffix}",
                "♐" => $"sign-sagittarius{suffix}",
                "♑" => $"sign-capricorn{suffix}",
                "♒" => $"sign-aquarius{suffix}",
                "♓" => $"sign-pisces{suffix}",
                _ => $"sign-aries{suffix}" // Default fallback
            };
        }

        /// <summary>
        /// Get SVG icon ID for planet by Unicode symbol
        /// </summary>
        public static string GetPlanetIconIdBySymbol(string symbol, bool bold = false)
        {
            var suffix = bold ? "-bold" : "";
            return symbol switch
            {
                "☉" => $"planet-sun{suffix}",
                "☽" => $"planet-moon{suffix}",
                "☿" => $"planet-mercury{suffix}",
                "♀" => $"planet-venus{suffix}",
                "♂" => $"planet-mars{suffix}",
                "♃" => $"planet-jupiter{suffix}",
                "♄" => $"planet-saturn{suffix}",
                "♅" => $"planet-uranus{suffix}",
                "♆" => $"planet-neptune{suffix}",
                "♇" => $"planet-pluto{suffix}",
                "☊" => $"planet-north-node{suffix}",
                "☋" => $"planet-south-node{suffix}",
                "⚷" => $"planet-chiron{suffix}",  // Chiron symbool (U+26B7)
                "⚸" => $"planet-chiron{suffix}",  // Chiron alternatief (U+26B8)
                "⊕" => $"planet-pars{suffix}",
                _ => $"planet-sun{suffix}" // Default fallback
            };
        }

        /// <summary>
        /// Get icon for house cusp by APN_Number (101-112)
        /// Returns house number for display
        /// </summary>
        public static string GetHouseIconId(int apnNumber, bool bold = false)
        {
            // House cusps: 101-112 (matches database APN_Symbol)
            if (apnNumber >= 101 && apnNumber <= 112)
            {
                // Map APN to house number (based on tbl_HOR_APN_AstroPlanetNames)
                var houseNumber = apnNumber switch
                {
                    101 => 1,   // ASC (Ascendant)
                    102 => 2,   // 2nd House
                    103 => 3,   // 3rd House
                    104 => 4,   // IC (Imum Coeli)
                    105 => 5,   // 5th House
                    106 => 6,   // 6th House
                    107 => 7,   // DSC (Descendant)
                    108 => 8,   // 8th House
                    109 => 9,   // 9th House
                    110 => 10,  // MC (Medium Coeli)
                    111 => 11,  // 11th House
                    112 => 12,  // 12th House
                    _ => 0
                };

                // Return Unicode house symbol with number
                return $"house-{houseNumber}";
            }

            return "house-1"; // Fallback
        }

        /// <summary>
        /// Get display text for house cusp (used when no icon available)
        /// Matches database APN_Symbol from tbl_HOR_APN_AstroPlanetNames
        /// </summary>
        public static string GetHouseDisplayText(int apnNumber)
        {
            return apnNumber switch
            {
                101 => "ASC",   // Ascendant (1st house cusp)
                102 => "2",     // 2nd House
                103 => "3",     // 3rd House
                104 => "IC",    // Imum Coeli (4th house cusp)
                105 => "5",     // 5th House
                106 => "6",     // 6th House
                107 => "DSC",   // Descendant (7th house cusp)
                108 => "8",     // 8th House
                109 => "9",     // 9th House
                110 => "MC",    // Medium Coeli (10th house cusp)
                111 => "11",    // 11th House
                112 => "12",    // 12th House
                _ => "?"
            };
        }

        /// <summary>
        /// Get SVG icon ID for aspect by name
        /// </summary>
        public static string GetAspectIconId(string aspectName, bool bold = false)
        {
            var suffix = bold ? "-bold" : "";

            if (string.IsNullOrEmpty(aspectName))
                return $"aspect-conjunction{suffix}";

            var lowerName = aspectName.ToLower();

            if (lowerName.Contains("conjunctie") || lowerName.Contains("conjunction"))
                return $"aspect-conjunction{suffix}";
            if (lowerName.Contains("sextiel") || lowerName.Contains("sextile"))
                return $"aspect-sextile{suffix}";
            if (lowerName.Contains("kwadratuur") || lowerName.Contains("square"))
                return $"aspect-square{suffix}";
            if (lowerName.Contains("trigoon") || lowerName.Contains("trine"))
                return $"aspect-trine{suffix}";
            if (lowerName.Contains("oppositie") || lowerName.Contains("opposition"))
                return $"aspect-opposition{suffix}";
            if (lowerName.Contains("quincunx"))
                return $"aspect-quincunx{suffix}";
            if (lowerName.Contains("semisextile"))
                return $"aspect-semisextile{suffix}";
            if (lowerName.Contains("semi square") || lowerName.Contains("semi-square"))
                return $"aspect-semi-square{suffix}";
            if (lowerName.Contains("sesquiquadrate"))
                return $"aspect-sesquiquadrate{suffix}";

            return $"aspect-conjunction{suffix}"; // Default fallback
        }
    }
}
