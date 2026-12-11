// =============================================================================
// Created: 2024-12-30
// File: RadixService.cs
// Location: /Services/RadixService.cs
// Purpose: Core service for calculating horoscope radix charts using SQL stored procedures
// =============================================================================

using MCA_HOROSCOPE_SC.Models;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Data;
using System.Text.RegularExpressions;
using CityDetails = MCA_HOROSCOPE_CS.Models.CityDetails;
using CitySearchResult = MCA_HOROSCOPE_CS.Models.CitySearchResult;

namespace MCA_HOROSCOPE_CS.Services
{
	public class RadixService
	{
		private readonly IConfiguration _configuration;
		private readonly ILogger<RadixService> _logger;

		public RadixService(IConfiguration configuration, ILogger<RadixService> logger)
		{
			_configuration = configuration;
			_logger = logger;
		}

		/// <summary>
		/// Calculate complete radix chart (houses, planets, aspects)
		/// </summary>
		public async Task<RadixData> CalculateRadixAsync(RadixRequest request)
		{
			_logger.LogInformation("Calculating radix for {City} on {DateTime}",
				request.CityName, request.BirthDateTime);

			var radixData = new RadixData
			{
				Settings = new ChartSettings
				{
					BirthDateTime = request.BirthDateTime,
					CityName = request.CityName,
					HouseSystemType = request.HouseSystemType,
					LanguageCode = request.LanguageId,
					IsDST = request.IsDST
				}
			};

			try
			{
				// Get connection string for MCA_HOROSCOPE database on current machine
				var connStr = MCA_Shared.HELPERS.ConnectionHelper.GetConnectionString(_configuration, "HOROSCOPE", _logger);

				using var connection = new SqlConnection(connStr);
				await connection.OpenAsync();

				// Calculate houses using SQL function (fun_GetHouseCups_PLACIDUS / fun_GetHouseCups_KOCH)
				radixData.Houses = await GetHousesAsync(connection, request);

				// Planets and aspects are not yet available via [HOR].[prc_HOR_RadixData]
				// prc_HOR_GHD_GetHoroscopeData is no longer used for radix retrieval
				radixData.Planets = new List<Planet>();
				radixData.Aspects = new List<Aspect>();

				_logger.LogInformation("Radix calculation completed: {Houses} houses",
					radixData.Houses.Count);

				return radixData;
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Error calculating radix for {City} on {DateTime}",
					request.CityName, request.BirthDateTime);
				throw;
			}
		}

		/// <summary>
		/// Get house cusps using SQL functions (fun_GetHouseCups_PLACIDUS or fun_GetHouseCups_KOCH)
		/// </summary>
		private async Task<List<House>> GetHousesAsync(SqlConnection connection, RadixRequest request)
		{
			_logger.LogWarning("=== GetHousesAsync START: B_Day={BDay}, B_Time={BTime}, Lat={Lat}, Long={Long}, HouseSystemType={HST}, LNG={LNG} ===",
				request.BirthDateTime.Date, request.BirthDateTime.TimeOfDay,
				request.LatitudeDecimal, request.LongitudeDecimal,
				request.HouseSystemType, request.LanguageId);
			var houses = new List<House>();

			using var command = new SqlCommand("HOR.prc_HOR_GHD_GetHoroscopeData", connection)
			{
				CommandType = CommandType.StoredProcedure
			};
			command.Parameters.AddWithValue("@iMethod",         "RADIX");
			command.Parameters.AddWithValue("@B_Day",           request.BirthDateTime.Date);
			command.Parameters.AddWithValue("@B_Time",          request.BirthDateTime.TimeOfDay);
			command.Parameters.AddWithValue("@Lat",             request.LatitudeDecimal  ?? 0);
			command.Parameters.AddWithValue("@Long",            request.LongitudeDecimal ?? 0);
			command.Parameters.AddWithValue("@HouseSystemType", request.HouseSystemType);
			command.Parameters.AddWithValue("@LNG",             request.LanguageId);

			using var reader = await command.ExecuteReaderAsync();
			while (await reader.ReadAsync())
			{
				var longitude         = reader.GetDecimal(reader.GetOrdinal("Longitude"));
				var signName          = reader.GetString(reader.GetOrdinal("ZodiacSign"));
				var signNumber        = reader.GetInt32(reader.GetOrdinal("ZodiacSignNumber"));
				var signSymbol        = $"<img src=\"/IMAGE/HOROSCOPE/ZODIAC/SVG/BOLD/{signNumber}.svg\" width=\"18\" height=\"18\" alt=\"{signName}\" />";
				// Strip the internal font prefix character (everything before the first digit)
				var rawPosition       = reader.GetString(reader.GetOrdinal("FormattedPosition"));
				var firstDigit        = rawPosition.IndexOfAny("0123456789".ToCharArray());
				var formattedPosition = firstDigit > 0 ? rawPosition[firstDigit..].Trim() : rawPosition;

				houses.Add(new House
				{
					HouseNumber       = reader.GetInt32(reader.GetOrdinal("HouseNumber")),
					Longitude         = (double)longitude,
					SignName          = signName,
					SignSymbol        = signSymbol,
					SignNumber        = signNumber,
					FormattedPosition = formattedPosition
				});
			}

			_logger.LogInformation("=== GetHousesAsync END: {Count} houses ===", houses.Count);
			return houses;
		}

