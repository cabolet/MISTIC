// =============================================================================
// Created: 2025-01-07
// File: PlanetService.cs
// Location: /Services/PlanetService.cs
// Purpose: Service for retrieving planet positions using prc_HOR_GetHoroscopePlanets
// =============================================================================

using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Data;

namespace MCA_HOROSCOPE_CS.Services
{
	/// <summary>
	/// Planet result for PLANETS_LIST method (minimal data for overview pages)
	/// </summary>
	public class PlanetListItem
	{
		public string APN_Symbol { get; set; } = string.Empty;
		public string APN_Name { get; set; } = string.Empty;
		public string ASI_Symbol { get; set; } = string.Empty;
		public string str_PlanetCoordinate { get; set; } = string.Empty;
		public string ASI_Name { get; set; } = string.Empty;
		public string Direction { get; set; } = string.Empty;
	}

	/// <summary>
	/// Planet result for PLANETS_SMALL method
	/// </summary>
	public class PlanetSmall
	{
		public DateTime Date { get; set; }
		public TimeSpan Time { get; set; }
		public decimal Longitude_Decimal { get; set; }
		public string str_PlanetCoordinate { get; set; } = string.Empty;
		public string APN_Symbol { get; set; } = string.Empty;
		public string APN_Name { get; set; } = string.Empty;
		public string ASI_Symbol { get; set; } = string.Empty;
		public string ASI_Name { get; set; } = string.Empty;
		public string Direction { get; set; } = string.Empty;
		public int Coordiname_Degree { get; set; }
		public int Coordiname_Minute { get; set; }
		public int Coordiname_Second { get; set; }
	}

	/// <summary>
	/// Planet result for PLANETS_FULL method (complete data)
	/// </summary>
	public class PlanetFull
	{
		public DateTime Date { get; set; }
		public TimeSpan Time { get; set; }
		public decimal JulianDay { get; set; }
		public TimeSpan SideralTime { get; set; }
		public decimal Longitude_Decimal { get; set; }
		public string str_PlanetCoordinate { get; set; } = string.Empty;
		public string APN_Symbol { get; set; } = string.Empty;
		public string APN_Name { get; set; } = string.Empty;
		public int APN_Number { get; set; }
		public string ASI_Symbol { get; set; } = string.Empty;
		public string ASI_Name { get; set; } = string.Empty;
		public int ASI_Number { get; set; }
		public string Direction { get; set; } = string.Empty;
		public decimal Speed_Decimal { get; set; }
		public int Coordiname_Degree { get; set; }
		public int Coordiname_Minute { get; set; }
		public int Coordiname_Second { get; set; }
		public decimal Latitude_Decimal { get; set; }
		public int HouseNumber { get; set; }  // ✅ NIEUW!
		public string ASI_SVG_XML { get; set; } = string.Empty;  // SVG XML image from DB
	}

	public class PlanetService
	{
		private readonly IConfiguration _configuration;
		private readonly ILogger<PlanetService> _logger;

		public PlanetService(IConfiguration configuration, ILogger<PlanetService> logger)
		{
			_configuration = configuration;
			_logger = logger;
		}

		/// <summary>
		/// Get planets using PLANETS_LIST method (minimal data for overview)
		/// </summary>
		public async Task<List<PlanetListItem>> GetPlanetsListAsync(DateTime birthDate, TimeSpan birthTime, int languageId = 2)
		{
			return await GetPlanetsAsync<PlanetListItem>("PLANETS_LIST", birthDate, birthTime, languageId);
		}

		/// <summary>
		/// Get planets using PLANETS_SMALL method
		/// </summary>
		public async Task<List<PlanetSmall>> GetPlanetsSmallAsync(DateTime birthDate, TimeSpan birthTime, int languageId = 2)
		{
			return await GetPlanetsAsync<PlanetSmall>("PLANETS_SMALL", birthDate, birthTime, languageId);
		}

		/// <summary>
		/// Get planets using PLANETS_FULL method (complete data)
		/// </summary>
		public async Task<List<PlanetFull>> GetPlanetsFullAsync(DateTime birthDate, TimeSpan birthTime, int languageId = 2)
		{
			return await GetPlanetsAsync<PlanetFull>("PLANETS_FULL", birthDate, birthTime, languageId);
		}

		/// <summary>
		/// Generic method to call prc_HOR_GetHoroscopePlanets with different @iMethod values
		/// </summary>
		private async Task<List<T>> GetPlanetsAsync<T>(string method, DateTime birthDate, TimeSpan birthTime, int languageId) where T : new()
		{
			_logger.LogInformation("Getting planets using method {Method} for {Date} {Time}, Language: {Lang}", 
				method, birthDate.ToString("yyyy-MM-dd"), birthTime.ToString(@"hh\:mm\:ss"), languageId);

			try
			{
				// ✅ Validate birth time before calling SQL
				if (birthTime.TotalHours < 0 || birthTime.TotalHours >= 24)
				{
					_logger.LogWarning("Invalid birth time {Time}, using 12:00:00 instead", birthTime);
					birthTime = new TimeSpan(12, 0, 0);
				}

				var connStr = MCA_Shared.HELPERS.ConnectionHelper.GetConnectionString(_configuration, "HOROSCOPE", _logger);

				using var connection = new SqlConnection(connStr);
				await connection.OpenAsync();

				using var command = new SqlCommand("[HOR].[prc_HOR_GetHoroscopePlanets]", connection);
				command.CommandType = System.Data.CommandType.StoredProcedure;
				command.Parameters.AddWithValue("@iMethod", method);
				command.Parameters.AddWithValue("@B_Date", birthDate.Date);

				// ✅ Explicitly create SqlParameter for TIME type with proper precision
				var timeParam = new SqlParameter("@B_Time", SqlDbType.Time, 7);  // TIME(7) precision
				timeParam.Value = birthTime;

				_logger.LogWarning("🔍 DEBUG: Sending to SQL: @B_Time = {Time} (Type: {Type}, SqlDbType: {SqlType})", 
					birthTime, birthTime.GetType().Name, timeParam.SqlDbType);

				command.Parameters.Add(timeParam);

				command.Parameters.AddWithValue("@LNG", languageId);
				command.Parameters.AddWithValue("@iECHO", 0);

				var planets = new List<T>();

				using var reader = await command.ExecuteReaderAsync();
				while (await reader.ReadAsync())
				{
					planets.Add(MapPlanetFromReader<T>(reader));
				}

				_logger.LogInformation("Retrieved {Count} planets using method {Method}", planets.Count, method);
				return planets;
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Error retrieving planets using method {Method}", method);
				throw;
			}
		}

