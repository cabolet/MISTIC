// =============================================================================
// Created: 2024-12-30
// File: RadixService.cs
// Location: /Services/RadixService.cs
// Purpose: Core service for calculating horoscope radix charts using SQL stored procedures
// =============================================================================

using MCA_Horoscope_Web.Models;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Data;

namespace MCA_Horoscope_Web.Services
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
                    LanguageCode = request.LanguageCode,
                    IsDST = request.IsDST
                }
            };

            try
            {
                // Get connection string for MCA_HOROSCOPE database on current machine
                var connStr = MCA_Shared.HELPERS.ConnectionHelper.GetConnectionString(_configuration, "HOROSCOPE", _logger);

                using var connection = new SqlConnection(connStr);
                await connection.OpenAsync();

                // Calculate houses, planets, and aspects
                radixData.Houses = await GetHousesAsync(connection, request);
                radixData.Planets = await GetPlanetsAsync(connection, request);
                radixData.Aspects = await GetAspectsAsync(connection, request);

                _logger.LogInformation("Radix calculation completed: {Houses} houses, {Planets} planets, {Aspects} aspects",
                    radixData.Houses.Count, radixData.Planets.Count, radixData.Aspects.Count);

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
        /// Get house cusps using prc_HOR_GetHoroscopeData
        /// </summary>
        private async Task<List<House>> GetHousesAsync(SqlConnection connection, RadixRequest request)
        {
            var houses = new List<House>();

            using var command = new SqlCommand("HOR.prc_HOR_GetHoroscopeData", connection)
            {
                CommandType = CommandType.StoredProcedure
            };

            command.Parameters.AddWithValue("@iMethod", "RADIX");
            command.Parameters.AddWithValue("@BirthDay", request.BirthDateTime);
            command.Parameters.AddWithValue("@CityName", request.CityName);
            command.Parameters.AddWithValue("@HouseSystemType", request.HouseSystemType);
            command.Parameters.AddWithValue("@IsDST", request.IsDST);
            command.Parameters.AddWithValue("@LNG", request.LanguageCode);

            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                houses.Add(new House
                {
                    HouseNumber = reader.GetInt32(reader.GetOrdinal("HouseNumber")),
                    Longitude = reader.GetDouble(reader.GetOrdinal("HouseCuspLongitude")),
                    SignName = reader.GetString(reader.GetOrdinal("SignName")),
                    SignSymbol = reader.GetString(reader.GetOrdinal("SignSymbol")),
                    SignNumber = reader.GetInt32(reader.GetOrdinal("SignNumber")),
                    FormattedPosition = reader.GetString(reader.GetOrdinal("FormattedPosition"))
                });
            }

            return houses;
        }

        /// <summary>
        /// Get planet positions using prc_HOR_GetHoroscopeData with GET_PLANETS method
        /// </summary>
        private async Task<List<Planet>> GetPlanetsAsync(SqlConnection connection, RadixRequest request)
        {
            var planets = new List<Planet>();

            using var command = new SqlCommand("HOR.prc_HOR_GetHoroscopeData", connection)
            {
                CommandType = CommandType.StoredProcedure
            };

            command.Parameters.AddWithValue("@iMethod", "GET_PLANETS");
            command.Parameters.AddWithValue("@BirthDay", request.BirthDateTime);
            command.Parameters.AddWithValue("@CityName", request.CityName);
            command.Parameters.AddWithValue("@HouseSystemType", request.HouseSystemType);
            command.Parameters.AddWithValue("@IsDST", request.IsDST);
            command.Parameters.AddWithValue("@LNG", request.LanguageCode);

            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                var speed = reader.GetDouble(reader.GetOrdinal("Speed"));
                var isRetrograde = speed < 0;

                planets.Add(new Planet
                {
                    PlanetNumber = reader.GetInt32(reader.GetOrdinal("PlanetNumber")),
                    PlanetName = reader.GetString(reader.GetOrdinal("PlanetName")),
                    PlanetSymbol = reader.GetString(reader.GetOrdinal("PlanetSymbol")),
                    Longitude = reader.GetDouble(reader.GetOrdinal("Longitude")),
                    SignName = reader.GetString(reader.GetOrdinal("ZodiacSign")),
                    SignSymbol = reader.GetString(reader.GetOrdinal("SignSymbol")),
                    SignNumber = reader.GetInt32(reader.GetOrdinal("SignNumber")),
                    FormattedPosition = reader.GetString(reader.GetOrdinal("FormattedPosition")),
                    Speed = speed,
                    Direction = reader.GetString(reader.GetOrdinal("Direction")),
                    IsRetrograde = isRetrograde
                });
            }

            return planets;
        }

        /// <summary>
        /// Get aspects using prc_HOR_CAS_CalculateAspects (sign-based validation)
        /// </summary>
        private async Task<List<Aspect>> GetAspectsAsync(SqlConnection connection, RadixRequest request)
        {
            var aspects = new List<Aspect>();

            // First, need to get timezone offset if not provided
            double timeZoneOffset = request.TimeZoneOffset ?? await GetTimeZoneOffsetAsync(connection, request.CityName);

            using var command = new SqlCommand("HOR.prc_HOR_CAS_CalculateAspects", connection)
            {
                CommandType = CommandType.StoredProcedure
            };

            command.Parameters.AddWithValue("@BirthDateTime", request.BirthDateTime);
            command.Parameters.AddWithValue("@CityName", request.CityName);
            command.Parameters.AddWithValue("@TimeZoneOffset", timeZoneOffset);
            command.Parameters.AddWithValue("@IsDST", request.IsDST);
            command.Parameters.AddWithValue("@LNG", request.LanguageCode);

            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                aspects.Add(new Aspect
                {
                    AspectNumber = reader.GetInt32(reader.GetOrdinal("AspectNumber")),
                    AspectName = reader.GetString(reader.GetOrdinal("AspectName")),
                    AspectSymbol = reader.GetString(reader.GetOrdinal("AspectSymbol")),
                    Planet1Number = reader.GetInt32(reader.GetOrdinal("Planet1Number")),
                    Planet1Name = reader.GetString(reader.GetOrdinal("Planet1Name")),
                    Planet1Symbol = reader.GetString(reader.GetOrdinal("Planet1Symbol")),
                    Planet1Longitude = reader.GetDouble(reader.GetOrdinal("Planet1Longitude")),
                    Planet2Number = reader.GetInt32(reader.GetOrdinal("Planet2Number")),
                    Planet2Name = reader.GetString(reader.GetOrdinal("Planet2Name")),
                    Planet2Symbol = reader.GetString(reader.GetOrdinal("Planet2Symbol")),
                    Planet2Longitude = reader.GetDouble(reader.GetOrdinal("Planet2Longitude")),
                    Angle = reader.GetDouble(reader.GetOrdinal("AspectAngle")),
                    Orb = reader.GetDouble(reader.GetOrdinal("Orb")),
                    MaxOrb = reader.GetDouble(reader.GetOrdinal("MaxOrb")),
                    Color = GetAspectColor(reader.GetInt32(reader.GetOrdinal("AspectNumber"))),
                    IsApplying = reader.GetDouble(reader.GetOrdinal("Orb")) < 0  // Negative orb = applying
                });
            }

            return aspects;
        }

        /// <summary>
        /// Get timezone offset for a city from database
        /// </summary>
        private async Task<double> GetTimeZoneOffsetAsync(SqlConnection connection, string cityName)
        {
            using var command = new SqlCommand(
                "SELECT TimeZoneOffset FROM DAT.tbl_DAT_CTY_City WHERE CityName = @CityName",
                connection
            );
            command.Parameters.AddWithValue("@CityName", cityName);

            var result = await command.ExecuteScalarAsync();
            return result != null ? Convert.ToDouble(result) : 1.0; // Default to CET
        }

        /// <summary>
        /// Get aspect color based on aspect type for SVG rendering
        /// </summary>
        private string GetAspectColor(int aspectNumber)
        {
            return aspectNumber switch
            {
                1 => "#FF6600",  // Conjunction - Orange
                2 => "#00AA00",  // Sextile - Green
                3 => "#CC0000",  // Square - Red
                4 => "#0066CC",  // Trine - Blue
                5 => "#CC0000",  // Opposition - Red
                6 => "#999999",  // Quincunx - Grey
                7 => "#999999",  // Semi-sextile - Grey
                8 => "#999999",  // Semi-square - Grey
                9 => "#999999",  // Sesqui-quadrate - Grey
                10 => "#999999", // Quintile - Grey
                11 => "#999999", // Bi-quintile - Grey
                _ => "#CCCCCC"   // Unknown - Light Grey
            };
        }
    }
}