		/// <summary>
		/// Calculate zodiac sign number from longitude (0-360 degrees)
		/// Each sign spans 30 degrees: Aries=1, Taurus=2, etc.
		/// </summary>
		private int GetSignNumberFromLongitude(double longitude)
		{
			return ((int)(longitude / 30.0) % 12) + 1;
		}

		/// <summary>
		/// Format position string with leading zeros for degrees, minutes, and seconds
		/// Example: "♈ 5° 40' 21"" becomes "♈ 05° 40' 21""
		/// </summary>
		private string FormatPositionWithLeadingZeros(string position)
		{
			if (string.IsNullOrWhiteSpace(position))
				return position;

			try
			{
				// Match pattern with optional spaces: symbol + degrees° minutes' seconds"
				// Example: "♈ 5° 40' 21"" or "♈ 5°40'21""
				var match = System.Text.RegularExpressions.Regex.Match(
					position,
					@"^(.*?)(\d+)°\s*(\d+)'\s*(\d+)""(.*)$"
				);

				if (match.Success)
				{
					var prefix = match.Groups[1].Value;  // Sign symbol + space
					var degrees = int.Parse(match.Groups[2].Value);
					var minutes = int.Parse(match.Groups[3].Value);
					var seconds = int.Parse(match.Groups[4].Value);
					var suffix = match.Groups[5].Value;  // Anything after

					// Format with leading zeros (2 digits) and preserve original spacing
					return $"{prefix}{degrees:D2}° {minutes:D2}' {seconds:D2}\"{suffix}";
				}

				return position; // Return original if pattern doesn't match
			}
			catch (Exception ex)
			{
				_logger.LogWarning(ex, "Failed to format position with leading zeros: {Position}", position);
				return position; // Return original on error
			}
		}


		/// <summary>
		/// Normalizes SVG XML from the database so it scales via CSS.
		/// Replaces fixed width/height attributes with a viewBox derived from those values,
		/// and sets width/height to 100% so the parent container controls the size.
		/// </summary>
		private static string NormalizeSvg(string svg)
		{
			if (string.IsNullOrWhiteSpace(svg)) return svg;
			if (svg.Contains("viewBox")) return svg;

			var wMatch = Regex.Match(svg, @"width=""(\d+(?:\.\d+)?)(?:px)?""");
			var hMatch = Regex.Match(svg, @"height=""(\d+(?:\.\d+)?)(?:px)?""");

			if (!wMatch.Success || !hMatch.Success) return svg;

			var w = wMatch.Groups[1].Value;
			var h = hMatch.Groups[1].Value;

			// Replace both width and height in one pass, insert viewBox before width
			svg = svg
				.Replace(wMatch.Value, $"viewBox=\"0 0 {w} {h}\" width=\"100%\"")
				.Replace(hMatch.Value, "height=\"100%\"");

			return svg;
		}

