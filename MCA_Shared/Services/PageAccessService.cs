using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using MCA_Shared.HELPERS;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace MCA_Shared.Services
{
    /// <summary>
    /// Manages per-user allowed header navigation pages stored in KAB.tbl_KAB_UPA_UserPageAccess.
    /// </summary>
    public class PageAccessService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<PageAccessService> _logger;

        public static readonly (string Key, string DisplayName)[] ManagedPages =
        {
            ("Kaballa", "Kaballa"),
            ("Horoscope", "Horoscope"),
            ("iChing", "iChing"),
            ("Tarot", "Tarot")
        };

        public PageAccessService(IConfiguration configuration, ILogger<PageAccessService> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        private string GetConnectionString()
            => ConnectionHelper.GetConnectionString(_configuration, "KABALLA", _logger);

        /// <summary>
        /// Returns the set of allowed page keys for a specific KAP_ID.
        /// If the user has no rows in tbl_KAB_UPA_UserPageAccess yet, all managed pages are returned by default.
        /// </summary>
        public async Task<HashSet<string>> GetAllowedPagesByAccountIdAsync(int accountId)
        {
            var result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (accountId <= 0)
            {
                foreach (var p in ManagedPages) result.Add(p.Key);
                return result;
            }

            try
            {
                await using var conn = new SqlConnection(GetConnectionString());
                await conn.OpenAsync();

                const string sql = @"
                    SELECT UPA_PageKey, UPA_IsAllowed
                    FROM [KAB].[tbl_KAB_UPA_UserPageAccess]
                    WHERE UPA_KAP_ID = @KapId";

                await using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@KapId", accountId);

                bool hasRows = false;
                await using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    hasRows = true;
                    var key = reader.GetString(0);
                    var allowed = reader.GetBoolean(1);
                    if (allowed) result.Add(key);
                }

                if (!hasRows)
                {
                    foreach (var p in ManagedPages) result.Add(p.Key);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not load page access for AccountID {AccountId}; defaulting to all managed pages.", accountId);
                foreach (var p in ManagedPages) result.Add(p.Key);
            }

            return result;
        }

        /// <summary>
        /// Returns the allowed page keys for the current HTTP user.
        /// Admins and unauthenticated visitors receive all managed pages.
        /// </summary>
        public async Task<HashSet<string>> GetAllowedPagesForUserAsync(ClaimsPrincipal? user)
        {
            if (user?.Identity?.IsAuthenticated != true || user.IsInRole("Admin"))
            {
                return ManagedPages.Select(p => p.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
            }

            var accountIdClaim = user.FindFirst("AccountID")?.Value;
            if (int.TryParse(accountIdClaim, out var accountId) && accountId > 0)
            {
                return await GetAllowedPagesByAccountIdAsync(accountId);
            }

            return ManagedPages.Select(p => p.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Saves the allowed page keys for a non-admin user in KAB.tbl_KAB_UPA_UserPageAccess.
        /// </summary>
        public async Task SaveAllowedPagesAsync(int accountId, IEnumerable<string> allowedKeys)
        {
            var allowedSet = new HashSet<string>(allowedKeys ?? Array.Empty<string>(), StringComparer.OrdinalIgnoreCase);

            await using var conn = new SqlConnection(GetConnectionString());
            await conn.OpenAsync();

            const string sql = @"
                IF EXISTS (SELECT 1 FROM [KAB].[tbl_KAB_UPA_UserPageAccess] WHERE UPA_KAP_ID = @KapId AND UPA_PageKey = @PageKey)
                BEGIN
                    UPDATE [KAB].[tbl_KAB_UPA_UserPageAccess]
                    SET UPA_IsAllowed = @IsAllowed, UPA_UpdatedDate = GETDATE()
                    WHERE UPA_KAP_ID = @KapId AND UPA_PageKey = @PageKey;
                END
                ELSE
                BEGIN
                    INSERT INTO [KAB].[tbl_KAB_UPA_UserPageAccess] (UPA_KAP_ID, UPA_PageKey, UPA_IsAllowed, UPA_UpdatedDate)
                    VALUES (@KapId, @PageKey, @IsAllowed, GETDATE());
                END";

            foreach (var page in ManagedPages)
            {
                await using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@KapId", accountId);
                cmd.Parameters.AddWithValue("@PageKey", page.Key);
                cmd.Parameters.AddWithValue("@IsAllowed", allowedSet.Contains(page.Key));
                await cmd.ExecuteNonQueryAsync();
            }
        }
    }
}
