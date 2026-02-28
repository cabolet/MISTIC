// =============================================================================
// Created: 2025-01-07
// File: HoroscopeService.cs
// Location: /Services/HoroscopeService.cs
// Purpose: Service for saving horoscope data (houses, planets, aspects)
// =============================================================================

using MCA_HOROSCOPE_SC.Models;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Data;

namespace MCA_HOROSCOPE_CS.Services
{
	public class HoroscopeService
	{
		private readonly IConfiguration _configuration;
		private readonly ILogger<HoroscopeService> _logger;

		public HoroscopeService(IConfiguration configuration, ILogger<HoroscopeService> logger)
		{
			_configuration = configuration;
			_logger = logger;
		}

		/// <summary>
		/// Save houses (radix) data to database
		/// </summary>
		public async Task<int> SaveHousesAsync(int urdId, List<House> houses, int languageId)
		{
			_logger.LogInformation("Saving {Count} houses for URD_ID: {UrdId}", houses.Count, urdId);

			try
			{
				var connStr = MCA_Shared.HELPERS.ConnectionHelper.GetConnectionString(_configuration, "HOROSCOPE", _logger);

				using var connection = new SqlConnection(connStr);
				await connection.OpenAsync();

				using var command = new SqlCommand("[HOR].[prc_HOR_SaveUserHoroscopeData]", connection);
				command.CommandType = CommandType.StoredProcedure;
				command.Parameters.AddWithValue("@iMethod", "RADIX");
				command.Parameters.AddWithValue("@URD_ID", urdId);
				command.Parameters.AddWithValue("@LNG", languageId);

				// Create DataTable for houses
				var housesTable = new DataTable();
				housesTable.Columns.Add("UHR_House_Number", typeof(int));
				housesTable.Columns.Add("UHR_ASI_Number", typeof(int));
				housesTable.Columns.Add("UHR_str_PlanetCoordinate", typeof(string));
				housesTable.Columns.Add("UHR_Longitude_Decimal", typeof(decimal));
				housesTable.Columns.Add("UHR_Latitude_Decimal", typeof(decimal));

				foreach (var house in houses)
				{
					housesTable.Rows.Add(
						house.HouseNumber,
						house.SignNumber,
						house.FormattedPosition,
						(decimal)house.Longitude,
						0m  // Latitude = 0 for houses (ecliptic positions)
					);
				}

				// Add TVP parameter
				var tvpParam = command.Parameters.AddWithValue("@Houses", housesTable);
				tvpParam.SqlDbType = SqlDbType.Structured;
				tvpParam.TypeName = "[HOR].[typ_HOR_UHR_UserHoroscopeRadix]";

				// Empty planets parameter (not used for RADIX)
				var emptyPlanets = new DataTable();
				emptyPlanets.Columns.Add("UHP_APN_Number", typeof(int));
				emptyPlanets.Columns.Add("UHP_ASI_Number", typeof(int));
				emptyPlanets.Columns.Add("UHP_str_PlanetCoordinate", typeof(string));
				emptyPlanets.Columns.Add("UHP_Direction", typeof(string));
				emptyPlanets.Columns.Add("UHP_Speed_Decimal", typeof(decimal));
				emptyPlanets.Columns.Add("UHP_Longitude_Decimal", typeof(decimal));
				emptyPlanets.Columns.Add("UHP_Latitude_Decimal", typeof(decimal));
				emptyPlanets.Columns.Add("UHP_Coordiname_Degree", typeof(int));
				emptyPlanets.Columns.Add("UHP_Coordiname_Minute", typeof(int));
				emptyPlanets.Columns.Add("UHP_Coordiname_Second", typeof(decimal));
				var planetsParam = command.Parameters.AddWithValue("@Planets", emptyPlanets);
				planetsParam.SqlDbType = SqlDbType.Structured;
				planetsParam.TypeName = "[HOR].[typ_HOR_UHP_UserHoroscopePlanets]";

				// Add return value parameter
				var returnParam = command.Parameters.Add("@ReturnValue", SqlDbType.Int);
				returnParam.Direction = ParameterDirection.ReturnValue;

				await command.ExecuteNonQueryAsync();

				var rowsAffected = (int)returnParam.Value;
				_logger.LogInformation("Saved {Rows} houses for URD_ID: {UrdId}", rowsAffected, urdId);

				return rowsAffected;
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Error saving houses for URD_ID: {UrdId}. SQL Error: {Message}", urdId, ex.Message);

				// Log SqlException details if available
				if (ex is SqlException sqlEx)
				{
					_logger.LogError("SQL Error Number: {Number}, State: {State}, Procedure: {Procedure}", 
						sqlEx.Number, sqlEx.State, sqlEx.Procedure);
				}

				throw;
			}
		}

