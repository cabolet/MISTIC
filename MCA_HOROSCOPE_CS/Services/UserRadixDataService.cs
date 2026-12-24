using MCA_HOROSCOPE_CS.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;
using System;
using System.Data;
using System.Threading.Tasks;

namespace MCA_HOROSCOPE_CS.Services
{
    /// <summary>
    /// Service voor opslaan en ophalen van user radix data
    /// Gebruikt stored procedure [HOR].[prc_HOR_RadixData] met @iMethod parameter
    /// </summary>
    public class UserRadixDataService
    {
        private readonly string _connectionString;
        public string ConnectionString => _connectionString;

        public UserRadixDataService(string connectionString)
        {
            _connectionString = connectionString;
        }

        /// <summary>
        /// Opslaan of updaten van radix data voor een user
        /// Roept stored procedure [HOR].[prc_HOR_RadixData] aan met @iMethod='SAVE_DATA'
        /// </summary>
        public async Task<int> SaveUserRadixDataAsync(UserRadixData data)
        {
            Console.WriteLine("=== SaveUserRadixDataAsync DEBUG ===");
            Console.WriteLine($"  URD_ID: {data.URD_ID}");
            Console.WriteLine($"  URD_User: {data.URD_User}");
            Console.WriteLine($"  URD_Name: {data.URD_Name}");
            Console.WriteLine($"  URD_LastName: {data.URD_LastName}");
            Console.WriteLine($"  URD_BirthDay: {data.URD_BirthDay:yyyy-MM-dd}");
            Console.WriteLine($"  URD_BirthDay.Date: {data.URD_BirthDay.Date:yyyy-MM-dd}");
            Console.WriteLine($"  URD_BirthDay.Kind: {data.URD_BirthDay.Kind}");
            Console.WriteLine($"  URD_BirthDay Ticks: {data.URD_BirthDay.Ticks}");
            Console.WriteLine($"  URD_BirthCity: {data.URD_BirthCity}");
            Console.WriteLine($"  URD_Latitude_Decimal: {data.URD_Latitude_Decimal}");
            Console.WriteLine($"  URD_Longitude_Decimal: {data.URD_Longitude_Decimal}");
            Console.WriteLine($"  URD_Latitude_DMS: {data.URD_Latitude_DMS}");
            Console.WriteLine($"  URD_Longitude_DMS: {data.URD_Longitude_DMS}");
            Console.WriteLine($"  URD_WCC_ID: {data.URD_WCC_ID?.ToString() ?? "NULL"}");
            Console.WriteLine($"  URD_ManualCoordinate: {data.URD_ManualCoordinate}");
            Console.WriteLine($"  URD_SiderealTime: {data.URD_SiderealTime?.ToString() ?? "NULL"}");
            Console.WriteLine($"  @URD_ID param will be: {(data.URD_ID == 0 ? "NULL (0 → DBNull)" : data.URD_ID.ToString())}");
            Console.WriteLine("=====================================");

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand("HOR.prc_HOR_RadixData", connection)
            {
                CommandType = CommandType.StoredProcedure
            };

            command.Parameters.AddWithValue("@iMethod", "SAVE_DATA");
            command.Parameters.AddWithValue("@URD_ID", data.URD_ID == 0 ? DBNull.Value : data.URD_ID);
            command.Parameters.AddWithValue("@URD_User", data.URD_User);
            command.Parameters.AddWithValue("@URD_Name", (object?)data.URD_Name ?? DBNull.Value);
            command.Parameters.AddWithValue("@URD_MiddleName", (object?)data.URD_MiddleName ?? DBNull.Value);
            command.Parameters.AddWithValue("@URD_LastName", (object?)data.URD_LastName ?? DBNull.Value);

            // ✅ FIX: Gebruik DateTime2 met expliciete UTC om culture issues te voorkomen
            var birthdayParam = command.Parameters.Add("@URD_BirthDay", SqlDbType.DateTime2);
            birthdayParam.Value = DateTime.SpecifyKind(data.URD_BirthDay.Date, DateTimeKind.Utc);

            command.Parameters.AddWithValue("@URD_BirthTime", (object?)data.URD_BirthTime ?? DBNull.Value);
            command.Parameters.AddWithValue("@URD_GMT", (object?)data.URD_GMT ?? DBNull.Value);
            command.Parameters.AddWithValue("@URD_EffectiveDate", (object?)data.URD_EffectiveDate ?? DBNull.Value);
            command.Parameters.AddWithValue("@URD_BirthCity", (object?)data.URD_BirthCity ?? DBNull.Value);
            command.Parameters.AddWithValue("@URD_Country", (object?)data.URD_Country ?? DBNull.Value);
            command.Parameters.AddWithValue("@URD_Region", (object?)data.URD_Region ?? DBNull.Value);
            command.Parameters.AddWithValue("@URD_Latitude_DMS", (object?)data.URD_Latitude_DMS ?? DBNull.Value);
            command.Parameters.AddWithValue("@URD_Lat_NS", (object?)data.URD_Lat_NS ?? DBNull.Value);
            command.Parameters.AddWithValue("@URD_Longitude_DMS", (object?)data.URD_Longitude_DMS ?? DBNull.Value);
            command.Parameters.AddWithValue("@URD_Long_EW", (object?)data.URD_Long_EW ?? DBNull.Value);
            command.Parameters.AddWithValue("@URD_Latitude_Decimal", (object?)data.URD_Latitude_Decimal ?? DBNull.Value);
            command.Parameters.AddWithValue("@URD_Longitude_Decimal", (object?)data.URD_Longitude_Decimal ?? DBNull.Value);
            command.Parameters.AddWithValue("@URD_TimeZone", (object?)data.URD_TimeZone ?? DBNull.Value);
            command.Parameters.AddWithValue("@URD_IsDST", data.URD_IsDST);
            command.Parameters.AddWithValue("@URD_DSTOffset", (object?)data.URD_DSTOffset ?? DBNull.Value);
            command.Parameters.AddWithValue("@URD_HouseSystem", (object?)data.URD_HouseSystem ?? DBNull.Value);
            command.Parameters.AddWithValue("@LNG", (object?)data.URD_LNG_ID ?? DBNull.Value);
            command.Parameters.AddWithValue("@URD_WheelMode", data.URD_WheelMode > 0 ? data.URD_WheelMode : DBNull.Value);
            command.Parameters.AddWithValue("@URD_WCC_ID", (object?)data.URD_WCC_ID ?? DBNull.Value);
            command.Parameters.AddWithValue("@URD_ManualCoordinate", data.URD_ManualCoordinate);
            command.Parameters.AddWithValue("@URD_SiderealTime", (object?)data.URD_SiderealTime ?? DBNull.Value);

            await connection.OpenAsync();

            try
            {
                var result = await command.ExecuteScalarAsync();
                var returnedId = result != null && result != DBNull.Value ? Convert.ToInt32(result) : 0;
                Console.WriteLine($"  SP returned URD_ID: {returnedId}");
                return returnedId;
            }
            catch (SqlException ex)
            {
                Console.WriteLine($"  SQL ERROR #{ex.Number}: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Ophalen van radix data voor een specifieke user en birthday
        /// NIET MEER GEBRUIKT - gebruik GetAllUserRadixDataAsync of GetRadixDataByIdAsync
        /// </summary>
        [Obsolete("Deze methode is niet geïmplementeerd in prc_HOR_RadixData. Gebruik GetAllUserRadixDataAsync.")]
        public async Task<UserRadixData?> GetUserRadixDataAsync(string userName, DateTime birthDay)
        {
            // Deze functionaliteit bestaat niet meer in de nieuwe stored procedure
            // Je zou kunnen filteren op GetAllUserRadixDataAsync resultaat
            var allData = await GetAllUserRadixDataAsync(userName);
            return allData.FirstOrDefault(x => x.URD_BirthDay.Date == birthDay.Date);
        }

        /// <summary>
        /// Ophalen van de meest recente radix data voor een user
        /// Roept stored procedure [HOR].[prc_HOR_RadixData] aan met @iMethod='GET_LAST_USER_DATA'
        /// </summary>
        public async Task<UserRadixData?> GetLatestUserRadixDataAsync(string userName)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand("HOR.prc_HOR_RadixData", connection)
            {
                CommandType = CommandType.StoredProcedure
            };

            command.Parameters.AddWithValue("@iMethod", "GET_LAST_USER_DATA");
            command.Parameters.AddWithValue("@URD_User", userName);

            await connection.OpenAsync();
            using var reader = await command.ExecuteReaderAsync();

            if (await reader.ReadAsync())
            {
                return MapReaderToUserRadixData(reader);
            }

            return null;
        }

        /// <summary>
        /// Ophalen van alle radix data voor een user
        /// Roept stored procedure [HOR].[prc_HOR_RadixData] aan met @iMethod='GET_ALL_DATA'
        /// </summary>
        public async Task<List<UserRadixData>> GetAllUserRadixDataAsync(string userName)
        {
            var results = new List<UserRadixData>();

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand("HOR.prc_HOR_RadixData", connection)
            {
                CommandType = CommandType.StoredProcedure
            };

            command.Parameters.AddWithValue("@iMethod", "GET_ALL_DATA");
            command.Parameters.AddWithValue("@URD_User", userName);

            await connection.OpenAsync();
            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                var item = MapReaderToUserRadixData(reader);
                if ((item.URD_HTY_Number ?? 1) == 1)
                {
                    results.Add(item);
                }
            }

            return results;
        }

        /// <summary>
        /// Ophalen van radix data op basis van URD_ID
        /// Roept stored procedure [HOR].[prc_HOR_RadixData] aan met @iMethod='GET_RECORD_DATA'
        /// </summary>
        public async Task<UserRadixData?> GetRadixDataByIdAsync(int urdId)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand("HOR.prc_HOR_RadixData", connection)
            {
                CommandType = CommandType.StoredProcedure
            };

            command.Parameters.AddWithValue("@iMethod", "GET_RECORD_DATA");
            command.Parameters.AddWithValue("@URD_ID", urdId);

            await connection.OpenAsync();
            using var reader = await command.ExecuteReaderAsync();

            if (await reader.ReadAsync())
            {
                return MapReaderToUserRadixData(reader);
            }

            return null;
        }