		/// <summary>
		/// Search for cities by name using prc_GetCityTimeDetails with GET_CITY_LIST method
		/// </summary>
		public async Task<List<CitySearchResult>> SearchCitiesAsync(string cityName, DateTime birthDate)
		{
			_logger.LogInformation("Searching cities for: {CityName}", cityName);

			var cities = new List<CitySearchResult>();

			try
			{
				var connStr = MCA_Shared.HELPERS.ConnectionHelper.GetConnectionString(_configuration, "HOROSCOPE", _logger);
				using var connection = new SqlConnection(connStr);
				await connection.OpenAsync();

				using var command = new SqlCommand("DAT.prc_GetCityTimeDetails", connection)
				{
					CommandType = CommandType.StoredProcedure
				};

				command.Parameters.AddWithValue("@iMethod", "GET_CITY_LIST");
				command.Parameters.AddWithValue("@CityName", cityName);
				command.Parameters.AddWithValue("@BirthDate", birthDate);

				using var reader = await command.ExecuteReaderAsync();

				while (await reader.ReadAsync())
				{
					cities.Add(new CitySearchResult
					{
						WCC_ID = reader.GetInt32(reader.GetOrdinal("WCC_ID")),
						IsoCode2 = reader.GetString(reader.GetOrdinal("ISO2")),
						IsoCode3 = reader.GetString(reader.GetOrdinal("ISO3")),
						Country = reader.GetString(reader.GetOrdinal("Country")),
						City = reader.GetString(reader.GetOrdinal("City")),
						RegionName = reader.IsDBNull(reader.GetOrdinal("RegionName"))
							? null
							: reader.GetString(reader.GetOrdinal("RegionName")),
						Lat_NS = reader.GetString(reader.GetOrdinal("Lat_NS")),
						Lat = Convert.ToDecimal(reader.GetValue(reader.GetOrdinal("Lat"))),
						Long_EW = reader.GetString(reader.GetOrdinal("Long_EW")),
						Long = Convert.ToDecimal(reader.GetValue(reader.GetOrdinal("Long")))
					});
				}

				_logger.LogInformation("Found {Count} cities matching '{CityName}'", cities.Count, cityName);
				return cities;
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Error searching cities for: {CityName}", cityName);
				throw;
			}
		}

		/// <summary>
		/// Get detailed city information using prc_GetCityTimeDetails with GET_CITY_DETAILS method
		/// </summary>
		public async Task<CityDetails> GetCityDetailsAsync(int wccId, DateTime birthDate)
		{
			return await GetCityDetailsAsync(wccId, birthDate, null, null, null);
		}