		/// <summary>
		/// Save planets data to database
		/// </summary>
		public async Task<int> SavePlanetsAsync(int urdId, List<PlanetFull> planets, int languageId)
		{
			_logger.LogInformation("Saving {Count} planets for URD_ID: {UrdId}", planets.Count, urdId);

			try
			{
				var connStr = MCA_Shared.HELPERS.ConnectionHelper.GetConnectionString(_configuration, "HOROSCOPE", _logger);

				using var connection = new SqlConnection(connStr);
				await connection.OpenAsync();

				using var command = new SqlCommand("[HOR].[prc_HOR_SaveUserHoroscopeData]", connection);
				command.CommandType = CommandType.StoredProcedure;
				command.Parameters.AddWithValue("@iMethod", "PLANETS");
				command.Parameters.AddWithValue("@URD_ID", urdId);
				command.Parameters.AddWithValue("@LNG", languageId);

				// Empty houses parameter (not used for PLANETS)
				var emptyHouses = new DataTable();
				emptyHouses.Columns.Add("UHR_House_Number", typeof(int));
				emptyHouses.Columns.Add("UHR_ASI_Number", typeof(int));
				emptyHouses.Columns.Add("UHR_str_PlanetCoordinate", typeof(string));
				emptyHouses.Columns.Add("UHR_Longitude_Decimal", typeof(decimal));
				emptyHouses.Columns.Add("UHR_Latitude_Decimal", typeof(decimal));
				var housesParam = command.Parameters.AddWithValue("@Houses", emptyHouses);
				housesParam.SqlDbType = SqlDbType.Structured;
				housesParam.TypeName = "[HOR].[typ_HOR_UHR_UserHoroscopeRadix]";

				// Create DataTable for planets
				var planetsTable = new DataTable();
				planetsTable.Columns.Add("UHP_APN_Number", typeof(int));
				planetsTable.Columns.Add("UHP_ASI_Number", typeof(int));
				planetsTable.Columns.Add("UHP_str_PlanetCoordinate", typeof(string));
				planetsTable.Columns.Add("UHP_Direction", typeof(string));
				planetsTable.Columns.Add("UHP_Speed_Decimal", typeof(decimal));
				planetsTable.Columns.Add("UHP_Longitude_Decimal", typeof(decimal));
				planetsTable.Columns.Add("UHP_Latitude_Decimal", typeof(decimal));
				planetsTable.Columns.Add("UHP_Coordiname_Degree", typeof(int));
				planetsTable.Columns.Add("UHP_Coordiname_Minute", typeof(int));
				planetsTable.Columns.Add("UHP_Coordiname_Second", typeof(decimal));

				foreach (var planet in planets)
				{
					_logger.LogInformation("Adding planet: APN={APN}, ASI={ASI}, Coord={Coord}, Dir={Dir}, Long={Long}, Lat={Lat}",
						planet.APN_Number, planet.ASI_Number, planet.str_PlanetCoordinate, 
						planet.Direction, planet.Longitude_Decimal, planet.Latitude_Decimal);

					planetsTable.Rows.Add(
						planet.APN_Number,
						planet.ASI_Number,
						planet.str_PlanetCoordinate,
						planet.Direction,
						planet.Speed_Decimal,
						planet.Longitude_Decimal,
						planet.Latitude_Decimal,  // ✅ Include latitude from ephemeris
						planet.Coordiname_Degree,
						planet.Coordiname_Minute,
						planet.Coordiname_Second
					);
				}

				_logger.LogWarning("⚠️ About to execute SP with @iMethod='PLANETS', @URD_ID={UrdId}, @LNG={Lng}, Planets count={Count}",
					urdId, languageId, planetsTable.Rows.Count);

				// Add TVP parameter
				var tvpParam = command.Parameters.AddWithValue("@Planets", planetsTable);
				tvpParam.SqlDbType = SqlDbType.Structured;
				tvpParam.TypeName = "[HOR].[typ_HOR_UHP_UserHoroscopePlanets]";

				// Add return value parameter
				var returnParam = command.Parameters.Add("@ReturnValue", SqlDbType.Int);
				returnParam.Direction = ParameterDirection.ReturnValue;

				await command.ExecuteNonQueryAsync();

				var rowsAffected = (int)returnParam.Value;
				_logger.LogWarning("⚠️ SP returned @ReturnValue = {Rows} for URD_ID: {UrdId}", rowsAffected, urdId);

				if (rowsAffected <= 0)
				{
					_logger.LogError("❌ NO ROWS SAVED! Check if SP IF statement has correct @iMethod check!");
				}

				_logger.LogInformation("Saved {Rows} planets for URD_ID: {UrdId}", rowsAffected, urdId);

				return rowsAffected;
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Error saving planets for URD_ID: {UrdId}. SQL Error: {Message}", urdId, ex.Message);

				// Log SqlException details if available
				if (ex is SqlException sqlEx)
				{
					_logger.LogError("SQL Error Number: {Number}, State: {State}, Procedure: {Procedure}", 
						sqlEx.Number, sqlEx.State, sqlEx.Procedure);
				}

				throw;
			}
		}
	}
}