        /// <summary>
        /// Verwijderen van radix data op basis van URD_ID
        /// Roept stored procedure [HOR].[prc_HOR_RadixData] aan met @iMethod='DELETE_RECORD'
        /// Returns Return_URD_ID:
        /// - > 0: URD_ID of last modified record for same user (load it)
        /// - 0: Error during delete
        /// - -2: URD_ID does not exist
        /// </summary>
        public async Task<int> DeleteUserRadixDataByIdAsync(int urdId)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand("HOR.prc_HOR_RadixData", connection)
            {
                CommandType = CommandType.StoredProcedure
            };

            command.Parameters.AddWithValue("@iMethod", "DELETE_RECORD");
            command.Parameters.AddWithValue("@URD_ID", urdId);

            await connection.OpenAsync();

            try
            {
                // Execute and read Return_URD_ID
                using var reader = await command.ExecuteReaderAsync();
                if (await reader.ReadAsync())
                {
                    var returnUrdId = reader.GetInt32(reader.GetOrdinal("Return_URD_ID"));
                    Console.WriteLine($"  DELETE_RECORD returned Return_URD_ID: {returnUrdId}");
                    return returnUrdId;
                }

                // Should not happen - SP always returns a value
                Console.WriteLine("  DELETE_RECORD returned no result - unexpected!");
                return 0;
            }
            catch (SqlException ex)
            {
                Console.WriteLine($"  SQL ERROR #{ex.Number}: {ex.Message}");
                return 0; // Return 0 on error
            }
        }

