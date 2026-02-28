/*
    Date/Time: 28 January 2026, 15:00 CET
    File: DatabaseHelper.cs
    Location: MCA_Shared/HELPERS/DatabaseHelper.cs
    Purpose: Simplified helper using the new keyed ConnectionHelper.
*/

using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace MCA_Shared.HELPERS
{
    public class DatabaseHelper
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<DatabaseHelper> _logger;

        public DatabaseHelper(IConfiguration configuration, ILogger<DatabaseHelper> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public async Task<SqlConnection> GetHoroscopeConnectionAsync()
        {
            // Updated to use the new keyed method
            var connStr = ConnectionHelper.GetConnectionString(_configuration, "HOROSCOPE", _logger);
            var connection = new SqlConnection(connStr);
            await connection.OpenAsync();
            return connection;
        }

        public async Task<SqlConnection> GetKaballaConnectionAsync()
        {
            // Updated to use the new keyed method
            var connStr = ConnectionHelper.GetConnectionString(_configuration, "KABALLA", _logger);
            var connection = new SqlConnection(connStr);
            await connection.OpenAsync();
            return connection;
        }

        public async Task<SqlConnection> GetCountryDataConnectionAsync()
        {
            // Added support for your 3rd database
            var connStr = ConnectionHelper.GetConnectionString(_configuration, "COUNTRY", _logger);
            var connection = new SqlConnection(connStr);
            await connection.OpenAsync();
            return connection;
        }

        public async Task<SqlConnection> GetSharedConnectionAsync()
        {
            var connStr = ConnectionHelper.GetConnectionString(_configuration, "SHARED", _logger);
            var connection = new SqlConnection(connStr);
            await connection.OpenAsync();
            return connection;
        }

        // Updated for multi-database info
        public async Task<(string Server, string Database)> GetDatabaseInfoAsync(string databaseKey = "KABALLA")
        {
            var connStr = ConnectionHelper.GetConnectionString(_configuration, databaseKey, _logger);
            var builder = new SqlConnectionStringBuilder(connStr);
            return (builder.DataSource, builder.InitialCatalog);
        }
    }
}