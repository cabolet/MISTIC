// =============================================================================
// Created: 2025-12-05 12:15:00 GMT
// File: ProgressionService.cs
// Location: W:\WEB\VS\MISTIC\MCA_HOROSCOPE_CS\Pages\CALENDAR\ProgressionService.cs
// Summary: Implementation of IProgressionService handling all database operations
//          for the progression calculator. Uses machine-name-based connection 
//          string selection and dynamic SQL strings for stored procedure calls.
//          Executes stored procedures HOR.prc_HOR_HYL_GetYMD_List for dropdown data and 
//          calls SQL function fn_Astro_GetProgressionDate for calculations.
// =============================================================================

using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Data;

namespace MCA_HOROSCOPE_CS.Pages.CALENDAR
{
    public class ProgressionService : IProgressionService
    {
        private readonly string _connectionString;
        private readonly ILogger<ProgressionService> _logger;

        public ProgressionService(IConfiguration configuration, ILogger<ProgressionService> logger)
        {
            // Use ConnectionHelper to get the HOROSCOPE connection string
            _connectionString = MCA_Shared.HELPERS.ConnectionHelper.GetConnectionString(configuration, "HOROSCOPE", logger);

            _logger = logger;
            _logger.LogInformation("ProgressionService initialized with HOROSCOPE connection");
        }

        public async Task<List<YearMonthDay>> GetYearsAsync(int currentYear, int? startYear = null)
        {
            var results = new List<YearMonthDay>();

            try
            {
                string sql = $"EXEC HOR.prc_HOR_HYL_GetYMD_List " +
                            $"@iMethod = 'YMD_YEAR', " +
                            $"@iYear = {currentYear}";

                if (startYear.HasValue)
                {
                    sql += $", @iStartYear = {startYear.Value}";
                }

                using var connection = new SqlConnection(_connectionString);
                using var command = new SqlCommand(sql, connection) { CommandType = CommandType.Text };

                await connection.OpenAsync();
                using var reader = await command.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    results.Add(new YearMonthDay
                    {
                        Value = reader["ID"]?.ToString()?.Trim() ?? string.Empty,
                        DisplayText = reader["Data"]?.ToString()?.Trim() ?? string.Empty
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving years from database");
                throw;
            }

            return results;
        }

        public async Task<List<YearMonthDay>> GetMonthsAsync(int year, int? selectedMonth = null)
        {
            var results = new List<YearMonthDay>();

            try
            {
                string sql = $"EXEC HOR.prc_HOR_HYL_GetYMD_List " +
                            $"@iMethod = 'YMD_MONTH', " +
                            $"@iYear = {year}, " +
                            $"@iMonth = {(selectedMonth ?? 0)}";

                using var connection = new SqlConnection(_connectionString);
                using var command = new SqlCommand(sql, connection) { CommandType = CommandType.Text };

                await connection.OpenAsync();
                using var reader = await command.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    results.Add(new YearMonthDay
                    {
                        Value = reader["ID"]?.ToString()?.Trim() ?? string.Empty,
                        DisplayText = reader["Data"]?.ToString()?.Trim() ?? string.Empty
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving months from database");
                throw;
            }

            return results;
        }

        public async Task<List<YearMonthDay>> GetDaysAsync(int year, int month)
        {
            var results = new List<YearMonthDay>();

            try
            {
                string sql = $"EXEC HOR.prc_HOR_HYL_GetYMD_List " +
                            $"@iMethod = 'YMD_DAY', " +
                            $"@iYear = {year}, " +
                            $"@iMonth = {month}";

                using var connection = new SqlConnection(_connectionString);
                using var command = new SqlCommand(sql, connection) { CommandType = CommandType.Text };

                await connection.OpenAsync();
                using var reader = await command.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    results.Add(new YearMonthDay
                    {
                        Value = reader["ID"]?.ToString()?.Trim() ?? string.Empty,
                        DisplayText = reader["Data"]?.ToString()?.Trim() ?? string.Empty
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving days from database");
                throw;
            }

            return results;
        }

        public async Task<DateTime?> CalculateProgressionDateAsync(DateTime birthDate, int targetYear, bool useGielesMethod)
        {
            try
            {
                // SQL function expects: 1 = normal method, 2 = Gieles method (1 day less)
                int gielesFlag = useGielesMethod ? 2 : 1;

                string sql = $"SELECT HOR.fn_Astro_GetProgressionDate('{birthDate:yyyy-MM-dd}', {targetYear}, {gielesFlag})";

                using var connection = new SqlConnection(_connectionString);
                using var command = new SqlCommand(sql, connection) { CommandType = CommandType.Text };

                await connection.OpenAsync();
                var result = await command.ExecuteScalarAsync();

                DateTime? calculatedDate = result != null && result != DBNull.Value
                    ? Convert.ToDateTime(result)
                    : null;

                return calculatedDate;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calculating progression date");
                throw;
            }
        }

        public double CalculateProgress(double current, double total)
        {
            throw new NotImplementedException();
        }

        public string GetStatusMessage(string language, string stage)
        {
            throw new NotImplementedException();
        }
    }
}