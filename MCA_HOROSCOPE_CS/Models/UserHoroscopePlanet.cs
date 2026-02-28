// =============================================================================
// Created: 2025-01-07
// File: UserHoroscopePlanet.cs
// Location: /Models/UserHoroscopePlanet.cs
// Purpose: Model for calculated planet positions
// =============================================================================

namespace MCA_HOROSCOPE_CS.Models
{
	/// <summary>
	/// Represents a calculated planet position for a user's horoscope
	/// Maps to: [HOR].[tbl_HOR_UHP_UserHoroscopePlanets]
	/// </summary>
	public class UserHoroscopePlanet
	{
		/// <summary>
		/// Primary key - Planet ID
		/// </summary>
		public int UHP_ID { get; set; }

		/// <summary>
		/// Foreign key - Link to UserRadixData
		/// </summary>
		public int? UHP_URD_ID { get; set; }

		/// <summary>
		/// Foreign key - Link to Astro Sign (which zodiac sign planet is in)
		/// Column: UHP_ASI_Number (not _ID!)
		/// </summary>
		public int? UHP_ASI_Number { get; set; }

		/// <summary>
		/// Foreign key - Link to Planet Names (Sun, Moon, Mercury, etc.)
		/// Column: UHP_APN_Number (not _ID!)
		/// </summary>
		public int? UHP_APN_Number { get; set; }

		/// <summary>
		/// Longitude in decimal degrees (0-360°)
		/// Retrieved from Ephemeris data based on birth date
		/// </summary>
		public decimal? UHP_Longitude_Decimal { get; set; }

		/// <summary>
		/// Latitude in decimal degrees
		/// Retrieved from Ephemeris data based on birth date
		/// </summary>
		public decimal? UHP_Latitude_Decimal { get; set; }

		/// <summary>
		/// Planet coordinate as formatted string (e.g., "15° 23' 45"")
		/// Retrieved from Ephemeris data based on birth date
		/// </summary>
		public string? UHP_str_PlanetCoordinate { get; set; }

		/// <summary>
		/// Direction: 'D' = Direct, 'R' = Retrograde
		/// Retrieved from Ephemeris data based on birth date
		/// </summary>
		public string? UHP_Direction { get; set; }

		/// <summary>
		/// Speed in degrees per day (can be negative for retrograde)
		/// Retrieved from Ephemeris data based on birth date
		/// </summary>
		public decimal? UHP_Speed_Decimal { get; set; }

		/// <summary>
		/// Minutes component of coordinate
		/// Retrieved from Ephemeris data based on birth date
		/// </summary>
		public int? UHP_Coordiname_Minute { get; set; }

		/// <summary>
		/// Degrees component of coordinate
		/// Retrieved from Ephemeris data based on birth date
		/// </summary>
		public int? UHP_Coordiname_Degree { get; set; }

		/// <summary>
		/// Seconds component of coordinate
		/// Retrieved from Ephemeris data based on birth date
		/// </summary>
		public decimal? UHP_Coordiname_Second { get; set; }

		// ========================================================================
		// DISPLAY PROPERTIES (not in database)
		// ========================================================================

		/// <summary>
		/// Planet name for display (populated from tbl_APN_PlanetNames)
		/// </summary>
		public string? PlanetName { get; set; }

		/// <summary>
		/// Planet symbol for display (☉, ☽, ☿, ♀, ♂, ♃, ♄, ⛢, ♆, ♇)
		/// </summary>
		public string? PlanetSymbol { get; set; }

		/// <summary>
		/// Zodiac sign name for display (Aries, Taurus, etc.)
		/// </summary>
		public string? SignName { get; set; }

		/// <summary>
		/// Zodiac sign symbol for display (♈, ♉, ♊, etc.)
		/// </summary>
		public string? SignSymbol { get; set; }

			/// <summary>
			/// Formatted position within sign (e.g., "15° 23' 45"")
			/// </summary>
			public string? FormattedPosition { get; set; }

			/// <summary>
			/// House number where planet is located (1-12)
			/// Calculated based on planet longitude and house cusps
			/// </summary>
			public int? HouseNumber { get; set; }

			/// <summary>
			/// Is planet retrograde?
			/// </summary>
			public bool IsRetrograde => UHP_Direction == "R";

			/// <summary>
			/// Display text for direction (empty for Direct, "℞" for Retrograde)
			/// </summary>
			public string DirectionSymbol => IsRetrograde ? "℞" : "";

			/// <summary>
			/// Planet SVG XML image from [HOR].[tbl_HOR_PLI_PlanetList_v3]
			/// </summary>
			public string? PlanetSvgXml { get; set; }
			}
		}