		/// <summary>
		/// Get detailed city information with manual coordinates (for Sidereal Time calculation)
		/// </summary>
		public async Task<CityDetails> GetCityDetailsAsync(int wccId, DateTime birthDate, decimal? manualLat, decimal? manualLong, string? manualISO2)
		{
			_logger.LogInformation("Getting city details for WCC_ID: {WccId}, BirthDate: {BirthDate}, ManualLat: {Lat}, ManualLong: {Long}",
				wccId, birthDate, manualLat, manualLong);

			try
			{
				var connStr = MCA_Shared.HELPERS.ConnectionHelper.GetConnectionString(_configuration, "HOROSCOPE", _logger);
				using var connection = new SqlConnection(connStr);
				await connection.OpenAsync();

				using var command = new SqlCommand("DAT.prc_GetCityTimeDetails", connection)
				{
					CommandType = CommandType.StoredProcedure
				};

				// Input parameters - use EXACT method name from working SP
				command.Parameters.AddWithValue("@iMethod", "GET_SINGLE_DETAILS");
				command.Parameters.AddWithValue("@WCC_ID", wccId == 0 ? DBNull.Value : wccId);
				command.Parameters.AddWithValue("@BirthDate", birthDate.Date);
				command.Parameters.AddWithValue("@BirthTime", birthDate.TimeOfDay != TimeSpan.Zero ? birthDate.TimeOfDay : new TimeSpan(12, 0, 0));

				// Output parameters - match EXACT SP parameter names (NO underscore in WCCIDOut!)
				var wccIdOut = command.Parameters.Add("@WCCIDOut", SqlDbType.Int);
				wccIdOut.Direction = ParameterDirection.Output;

				var isoCode2Out = command.Parameters.Add("@ISO2Out", SqlDbType.Char, 2);
				isoCode2Out.Direction = ParameterDirection.Output;

				var isoCode3Out = command.Parameters.Add("@ISO3Out", SqlDbType.Char, 3);
				isoCode3Out.Direction = ParameterDirection.Output;

				var countryOut = command.Parameters.Add("@CountryOut", SqlDbType.NVarChar, 100);
				countryOut.Direction = ParameterDirection.Output;

				var cityOut = command.Parameters.Add("@CityOut", SqlDbType.NVarChar, 100);
				cityOut.Direction = ParameterDirection.Output;

				var regionOut = command.Parameters.Add("@RegionOut", SqlDbType.NVarChar, 100);
				regionOut.Direction = ParameterDirection.Output;

				var latNsOut = command.Parameters.Add("@LatNSOut", SqlDbType.Char, 1);
				latNsOut.Direction = ParameterDirection.Output;

				var latDmsOut = command.Parameters.Add("@LatDMSOut", SqlDbType.NVarChar, 50);
				latDmsOut.Direction = ParameterDirection.Output;

				var manualLatParam = command.Parameters.Add("@ManualLat", SqlDbType.Decimal);
				manualLatParam.Direction = ParameterDirection.InputOutput;
				manualLatParam.Precision = 18;
				manualLatParam.Scale = 10;
				manualLatParam.Value = manualLat.HasValue ? (object)manualLat.Value : DBNull.Value;

				var longEwOut = command.Parameters.Add("@LongEWOut", SqlDbType.Char, 1);
				longEwOut.Direction = ParameterDirection.Output;

				var longDmsOut = command.Parameters.Add("@LongDMSOut", SqlDbType.NVarChar, 50);
				longDmsOut.Direction = ParameterDirection.Output;

				var manualLongParam = command.Parameters.Add("@ManualLong", SqlDbType.Decimal);
				manualLongParam.Direction = ParameterDirection.InputOutput;
				manualLongParam.Precision = 18;
				manualLongParam.Scale = 10;
				manualLongParam.Value = manualLong.HasValue ? (object)manualLong.Value : DBNull.Value;

				// Add ManualISO2 parameter (required by SP!)
				command.Parameters.AddWithValue("@ManualISO2", string.IsNullOrEmpty(manualISO2) ? DBNull.Value : manualISO2);

				var utGmtOut = command.Parameters.Add("@UTGMTOut", SqlDbType.DateTime);
				utGmtOut.Direction = ParameterDirection.Output;

				var siderealHrsOut = command.Parameters.Add("@SiderealHrsOut", SqlDbType.Decimal);
				siderealHrsOut.Direction = ParameterDirection.Output;

				var standardOffOut = command.Parameters.Add("@StandardOffOut", SqlDbType.Decimal);
				standardOffOut.Direction = ParameterDirection.Output;

				var dstOffsetOut = command.Parameters.Add("@DSTOffsetOut", SqlDbType.Decimal);
				dstOffsetOut.Direction = ParameterDirection.Output;

				await command.ExecuteNonQueryAsync();

				// DEBUG: Log raw output parameter values
				_logger.LogInformation("[DEBUG] Raw SP output - SiderealHrsOut: {Sidereal}", siderealHrsOut.Value);

				var cityDetails = new CityDetails
				{
					WCC_ID = wccIdOut.Value != DBNull.Value ? (int)wccIdOut.Value : 0,
					IsoCode2 = isoCode2Out.Value?.ToString()?.Trim() ?? string.Empty,
					IsoCode3 = isoCode3Out.Value?.ToString()?.Trim() ?? string.Empty,
					Country = countryOut.Value?.ToString() ?? string.Empty,
					City = cityOut.Value?.ToString() ?? string.Empty,
					Region = regionOut.Value == DBNull.Value ? null : regionOut.Value?.ToString(),
					Lat_NS = latNsOut.Value?.ToString()?.Trim() ?? string.Empty,
					LatDMS = latDmsOut.Value?.ToString() ?? string.Empty,
					Lat = manualLatParam.Value != DBNull.Value ? (decimal)manualLatParam.Value : 0m,
					Long_EW = longEwOut.Value?.ToString()?.Trim() ?? string.Empty,
					LongDMS = longDmsOut.Value?.ToString() ?? string.Empty,
					Long = manualLongParam.Value != DBNull.Value ? (decimal)manualLongParam.Value : 0m,
					UT_GMT = utGmtOut.Value != DBNull.Value ? (DateTime)utGmtOut.Value : DateTime.MinValue,
					SiderealHrs = siderealHrsOut.Value != DBNull.Value ? (decimal)siderealHrsOut.Value : 0m,
					StandardOffset = standardOffOut.Value != DBNull.Value ? (decimal)standardOffOut.Value : 0m,
					DSTOffset = dstOffsetOut.Value != DBNull.Value ? (decimal)dstOffsetOut.Value : 0m
				};

				_logger.LogInformation("Retrieved city details - SiderealHrs={Sidereal}", cityDetails.SiderealHrs);

				return cityDetails;
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Error getting city details for WCC_ID: {WccId}", wccId);
				throw;
			}
		}