		/// <summary>
		/// Map SqlDataReader to planet model based on type
		/// </summary>
		private T MapPlanetFromReader<T>(SqlDataReader reader) where T : new()
		{
			var planet = new T();

			if (planet is PlanetListItem list)
			{
				list.APN_Symbol = GetSafeString(reader, "APN_Symbol");
				list.APN_Name = GetSafeString(reader, "APN_Name");
				list.ASI_Symbol = GetSafeString(reader, "ASI_Symbol");
				list.str_PlanetCoordinate = GetSafeString(reader, "str_PlanetCoordinate");
				list.ASI_Name = GetSafeString(reader, "ASI_Name");
				list.Direction = GetSafeString(reader, "Direction");
				return (T)(object)list;
			}
			else if (planet is PlanetSmall small)
			{
				small.Date = reader.GetDateTime(reader.GetOrdinal("Date"));
				small.Time = reader.GetTimeSpan(reader.GetOrdinal("Time"));
				small.Longitude_Decimal = reader.GetDecimal(reader.GetOrdinal("Longitude_Decimal"));
				small.str_PlanetCoordinate = GetSafeString(reader, "str_PlanetCoordinate");
				small.APN_Symbol = GetSafeString(reader, "APN_Symbol");
				small.APN_Name = GetSafeString(reader, "APN_Name");
				small.ASI_Symbol = GetSafeString(reader, "ASI_Symbol");
				small.ASI_Name = GetSafeString(reader, "ASI_Name");
				small.Direction = GetSafeString(reader, "Direction");
				small.Coordiname_Degree = GetSafeInt(reader, "Coordiname_Degree");
				small.Coordiname_Minute = GetSafeInt(reader, "Coordiname_Minute");
				small.Coordiname_Second = GetSafeInt(reader, "Coordiname_Second");
				return (T)(object)small;
			}
			else if (planet is PlanetFull full)
			{
				full.Date = reader.GetDateTime(reader.GetOrdinal("Date"));
				full.Time = reader.GetTimeSpan(reader.GetOrdinal("Time"));
				full.JulianDay = reader.GetDecimal(reader.GetOrdinal("JulianDay"));
				full.SideralTime = reader.GetTimeSpan(reader.GetOrdinal("SideralTime"));
				full.Longitude_Decimal = reader.GetDecimal(reader.GetOrdinal("Longitude_Decimal"));
				full.str_PlanetCoordinate = GetSafeString(reader, "str_PlanetCoordinate");
				full.APN_Symbol = GetSafeString(reader, "APN_Symbol");
				full.APN_Name = GetSafeString(reader, "APN_Name");
				full.APN_Number = GetSafeInt(reader, "APN_Number");
				full.ASI_Symbol = GetSafeString(reader, "ASI_Symbol");
				full.ASI_Name = GetSafeString(reader, "ASI_Name");
				full.ASI_Number = GetSafeInt(reader, "ASI_Number");
				full.Direction = GetSafeString(reader, "Direction");
				full.Speed_Decimal = reader.GetDecimal(reader.GetOrdinal("Speed_Decimal"));
				full.Coordiname_Degree = GetSafeInt(reader, "Coordiname_Degree");
				full.Coordiname_Minute = GetSafeInt(reader, "Coordiname_Minute");
				full.Coordiname_Second = GetSafeInt(reader, "Coordiname_Second");
				full.Latitude_Decimal = reader.GetDecimal(reader.GetOrdinal("Latitude_Decimal"));
				full.HouseNumber = HasColumn(reader, "HouseNumber") ? GetSafeInt(reader, "HouseNumber") : 0;
				return (T)(object)full;
			}

			return planet;
		}

		private static bool HasColumn(SqlDataReader reader, string columnName)
		{
			for (int i = 0; i < reader.FieldCount; i++)
			{
				if (reader.GetName(i).Equals(columnName, StringComparison.OrdinalIgnoreCase))
					return true;
			}
			return false;
		}

		private string GetSafeString(SqlDataReader reader, string columnName)
		{
			var ordinal = reader.GetOrdinal(columnName);
			return reader.IsDBNull(ordinal) ? string.Empty : reader.GetString(ordinal);
		}

		private int GetSafeInt(SqlDataReader reader, string columnName)
		{
			var ordinal = reader.GetOrdinal(columnName);
			return reader.IsDBNull(ordinal) ? 0 : reader.GetInt32(ordinal);
		}
	}
}