        public async Task SaveWheelModeAsync(int urdId, int wheelMode)
        {
            if (urdId <= 0) return;
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand("HOR.prc_HOR_RadixData", connection)
            {
                CommandType = CommandType.StoredProcedure
            };
            command.Parameters.AddWithValue("@iMethod", "SAVE_WHEEL_MODE");
            command.Parameters.AddWithValue("@URD_ID", urdId);
            command.Parameters.AddWithValue("@URD_WheelMode", wheelMode == 2 ? 2 : 1);
            await connection.OpenAsync();
            await command.ExecuteNonQueryAsync();
        }

        /// <summary>
        /// Helper: Map SqlDataReader naar UserRadixData object
        /// Voorkomt code duplicatie in alle Get methodes - DRY principle!
        /// </summary>
        private UserRadixData MapReaderToUserRadixData(SqlDataReader reader)
        {
            return new UserRadixData
            {
                URD_ID = reader.GetInt32(reader.GetOrdinal("URD_ID")),
                URD_HTY_Number = HasColumn(reader, "URD_HTY_Number") && !reader.IsDBNull(reader.GetOrdinal("URD_HTY_Number"))
                    ? reader.GetInt32(reader.GetOrdinal("URD_HTY_Number"))
                    : 1,
                URD_User = reader.GetString(reader.GetOrdinal("URD_User")),
                URD_Name = reader.IsDBNull(reader.GetOrdinal("URD_Name")) ? null : reader.GetString(reader.GetOrdinal("URD_Name")),
                URD_MiddleName = reader.IsDBNull(reader.GetOrdinal("URD_MiddleName")) ? null : reader.GetString(reader.GetOrdinal("URD_MiddleName")),
                URD_LastName = reader.IsDBNull(reader.GetOrdinal("URD_LastName")) ? null : reader.GetString(reader.GetOrdinal("URD_LastName")),
                URD_BirthDay = reader.GetDateTime(reader.GetOrdinal("URD_BirthDay")),
                URD_BirthTime = reader.IsDBNull(reader.GetOrdinal("URD_BirthTime")) ? null : reader.GetTimeSpan(reader.GetOrdinal("URD_BirthTime")),
                URD_GMT = reader.IsDBNull(reader.GetOrdinal("URD_GMT")) ? null : reader.GetTimeSpan(reader.GetOrdinal("URD_GMT")),
                URD_EffectiveDate = reader.IsDBNull(reader.GetOrdinal("URD_EffectiveDate")) ? null : reader.GetDateTime(reader.GetOrdinal("URD_EffectiveDate")),
                URD_BirthCity = reader.IsDBNull(reader.GetOrdinal("URD_BirthCity")) ? null : reader.GetString(reader.GetOrdinal("URD_BirthCity")),
                URD_Country = reader.IsDBNull(reader.GetOrdinal("URD_Country")) ? null : reader.GetString(reader.GetOrdinal("URD_Country")),
                URD_Region = reader.IsDBNull(reader.GetOrdinal("URD_Region")) ? null : reader.GetString(reader.GetOrdinal("URD_Region")),
                URD_Latitude_DMS = reader.IsDBNull(reader.GetOrdinal("URD_Latitude_DMS")) ? null : reader.GetString(reader.GetOrdinal("URD_Latitude_DMS")),
                URD_Lat_NS = reader.IsDBNull(reader.GetOrdinal("URD_Lat_NS")) ? null : reader.GetString(reader.GetOrdinal("URD_Lat_NS")),
                URD_Longitude_DMS = reader.IsDBNull(reader.GetOrdinal("URD_Longitude_DMS")) ? null : reader.GetString(reader.GetOrdinal("URD_Longitude_DMS")),
                URD_Long_EW = reader.IsDBNull(reader.GetOrdinal("URD_Long_EW")) ? null : reader.GetString(reader.GetOrdinal("URD_Long_EW")),
                URD_Latitude_Decimal = reader.IsDBNull(reader.GetOrdinal("URD_Latitude_Decimal")) ? null : reader.GetDecimal(reader.GetOrdinal("URD_Latitude_Decimal")),
                URD_Longitude_Decimal = reader.IsDBNull(reader.GetOrdinal("URD_Longitude_Decimal")) ? null : reader.GetDecimal(reader.GetOrdinal("URD_Longitude_Decimal")),
                URD_TimeZone = reader.IsDBNull(reader.GetOrdinal("URD_TimeZone")) ? null : reader.GetDecimal(reader.GetOrdinal("URD_TimeZone")),
                URD_IsDST = Convert.ToBoolean(reader.GetValue(reader.GetOrdinal("URD_IsDST"))),
                URD_DSTOffset = reader.IsDBNull(reader.GetOrdinal("URD_DSTOffset")) ? null : reader.GetDecimal(reader.GetOrdinal("URD_DSTOffset")),
                URD_HouseSystem = reader.IsDBNull(reader.GetOrdinal("URD_HouseSystem")) ? null : reader.GetInt32(reader.GetOrdinal("URD_HouseSystem")),
                URD_LNG_ID = reader.IsDBNull(reader.GetOrdinal("URD_LNG_ID")) ? null : reader.GetInt32(reader.GetOrdinal("URD_LNG_ID")),
                URD_WheelMode = reader.IsDBNull(reader.GetOrdinal("URD_WheelMode")) ? 1 : reader.GetInt32(reader.GetOrdinal("URD_WheelMode")),
                URD_WCC_ID = reader.IsDBNull(reader.GetOrdinal("URD_WCC_ID")) ? null : reader.GetInt32(reader.GetOrdinal("URD_WCC_ID")),
                URD_ManualCoordinate = !reader.IsDBNull(reader.GetOrdinal("URD_ManualCoordinate")) && Convert.ToBoolean(reader.GetValue(reader.GetOrdinal("URD_ManualCoordinate"))),
                URD_SiderealTime = reader.IsDBNull(reader.GetOrdinal("URD_SiderealTime")) ? null : reader.GetDecimal(reader.GetOrdinal("URD_SiderealTime")),
                URD_Created_Date = reader.GetDateTime(reader.GetOrdinal("URD_Created_Date")),
                URD_Modified_Date = reader.GetDateTime(reader.GetOrdinal("URD_Modified_Date"))
            };
        }