		/// <summary>
		/// Calculate precise Sidereal Time using prc_CheckSiderialTime
		/// Uses Zero Hour ephemeris data and Obliquity corrections
		/// </summary>
		public async Task<decimal> CalculateSiderealTimeAsync(
			DateTime birthDate,
			TimeSpan birthTime,
			decimal longitude,
			decimal timezoneOffset)
		{
			_logger.LogInformation("Calculating Sidereal Time: Date={Date}, Time={Time}, Long={Long}, Offset={Offset}",
				birthDate, birthTime, longitude, timezoneOffset);

			try
			{
				var connStr = MCA_Shared.HELPERS.ConnectionHelper.GetConnectionString(_configuration, "HOROSCOPE", _logger);
				using var connection = new SqlConnection(connStr);
				await connection.OpenAsync();

				using var command = new SqlCommand("DAT.prc_CheckSiderialTime", connection)
				{
					CommandType = CommandType.StoredProcedure
				};

				command.Parameters.AddWithValue("@BirthDate", birthDate.Date);
				command.Parameters.AddWithValue("@BirthTime", birthTime);
				command.Parameters.AddWithValue("@Longitude", longitude);
				command.Parameters.AddWithValue("@Offset", timezoneOffset);

				using var reader = await command.ExecuteReaderAsync();
				if (await reader.ReadAsync())
				{
					var sidereal = reader.GetDecimal(reader.GetOrdinal("Final_Sidereal_LST"));
					_logger.LogInformation("✅ Sidereal Time calculated: {Sidereal} hours", sidereal);
					return sidereal;
				}

				_logger.LogWarning("⚠️ No result from prc_CheckSiderialTime");
				return 0m;
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Error calculating Sidereal Time");
				throw;
			}
		}

