/*
    Date/Time: 28 January 2026
    File: ConnectionHelper.cs
    Location: MCA_Shared/HELPERS/ConnectionHelper.cs
*/

using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace MCA_Shared.HELPERS
{
    public static class ConnectionHelper
    {
        public static string GetConnectionString(IConfiguration configuration, string databaseKey, ILogger? logger = null)
        {
            // Normalize Machine Name
            var machineName = Environment.MachineName;
            // TEMPORARY: This will show up in your debug console/output
            System.Diagnostics.Debug.WriteLine($"DEBUG: Detected Machine Name is: '{machineName}'");

            // Matches your new JSON: "ConnectionStrings": { "W11-MIKE-10": { "KABALLA": "..." } }
            var configPath = $"ConnectionStrings:{machineName}:{databaseKey}";
            var connStr = configuration[configPath];

            if (string.IsNullOrWhiteSpace(connStr))
            {
                throw new InvalidOperationException(
                    $"Configuration error: No connection string found for path '{configPath}'. " +
                    $"Check your appsettings.json for machine '{machineName}' and key '{databaseKey}'."
                );
            }

            if (logger != null)
            {
                var builder = new SqlConnectionStringBuilder(connStr);
                logger.LogInformation("Resolved: Machine={Machine}, Key={Key}, DB={Database}",
                    machineName, databaseKey, builder.InitialCatalog);
            }

            return connStr;
        }

        // Methods to keep your DatabaseHelper.cs working perfectly:
        public static string GetHoroscopeConnectionString(IConfiguration configuration, ILogger? logger = null)
            => GetConnectionString(configuration, "HOROSCOPE", logger);

        public static string GetKaballaConnectionString(IConfiguration configuration, ILogger? logger = null)
            => GetConnectionString(configuration, "KABALLA", logger);

        public static string GetCountryConnectionString(IConfiguration configuration, ILogger? logger = null)
            => GetConnectionString(configuration, "COUNTRY", logger);

        public static string GetIChingConnectionString(IConfiguration configuration, ILogger? logger = null)
            => GetConnectionString(configuration, "ICHING", logger);

        public static string GetSharedConnectionString(IConfiguration configuration, ILogger? logger = null)
            => GetConnectionString(configuration, "SHARED", logger);
    }
}