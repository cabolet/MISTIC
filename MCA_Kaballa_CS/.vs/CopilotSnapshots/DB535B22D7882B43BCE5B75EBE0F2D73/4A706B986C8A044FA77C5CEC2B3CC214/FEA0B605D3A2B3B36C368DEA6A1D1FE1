// ===============================
// Date/Time: 2025-12-05 12:15:00 GMT
// File: AdminHelper.cs
// Location: W:\WEB\WWWROOT\MCA_Kaballa_CS\HELPERS\AdminHelper.cs
// Summary: Admin helper class for account profile management operations including
//          create, edit, delete, block/unblock, and list functionality. Updated
//          to include birthday, time of birth, birth city, and search history fields.
//          Uses machine-based connection string detection for all methods.
// ===============================

using MCA_Shared.Models;
using Microsoft.Data.SqlClient;
using System.Data;

namespace MCA_Shared.HELPERS
{
    public class AdminHelper
    {
        private readonly IConfiguration? _configuration;
        private string? connectionString;

        public AdminHelper(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public AdminHelper(string? connectionString)
        {
            this.connectionString = connectionString;
        }

        // Helper method to get connection string based on machine name
        private string GetConnectionString()
        {
            var machineName = Environment.MachineName;
            return _configuration?.GetConnectionString(machineName)
                ?? throw new InvalidOperationException($"No connection string found for machine: {machineName}");
        }

        // 1. Create new profile
        public async Task<int> CreateProfileAsync(AccountProfile profile)
        {
            using var conn = new SqlConnection(GetConnectionString());
            using var cmd = new SqlCommand("prc_KAB_KAP_KaballaProfile", conn)
            {
                CommandType = CommandType.StoredProcedure
            };

            cmd.Parameters.AddWithValue("@iMethod", "PROFILE_NEW");
            cmd.Parameters.AddWithValue("@iAccountID", DBNull.Value);
            cmd.Parameters.AddWithValue("@iFirstName", profile.KBP_FirstName ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@iMiddleName", profile.KBP_MiddleName ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@iLastName", profile.KBP_LastName ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@iEmail", profile.KBP_Email ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@iLNG", profile.KBP_LNG_ID);
            cmd.Parameters.AddWithValue("@iCountry_ID", profile.KBP_COU_ID);
            cmd.Parameters.AddWithValue("@iProvince_ID", profile.KBP_PRO_ID);
            cmd.Parameters.AddWithValue("@iDescription", profile.KBP_Description ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@iBirthday", profile.KBP_Birthday ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@iTimeOfBirth", profile.KBP_TimeOfBirth ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@iBirthCity", profile.KBP_BirthCity ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@iLastSearchString", profile.KBP_LastSearchString ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@iDateLastSearch", profile.KBP_DateLastSearch ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@iECHO", 2);

            await conn.OpenAsync();
            return await cmd.ExecuteNonQueryAsync();
        }

        // 2. Edit existing profile
        public async Task<int> EditProfileAsync(AccountProfile profile)
        {
            using var conn = new SqlConnection(GetConnectionString());
            using var cmd = new SqlCommand("prc_KAB_KAP_KaballaProfile", conn)
            {
                CommandType = CommandType.StoredProcedure
            };

            cmd.Parameters.AddWithValue("@iMethod", "PROFILE_EDIT");
            cmd.Parameters.AddWithValue("@iAccountID", profile.KBP_ID);
            cmd.Parameters.AddWithValue("@iFirstName", profile.KBP_FirstName ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@iMiddleName", profile.KBP_MiddleName ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@iLastName", profile.KBP_LastName ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@iEmail", profile.KBP_Email ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@iLNG", profile.KBP_LNG_ID);
            cmd.Parameters.AddWithValue("@iCountry_ID", profile.KBP_COU_ID);
            cmd.Parameters.AddWithValue("@iProvince_ID", profile.KBP_PRO_ID);
            cmd.Parameters.AddWithValue("@iDescription", profile.KBP_Description ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@iBirthday", profile.KBP_Birthday ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@iTimeOfBirth", profile.KBP_TimeOfBirth ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@iBirthCity", profile.KBP_BirthCity ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@iLastSearchString", profile.KBP_LastSearchString ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@iDateLastSearch", profile.KBP_DateLastSearch ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@iECHO", 2);

            await conn.OpenAsync();
            return await cmd.ExecuteNonQueryAsync();
        }

        // 2a. Get existing profile for EDIT
        public async Task<AccountProfile?> GetProfileAsync(int id)
        {
            using var conn = new SqlConnection(GetConnectionString());
            using var cmd = new SqlCommand("prc_KAB_KAP_KaballaProfile", conn)
            {
                CommandType = CommandType.StoredProcedure
            };

            cmd.Parameters.AddWithValue("@iMethod", "PROFILE_EDIT");
            cmd.Parameters.AddWithValue("@iAccountID", id);

            await conn.OpenAsync();
            using var reader = await cmd.ExecuteReaderAsync();

            if (await reader.ReadAsync())
            {
                return new AccountProfile
                {
                    KBP_ID = Convert.ToInt32(reader["KBP_ID"]),
                    KBP_FirstName = reader["KBP_FirstName"].ToString() ?? string.Empty,
                    KBP_MiddleName = reader["KBP_MiddleName"].ToString() ?? string.Empty,
                    KBP_LastName = reader["KBP_LastName"].ToString() ?? string.Empty,
                    KBP_Email = reader["KBP_Email"].ToString() ?? string.Empty,
                    KBP_LNG_ID = Convert.ToInt32(reader["KBP_LNG"]),
                    KBP_COU_ID = reader["KBP_COU_ID"] != DBNull.Value ? (int?)Convert.ToInt32(reader["KBP_COU_ID"]) : null,
                    KBP_PRO_ID = reader["KBP_PRO_ID"] != DBNull.Value ? (int?)Convert.ToInt32(reader["KBP_PRO_ID"]) : null,
                    KBP_Description = reader["KBP_Description"].ToString() ?? string.Empty,
                    KBP_SecurityLevel = Convert.ToInt32(reader["KBP_SecurityLevel"]),
                    KBP_Birthday = reader["KBP_Birthday"] != DBNull.Value ? Convert.ToDateTime(reader["KBP_Birthday"]) : null,
                    KBP_TimeOfBirth = reader["KBP_TimeOfBirth"]?.ToString(),
                    KBP_BirthCity = reader["KBP_BirthCity"]?.ToString(),
                    KBP_LastSearchString = reader["KBP_LastSearchString"]?.ToString(),
                    KBP_DateLastSearch = reader["KBP_DateLastSearch"] != DBNull.Value ? Convert.ToDateTime(reader["KBP_DateLastSearch"]) : null
                };
            }

            return null;
        }

        // 2b. Get profile item with all birth details
        public async Task<AccountProfile?> GetProfileItemAsync(int id)
        {
            using var conn = new SqlConnection(GetConnectionString());
            using var cmd = new SqlCommand("prc_KAB_KAP_KaballaProfile", conn)
            {
                CommandType = CommandType.StoredProcedure
            };

            cmd.Parameters.AddWithValue("@iMethod", "PROFILE_LIST_ITEM");
            cmd.Parameters.AddWithValue("@iAccountID", id);

            await conn.OpenAsync();
            using var reader = await cmd.ExecuteReaderAsync();

            if (await reader.ReadAsync())
            {
#pragma warning disable CS8601
                return new AccountProfile
                {
                    KBP_ID = Convert.ToInt32(reader["KBP_ID"]),
                    KBP_FirstName = reader["KBP_FirstName"]?.ToString() ?? string.Empty,
                    KBP_MiddleName = reader["KBP_MiddleName"]?.ToString() ?? string.Empty,
                    KBP_LastName = reader["KBP_LastName"]?.ToString() ?? string.Empty,
                    KBP_Email = reader["KBP_Email"]?.ToString() ?? string.Empty,
                    KBP_LNG_ID = reader["KBP_LNG_ID"] != DBNull.Value ? Convert.ToInt32(reader["KBP_LNG_ID"]) : null,
                    KBP_COU_ID = reader["KBP_COU_ID"] != DBNull.Value ? Convert.ToInt32(reader["KBP_COU_ID"]) : null,
                    KBP_PRO_ID = reader["KBP_PRO_ID"] != DBNull.Value ? Convert.ToInt32(reader["KBP_PRO_ID"]) : null,
                    KBP_GEN_ID = reader["KBP_GEN_ID"] != DBNull.Value ? (object)Convert.ToInt32(reader["KBP_GEN_ID"]) : null,
                    KBP_Description = reader["KBP_Description"]?.ToString() ?? string.Empty,
                    KBP_Birthday = reader["KBP_Birthday"] != DBNull.Value ? Convert.ToDateTime(reader["KBP_Birthday"]) : null,
                    KBP_TimeOfBirth = reader["KBP_TimeOfBirth"]?.ToString(),
                    KBP_BirthCity = reader["KBP_BirthCity"]?.ToString(),
                    KBP_LastSearchString = reader["KBP_LastSearchString"]?.ToString(),
                    KBP_DateLastSearch = reader["KBP_DateLastSearch"] != DBNull.Value ? Convert.ToDateTime(reader["KBP_DateLastSearch"]) : null,
                    KBP_MaxSearchItems = reader["KBP_MaxSearchItems"] != DBNull.Value ? (object)Convert.ToInt32(reader["KBP_MaxSearchItems"]) : (object?)null,
                    KBP_EmailCheckForAccess = reader["KBP_EmailCheckForAccess"] != DBNull.Value ? (object)Convert.ToInt32(reader["KBP_EmailCheckForAccess"]) : (object?)null
                };
#pragma warning restore CS8601
            }

            return null;
        }

        // 3. Delete profile
        public async Task<int> DeleteProfileAsync(int accountId)
        {
            using var conn = new SqlConnection(GetConnectionString());
            using var cmd = new SqlCommand("prc_KAB_KAP_KaballaProfile", conn)
            {
                CommandType = CommandType.StoredProcedure
            };

            cmd.Parameters.AddWithValue("@iMethod", "PROFILE_DELETE");
            cmd.Parameters.AddWithValue("@iAccountID", accountId);
            cmd.Parameters.AddWithValue("@iECHO", 0);

            await conn.OpenAsync();
            return await cmd.ExecuteNonQueryAsync();
        }

        // 3a. Get profile for delete confirmation
        public async Task<AccountProfile?> GetProfileForDeleteAsync(int id)
        {
            using var conn = new SqlConnection(GetConnectionString());
            using var cmd = new SqlCommand("prc_KAB_KAP_KaballaProfile", conn)
            {
                CommandType = CommandType.StoredProcedure
            };

            cmd.Parameters.AddWithValue("@iMethod", "PROFILE_DELETE");
            cmd.Parameters.AddWithValue("@iAccountID", id);

            await conn.OpenAsync();
            using var reader = await cmd.ExecuteReaderAsync();

            if (await reader.ReadAsync())
            {
                return new AccountProfile
                {
                    KBP_ID = Convert.ToInt32(reader["KBP_ID"]),
                    KBP_Email = reader["KBP_Email"].ToString() ?? string.Empty,
                    KBP_FirstName = reader["KBP_FirstName"].ToString() ?? string.Empty,
                    KBP_MiddleName = reader["KBP_MiddleName"].ToString() ?? string.Empty,
                    KBP_LastName = reader["KBP_LastName"].ToString() ?? string.Empty,
                    KBP_LNG_ID = Convert.ToInt32(reader["KBP_LNG_ID"]),
                    KBP_COU_ID = (object?)(reader["KBP_COU_ID"] != DBNull.Value ? Convert.ToInt32(reader["KBP_COU_ID"]) : (int?)null),
                    KBP_PRO_ID = (object?)(reader["KBP_PRO_ID"] != DBNull.Value ? Convert.ToInt32(reader["KBP_PRO_ID"]) : (int?)null),
                    KBP_Description = reader["KBP_Description"].ToString() ?? string.Empty,
                    KBP_SecurityLevel = Convert.ToInt32(reader["KBP_SecurityLevel"]),
                    KBP_Birthday = reader["KBP_Birthday"] != DBNull.Value ? Convert.ToDateTime(reader["KBP_Birthday"]) : null,
                    KBP_TimeOfBirth = reader["KBP_TimeOfBirth"]?.ToString(),
                    KBP_BirthCity = reader["KBP_BirthCity"]?.ToString(),
                    KBP_LastSearchString = reader["KBP_LastSearchString"]?.ToString(),
                    KBP_DateLastSearch = reader["KBP_DateLastSearch"] != DBNull.Value ? Convert.ToDateTime(reader["KBP_DateLastSearch"]) : null
                };
            }

            return null;
        }

        // 4. Get profile for block/unblock
        public async Task<AccountProfile?> GetProfileForBlockAsync(int accountId)
        {
            using var conn = new SqlConnection(GetConnectionString());
            using var cmd = new SqlCommand("prc_KAB_KAP_KaballaProfile", conn)
            {
                CommandType = CommandType.StoredProcedure
            };

            cmd.Parameters.AddWithValue("@iMethod", "PROFILE_LIST");
            cmd.Parameters.AddWithValue("@iAccountID", accountId);

            await conn.OpenAsync();
            using var reader = await cmd.ExecuteReaderAsync();

            if (await reader.ReadAsync())
            {
                return new AccountProfile
                {
                    KBP_ID = reader.GetInt32(reader.GetOrdinal("KBP_ID")),
                    Name = (reader["Name"] as string) ?? string.Empty,
                    Email = (reader["Email"] as string) ?? string.Empty,
                    KBP_GEN_ID = reader["Gender"],
                    Language = (reader["Language"] as string) ?? string.Empty,
                    Country = (reader["Country"] as string) ?? string.Empty,
                    KBP_MaxSearchItems = reader["MaxSearchItems"],
                    KBP_SecurityLevel = reader.GetInt32(reader.GetOrdinal("SecurityLevel")),
                    KBP_EmailCheckForAccess = reader.GetInt32(reader.GetOrdinal("KBP_EmailCheckForAccess"))
                };
            }

            return null;
        }

        // 5. Execute block/unblock
        public async Task<int> SetAccountBlockingAsync(int accountId, int blocking)
        {
            using var conn = new SqlConnection(GetConnectionString());
            using var cmd = new SqlCommand("prc_KAB_KAP_KaballaProfile", conn)
            {
                CommandType = CommandType.StoredProcedure
            };

            cmd.Parameters.AddWithValue("@iMethod", "PROFILE_BLOCKACCOUNT");
            cmd.Parameters.AddWithValue("@iAccountID", accountId);
            cmd.Parameters.AddWithValue("@iBlocking", blocking);

            await conn.OpenAsync();
            return await cmd.ExecuteNonQueryAsync();
        }

        // 6. List all profiles
        public async Task<List<AccountProfile>> GetAllProfilesAsync()
        {
            var profiles = new List<AccountProfile>();

            using var conn = new SqlConnection(GetConnectionString());
            using var cmd = new SqlCommand("prc_KAB_KAP_KaballaProfile", conn)
            {
                CommandType = CommandType.StoredProcedure
            };

            cmd.Parameters.AddWithValue("@iMethod", "PROFILE_LIST");

            await conn.OpenAsync();
            using var reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                profiles.Add(new AccountProfile
                {
                    KBP_ID = Convert.ToInt32(reader["KBP_ID"]),
                    Name = reader["Name"].ToString() ?? string.Empty,
                    Email = reader["E-Mail"].ToString() ?? string.Empty,
                    KBP_GEN_ID = reader["Gender"],
                    Language = reader["Language"].ToString() ?? string.Empty,
                    Country = reader["Country"].ToString() ?? string.Empty,
                    KBP_MaxSearchItems = reader["Max Search Item"],
                    KBP_SecurityLevel = Convert.ToInt32(reader["Security Level"])
                });
            }

            return profiles;
        }
    }
}