        public async Task<List<WheelTypeItem>> GetWheelTypesAsync(int languageId)
        {
            var result = new List<WheelTypeItem>();
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand("HOR.prc_HOR_RadixData", connection)
            {
                CommandType = CommandType.StoredProcedure
            };
            command.Parameters.AddWithValue("@iMethod", "GET_WHEEL_TYPES");
            command.Parameters.AddWithValue("@LNG", languageId);
            await connection.OpenAsync();
            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                result.Add(new WheelTypeItem
                {
                    WTY_ID = reader.GetInt32(reader.GetOrdinal("WTY_ID")),
                    WTY_Number = reader.GetInt32(reader.GetOrdinal("WTY_Number")),
                    WTY_LNG_Number = reader.GetInt32(reader.GetOrdinal("WTY_LNG_Number")),
                    WTY_Name = reader.GetString(reader.GetOrdinal("WTY_Name")),
                    WTY_Description = reader.IsDBNull(reader.GetOrdinal("WTY_Description")) ? null : reader.GetString(reader.GetOrdinal("WTY_Description"))
                });
            }
            return result;
        }

        /// <summary>
        /// Get available house systems from database
        /// Calls [HOR].[prc_HOR_RadixData] with @iMethod='GET_HOUSE_SYSTEM'
        /// </summary>
        /// <param name="languageId">Language ID (1=English, 2=Dutch)</param>
        /// <returns>List of available house systems</returns>
        public async Task<List<HouseSystem>> GetHouseSystemsAsync(int languageId)
        {
            Console.WriteLine($"=== GetHouseSystemsAsync START ===");
            Console.WriteLine($"  Language ID: {languageId}");
            Console.WriteLine($"  Connection String: {(_connectionString?.Substring(0, Math.Min(50, _connectionString.Length)) ?? "NULL")}...");

            var houseSystems = new List<HouseSystem>();

            try
            {
                using var connection = new SqlConnection(_connectionString);
                using var command = new SqlCommand("HOR.prc_HOR_RadixData", connection)
                {
                    CommandType = CommandType.StoredProcedure
                };

                command.Parameters.AddWithValue("@iMethod", "GET_HOUSE_SYSTEM");
                command.Parameters.AddWithValue("@LNG", languageId);

                Console.WriteLine($"  Executing: EXEC [HOR].[prc_HOR_RadixData] @iMethod='GET_HOUSE_SYSTEM', @LNG={languageId}");

                await connection.OpenAsync();
                Console.WriteLine($"  Connection opened successfully");

                using var reader = await command.ExecuteReaderAsync();
                Console.WriteLine($"  Reader created, reading rows...");

                // LOG ALL COLUMN NAMES RETURNED BY SP
                Console.WriteLine($"  Columns returned by stored procedure:");
                for (int i = 0; i < reader.FieldCount; i++)
                {
                    Console.WriteLine($"    [{i}] {reader.GetName(i)} ({reader.GetFieldType(i).Name})");
                }

                int rowCount = 0;
                while (await reader.ReadAsync())
                {
                    rowCount++;
                    var houseSystem = new HouseSystem
                    {
                        HST_ID = reader.IsDBNull(reader.GetOrdinal("HSY_Number")) ? 0 : reader.GetInt32(reader.GetOrdinal("HSY_Number")),  // HSY_Number is the HouseSystemType used throughout the app
                        HST_Name = reader.IsDBNull(reader.GetOrdinal("HSY_Name")) ? null : reader.GetString(reader.GetOrdinal("HSY_Name")),
                        HST_Order = reader.IsDBNull(reader.GetOrdinal("HSY_Number")) ? null : reader.GetInt32(reader.GetOrdinal("HSY_Number"))
                    };

                    Console.WriteLine($"    Row {rowCount}: HSY_ID={houseSystem.HST_ID}, HSY_Name={houseSystem.HST_Name}, HSY_Number={houseSystem.HST_Order}");
                    houseSystems.Add(houseSystem);
                }

                Console.WriteLine($"  Total rows read: {rowCount}");
                Console.WriteLine($"=== GetHouseSystemsAsync SUCCESS - Returned {houseSystems.Count} house systems ===");
            }
            catch (SqlException sqlEx)
            {
                Console.WriteLine($"=== GetHouseSystemsAsync SQL ERROR ===");
                Console.WriteLine($"  SQL Error Number: {sqlEx.Number}");
                Console.WriteLine($"  SQL Error Message: {sqlEx.Message}");
                Console.WriteLine($"  SQL State: {sqlEx.State}");
                Console.WriteLine($"  SQL Procedure: {sqlEx.Procedure}");
                Console.WriteLine($"  SQL Line Number: {sqlEx.LineNumber}");
                Console.WriteLine($"  Stack Trace: {sqlEx.StackTrace}");
                throw;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"=== GetHouseSystemsAsync GENERAL ERROR ===");
                Console.WriteLine($"  Error Type: {ex.GetType().Name}");
                Console.WriteLine($"  Error Message: {ex.Message}");
                Console.WriteLine($"  Stack Trace: {ex.StackTrace}");
                throw;
            }

            return houseSystems;
        }
        public const string ActiveUrdCookieName = "MCA_ActiveUrdId";

        public static int? ResolveActiveUrdId(HttpContext? context, int? requestedUrdId)
        {
            if (requestedUrdId.HasValue && requestedUrdId.Value > 0)
                return requestedUrdId.Value;

            if (context != null && int.TryParse(context.Request.Cookies[ActiveUrdCookieName], out int cookieId) && cookieId > 0)
                return cookieId;

            return null;
        }

        public static void SetActiveUrdId(HttpContext? context, int urdId, int? htyNumber = 1)
        {
            if (context == null || urdId <= 0 || (htyNumber ?? 1) != 1)
                return;

            context.Response.Cookies.Append(ActiveUrdCookieName, urdId.ToString(), new CookieOptions
            {
                Path = "/",
                SameSite = SameSiteMode.Lax,
                IsEssential = true
            });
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
    }
}