		/// <summary>
		/// Calculate planet positions for a given URD_ID (UserRadixData)
		/// Calls stored procedure: [HOR].[prc_HOR_CalculatePlanets]
		/// 
		/// Uses EXACT sidereal time difference in SECONDS:
		/// 1. Get URD_SiderealTime (birth) and convert to seconds
		/// 2. Get Ephemeris SiderealTime at 00:00 and convert to seconds
		/// 3. Calculate difference: @SidGMTasSeconds
		/// 4. Position = Position_00h + (Speed / 86400) × @SidGMTasSeconds
		/// 
		/// This handles retrograde motion automatically (negative speed)
		/// </summary>
		public async Task<List<MCA_HOROSCOPE_CS.Models.UserHoroscopePlanet>> CalculatePlanetsAsync(
			int urdId,
			DateTime birthDate,
			TimeSpan birthTime,
			int htyNumber  = 1,
			int languageId = 1)
		{
			_logger.LogInformation("Calculating planets via PLANETS_FULL for URD_ID={UrdId}, Date={Date}, Time={Time}",
				urdId, birthDate.ToShortDateString(), birthTime);

			var planets = new List<MCA_HOROSCOPE_CS.Models.UserHoroscopePlanet>();

			try
			{
				var connStr = MCA_Shared.HELPERS.ConnectionHelper.GetConnectionString(_configuration, "HOROSCOPE", _logger);
				using var connection = new SqlConnection(connStr);
				await connection.OpenAsync();

				// Stap 1: bereken en sla planeten op via PLANETS_FULL
				using (var calcCommand = new SqlCommand("HOR.prc_HOR_GetHoroscopePlanets", connection)
				{
					CommandType    = CommandType.StoredProcedure,
					CommandTimeout = 60
				})
				{
					calcCommand.Parameters.AddWithValue("@iMethod",    "PLANETS_FULL");
					calcCommand.Parameters.AddWithValue("@URD_ID",     urdId);
					calcCommand.Parameters.AddWithValue("@HTY_Number", htyNumber);
					calcCommand.Parameters.AddWithValue("@B_Date",     birthDate.Date);
					calcCommand.Parameters.AddWithValue("@B_Time",     birthTime.ToString(@"hh\:mm"));
					calcCommand.Parameters.AddWithValue("@LNG",        languageId);
					calcCommand.Parameters.AddWithValue("@iECHO",      0);
					await calcCommand.ExecuteNonQueryAsync();
				}

				_logger.LogInformation("PLANETS_FULL completed, reading saved planets for URD_ID={UrdId}", urdId);

				// Stap 2: lees opgeslagen planeten terug via GET_SAVED_PLANETS
				using var readCommand = new SqlCommand("HOR.prc_HOR_GetHoroscopePlanets", connection)
				{
					CommandType    = CommandType.StoredProcedure,
					CommandTimeout = 60
				};
				readCommand.Parameters.AddWithValue("@iMethod", "GET_SAVED_PLANETS");
				readCommand.Parameters.AddWithValue("@URD_ID",  urdId);
				readCommand.Parameters.AddWithValue("@LNG",     languageId);
				readCommand.Parameters.AddWithValue("@iECHO",   0);

				using var reader = await readCommand.ExecuteReaderAsync();

				while (await reader.ReadAsync())
				{
					var planet = new MCA_HOROSCOPE_CS.Models.UserHoroscopePlanet
					{
						UHP_APN_Number            = reader.IsDBNull(reader.GetOrdinal("UHP_APN_Number"))            ? null : reader.GetInt32(reader.GetOrdinal("UHP_APN_Number")),
						UHP_ASI_Number            = reader.IsDBNull(reader.GetOrdinal("UHP_ASI_Number"))            ? null : reader.GetInt32(reader.GetOrdinal("UHP_ASI_Number")),
						UHP_Longitude_Decimal     = reader.IsDBNull(reader.GetOrdinal("UHP_Longitude_Decimal"))     ? null : reader.GetDecimal(reader.GetOrdinal("UHP_Longitude_Decimal")),
						UHP_Latitude_Decimal      = reader.IsDBNull(reader.GetOrdinal("UHP_Latitude_Decimal"))      ? null : reader.GetDecimal(reader.GetOrdinal("UHP_Latitude_Decimal")),
						UHP_str_PlanetCoordinate  = reader.IsDBNull(reader.GetOrdinal("UHP_str_PlanetCoordinate"))  ? null : reader.GetString(reader.GetOrdinal("UHP_str_PlanetCoordinate")),
						UHP_Direction             = reader.IsDBNull(reader.GetOrdinal("UHP_Direction"))             ? null : reader.GetString(reader.GetOrdinal("UHP_Direction")),
						UHP_Speed_Decimal         = reader.IsDBNull(reader.GetOrdinal("UHP_Speed_Decimal"))         ? null : reader.GetDecimal(reader.GetOrdinal("UHP_Speed_Decimal")),
						PlanetName                = reader.IsDBNull(reader.GetOrdinal("APN_Name"))                  ? null : reader.GetString(reader.GetOrdinal("APN_Name")),
						PlanetSymbol              = reader.IsDBNull(reader.GetOrdinal("APN_Symbol"))                ? null : reader.GetString(reader.GetOrdinal("APN_Symbol")),
						SignName                  = reader.IsDBNull(reader.GetOrdinal("ASI_Name"))                  ? null : reader.GetString(reader.GetOrdinal("ASI_Name")),
						SignSymbol                = reader.IsDBNull(reader.GetOrdinal("ASI_Symbol"))                ? null : reader.GetString(reader.GetOrdinal("ASI_Symbol")),
						HouseNumber               = reader.IsDBNull(reader.GetOrdinal("House_Number"))              ? null : reader.GetInt32(reader.GetOrdinal("House_Number")),
					};

					planets.Add(planet);
				}

				await reader.CloseAsync();

				_logger.LogInformation("✅ Calculated {Count} planets for URD_ID={UrdId}", planets.Count, urdId);

				// Koppel naam (taalspecifiek) en SVG via HOR.prc_HOR_GetHoroscopePlanets GET_SVG_PLANET_LIST
					_logger.LogWarning("=== CalculatePlanetsAsync: koppelen SVG+naam met languageId={LanguageId} ===", languageId);
					var planetData = await GetPlanetSvgsAsync(connection, languageId);
				foreach (var planet in planets)
				{
					if (planet.UHP_APN_Number.HasValue &&
						planetData.TryGetValue(planet.UHP_APN_Number.Value, out var data))
					{
						planet.PlanetName   = data.Name;
						planet.PlanetSvgXml = data.SvgXml;
					}
				}

				return planets;
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Error calculating planets for URD_ID={UrdId}", urdId);
				throw;
			}
		}

