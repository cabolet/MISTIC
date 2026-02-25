// ===============================
// File: LogonHelper.cs
// Location: W:\WEB\WWWROOT\MCA_Shared\MCA_Shared\HELPERS\LogonHelper.cs
// ===============================

using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System.Data;

namespace MCA_Shared.HELPERS
{
    public class LogonHelper
    {
        private readonly IConfiguration? _configuration;
        private string? _connectionString;

        public LogonHelper(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public LogonHelper(string? connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<LogonResult> LogonAsync(string email, string password)
        {
            var connStr = _connectionString ?? (_configuration != null ? ConnectionHelper.GetConnectionString(_configuration, "KABALLA") : null);

            if (string.IsNullOrEmpty(connStr))
            {
                return new LogonResult { Success = false, Message = "Fout: Database configuratie niet gevonden." };
            }

            using var conn = new SqlConnection(connStr);
            using var cmd = new SqlCommand("KAB.prc_KAB_KAP_KaballaProfile", conn)
            {
                CommandType = CommandType.StoredProcedure
            };

            cmd.Parameters.AddWithValue("@iMethod", "KAB_LOGON");
            cmd.Parameters.AddWithValue("@iEmail", email);
            cmd.Parameters.AddWithValue("@iPassword", password);

            try
            {
                await conn.OpenAsync();
                using var reader = await cmd.ExecuteReaderAsync();

                if (await reader.ReadAsync())
                {
                    // ✅ 1. LEES DE SECURITYLEVEL UIT DE READER
                    int secLevel = reader["SecurityLevel"] != DBNull.Value ? Convert.ToInt32(reader["SecurityLevel"]) : 0;

                    string emailAccount = reader["Email/Account"]?.ToString() ?? string.Empty;
                    string dbMessage = reader["Message"]?.ToString() ?? string.Empty;
                    int actionID = reader["ResponseActionID"] != DBNull.Value ? Convert.ToInt32(reader["ResponseActionID"]) : 0;
                    int accountId = reader["AccountID"] != DBNull.Value ? Convert.ToInt32(reader["AccountID"]) : 0;

                    return new LogonResult
                    {
                        // ✅ 2. GEEF DE WAARDE DOOR AAN HET RESULTAAT
                        Success = (actionID == 8),
                        AccountID = accountId,
                        SecurityLevel = secLevel,
                        EmailAccount = emailAccount,
                        ResponseActionID = actionID,
                        Message = dbMessage
                    };
                }
            }
            catch (Exception ex)
            {
                return new LogonResult { Success = false, Message = "SQL Fout: " + ex.Message };
            }

            return new LogonResult { Success = false, Message = "Geen reactie van de database." };
        }

        public class LogonResult
        {
            public bool Success { get; set; }
            public string EmailAccount { get; set; } = string.Empty;
            public int ResponseActionID { get; set; }
            public string Message { get; set; } = string.Empty;

            // Verander 'object' naar 'int' voor probleemloze vergelijking
            public int SecurityLevel { get; set; }
            public int AccountID { get; set; } = 0;
        }
    }
}