		/// <summary>
		/// Get planet names and SVG images via HOR.prc_HOR_GetHoroscopePlanets (@iMethod = 'GET_SVG_PLANET_LIST')
		/// Returns a dictionary keyed by PLI_Number (planet number)
		/// </summary>
		private async Task<Dictionary<int, (string Name, string SvgXml)>> GetPlanetSvgsAsync(SqlConnection connection, int languageId = 1)
		{
			_logger.LogWarning("=== GetPlanetSvgsAsync START: languageId={LanguageId} ===", languageId);

			var result = new Dictionary<int, (string, string)>();

			using var command = new SqlCommand("HOR.prc_HOR_GetHoroscopePlanets", connection)
			{
				CommandType = CommandType.StoredProcedure
			};
			command.Parameters.AddWithValue("@iMethod", "GET_SVG_PLANET_LIST");
			command.Parameters.AddWithValue("@LNG",     languageId);

			using var reader = await command.ExecuteReaderAsync();
			while (await reader.ReadAsync())
			{
				var number = reader.GetInt32(reader.GetOrdinal("PLI_Number"));
				var name   = reader.IsDBNull(reader.GetOrdinal("PLN_Name"))    ? string.Empty : reader.GetString(reader.GetOrdinal("PLN_Name")).Trim();
				var svg    = reader.IsDBNull(reader.GetOrdinal("PLI_SVG_XML")) ? string.Empty : reader.GetString(reader.GetOrdinal("PLI_SVG_XML"));
				result[number] = (name, svg);

				_logger.LogWarning("  Planet #{Number}: Name='{Name}'", number, name);
			}

			_logger.LogWarning("=== GetPlanetSvgsAsync END: {Count} planets loaded ===", result.Count);

			return result;
		}

		/// <summary>
		/// Get house/sign SVG images via HOR.prc_HOR_GetHoroscopePlanets (@iMethod = 'GET_SVG_HOUSE_LIST')
		/// Returns a dictionary keyed by ASI_Number (sign number 1-12)
		/// </summary>
		public async Task<Dictionary<int, (string Name, string SvgXml)>> GetHouseSvgsAsync(int languageId = 1)
		{
			var result = new Dictionary<int, (string, string)>();

			var connStr = MCA_Shared.HELPERS.ConnectionHelper.GetConnectionString(_configuration, "HOROSCOPE", _logger);
			using var connection = new SqlConnection(connStr);
			await connection.OpenAsync();

			using var command = new SqlCommand("HOR.prc_HOR_GetHoroscopePlanets", connection)
			{
				CommandType = CommandType.StoredProcedure
			};
			command.Parameters.AddWithValue("@iMethod", "GET_SVG_HOUSE_LIST");
			command.Parameters.AddWithValue("@LNG",     languageId);

			using var reader = await command.ExecuteReaderAsync();
			while (await reader.ReadAsync())
			{
				var number = reader.GetInt32(reader.GetOrdinal("ASI_Number"));
				var name   = reader.IsDBNull(reader.GetOrdinal("ASI_Name"))   ? string.Empty : reader.GetString(reader.GetOrdinal("ASI_Name"));
				var svg    = reader.IsDBNull(reader.GetOrdinal("HLI_SVG_XML")) ? string.Empty : reader.GetString(reader.GetOrdinal("HLI_SVG_XML"));
				result[number] = (name, svg);
			}

			return result;
		}

		/// <summary>
		/// Format planet position within sign (e.g., "15° 23' 45"")
		/// </summary>
		private string FormatPlanetPosition(decimal positionInSign)
		{
			int degrees = (int)positionInSign;
			decimal minutesDecimal = (positionInSign - degrees) * 60;
			int minutes = (int)minutesDecimal;
			decimal secondsDecimal = (minutesDecimal - minutes) * 60;
			int seconds = (int)Math.Round(secondsDecimal);

			// Handle rounding overflow
			if (seconds >= 60)
			{
				seconds = 0;
				minutes++;
			}
			if (minutes >= 60)
			{
				minutes = 0;
				degrees++;
			}

			return $"{degrees}° {minutes}' {seconds}\"";
		}
	}
}
