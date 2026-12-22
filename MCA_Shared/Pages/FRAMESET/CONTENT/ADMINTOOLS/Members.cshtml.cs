using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MCA_Shared.HELPERS;
using MCA_Shared.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace MCA_Shared.Pages.FRAMESET.CONTENT.ADMINTOOLS
{
    public class MembersModel : PageModel
    {
        private readonly IConfiguration _configuration;
        private readonly LcmService _lcmService;
        private readonly PageAccessService _pageAccessService;
        private readonly ILogger<MembersModel> _logger;

        public MembersModel(
            IConfiguration configuration,
            LcmService lcmService,
            PageAccessService pageAccessService,
            ILogger<MembersModel> logger)
        {
            _configuration = configuration;
            _lcmService = lcmService;
            _pageAccessService = pageAccessService;
            _logger = logger;
        }

        public Dictionary<int, string> LcmLabels { get; set; } = new();
        public List<MemberRow> Members { get; set; } = new();
        public string? StatusMessage { get; set; }
        public string? ErrorMessage { get; set; }

        [BindProperty]
        public int? EditId { get; set; }

        [BindProperty]
        public bool IsEditorOpen { get; set; }

        [BindProperty]
        public string InputUserId { get; set; } = string.Empty;

        [BindProperty]
        public string? InputPassword { get; set; }

        [BindProperty]
        public int InputSecurityLevel { get; set; } = 1;

        [BindProperty]
        public bool InputIsBlocked { get; set; }

        [BindProperty]
        public List<string> SelectedPages { get; set; } = new();

        public string GetLabel(int labelNr)
            => LcmLabels.TryGetValue(labelNr, out var text)
                ? text
                : $"[Label #{labelNr} ontbreekt in LCM voor Card 33]";

        private string GetKaballaConnectionString()
            => ConnectionHelper.GetConnectionString(_configuration, "KABALLA", _logger);

        public async Task<IActionResult> OnGetAsync(int? editId = null, bool isNew = false)
        {
            if (!SecurityHelper.IsAdmin(this))
            {
                return RedirectToPage("/Logon/Logon");
            }

            await InitPageAsync();

            if (isNew)
            {
                IsEditorOpen = true;
                EditId = null;
                InputUserId = string.Empty;
                InputPassword = string.Empty;
                InputSecurityLevel = 1;
                InputIsBlocked = false;
                SelectedPages = PageAccessService.ManagedPages.Select(p => p.Key).ToList();
            }
            else if (editId.HasValue)
            {
                await LoadUserForEditAsync(editId.Value);
            }

            return Page();
        }

        public async Task<IActionResult> OnPostSaveAsync()
        {
            if (!SecurityHelper.IsAdmin(this))
            {
                return RedirectToPage("/Logon/Logon");
            }

            await InitPageAsync();
            IsEditorOpen = true;

            var userId = (InputUserId ?? string.Empty).Trim();
            var password = (InputPassword ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(userId))
            {
                ErrorMessage = "User ID / Email is required.";
                return Page();
            }

            if (!EditId.HasValue && password.Length < 6)
            {
                ErrorMessage = GetLabel(19);
                return Page();
            }

            if (EditId.HasValue && !string.IsNullOrEmpty(password) && password.Length < 6)
            {
                ErrorMessage = GetLabel(19);
                return Page();
            }

            try
            {
                await using var conn = new SqlConnection(GetKaballaConnectionString());
                await conn.OpenAsync();

                // Check duplicate UserID
                const string dupSql = @"
                    SELECT COUNT(1)
                    FROM [KAB].[tbl_KAB_KAP_KaballaPassword]
                    WHERE KAP_UserID = @UserId
                      AND (@Id IS NULL OR KAP_ID <> @Id)";
                await using (var dupCmd = new SqlCommand(dupSql, conn))
                {
                    dupCmd.Parameters.AddWithValue("@UserId", userId);
                    dupCmd.Parameters.AddWithValue("@Id", EditId.HasValue ? EditId.Value : DBNull.Value);
                    var count = Convert.ToInt32(await dupCmd.ExecuteScalarAsync());
                    if (count > 0)
                    {
                        ErrorMessage = $"User '{userId}' already exists.";
                        return Page();
                    }
                }

                int savedId;
                int blockedInt = InputIsBlocked ? 1 : 0;

                if (EditId.HasValue && (InputSecurityLevel != 99 || InputIsBlocked))
                {
                    if (await IsLastActiveAdminAsync(conn, EditId.Value))
                    {
                        ErrorMessage = GetLabel(23);
                        return Page();
                    }
                }

                if (EditId.HasValue)
                {
                    if (!string.IsNullOrEmpty(password))
                    {
                        const string updSql = @"
                            UPDATE [KAB].[tbl_KAB_KAP_KaballaPassword]
                            SET KAP_UserID = @UserId,
                                KAP_Password = @Password,
                                KAP_SecurityLevel = @SecLevel,
                                KAP_AccountBlocked = @Blocked
                            WHERE KAP_ID = @Id";
                        await using var cmd = new SqlCommand(updSql, conn);
                        cmd.Parameters.AddWithValue("@Id", EditId.Value);
                        cmd.Parameters.AddWithValue("@UserId", userId);
                        cmd.Parameters.AddWithValue("@Password", password);
                        cmd.Parameters.AddWithValue("@SecLevel", InputSecurityLevel);
                        cmd.Parameters.AddWithValue("@Blocked", blockedInt);
                        await cmd.ExecuteNonQueryAsync();
                    }
                    else
                    {
                        const string updSql = @"
                            UPDATE [KAB].[tbl_KAB_KAP_KaballaPassword]
                            SET KAP_UserID = @UserId,
                                KAP_SecurityLevel = @SecLevel,
                                KAP_AccountBlocked = @Blocked
                            WHERE KAP_ID = @Id";
                        await using var cmd = new SqlCommand(updSql, conn);
                        cmd.Parameters.AddWithValue("@Id", EditId.Value);
                        cmd.Parameters.AddWithValue("@UserId", userId);
                        cmd.Parameters.AddWithValue("@SecLevel", InputSecurityLevel);
                        cmd.Parameters.AddWithValue("@Blocked", blockedInt);
                        await cmd.ExecuteNonQueryAsync();
                    }

                    savedId = EditId.Value;
                }
                else
                {
                    const string insSql = @"
                        INSERT INTO [KAB].[tbl_KAB_KAP_KaballaPassword]
                            (KAP_UserID, KAP_Password, KAP_NumberLogon, KAP_SecurityLevel, KAP_CreateDate, KAP_AccountBlocked, KAP_AgreeStatus)
                        OUTPUT INSERTED.KAP_ID
                        VALUES
                            (@UserId, @Password, 0, @SecLevel, GETDATE(), @Blocked, 1)";
                    await using var cmd = new SqlCommand(insSql, conn);
                    cmd.Parameters.AddWithValue("@UserId", userId);
                    cmd.Parameters.AddWithValue("@Password", password);
                    cmd.Parameters.AddWithValue("@SecLevel", InputSecurityLevel);
                    cmd.Parameters.AddWithValue("@Blocked", blockedInt);
                    savedId = Convert.ToInt32(await cmd.ExecuteScalarAsync());
                }

                if (InputSecurityLevel != 99)
                {
                    await _pageAccessService.SaveAllowedPagesAsync(savedId, SelectedPages);
                }

                TempData["MembersStatus"] = $"Saved: {userId}";
                return RedirectToPage("/FRAMESET/CONTENT/ADMINTOOLS/Members", new { editId = savedId });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving member {UserId}", userId);
                ErrorMessage = ex.Message;
                return Page();
            }
        }

        public async Task<IActionResult> OnPostDeleteAsync(int id)
        {
            if (!SecurityHelper.IsAdmin(this))
            {
                return RedirectToPage("/Logon/Logon");
            }

            var currentAccountIdClaim = User.FindFirst("AccountID")?.Value;
            if (int.TryParse(currentAccountIdClaim, out var currentAccountId) && currentAccountId == id)
            {
                TempData["MembersError"] = "You cannot delete your own active admin account.";
                return RedirectToPage("/FRAMESET/CONTENT/ADMINTOOLS/Members");
            }

            try
            {
                await using var conn = new SqlConnection(GetKaballaConnectionString());
                await conn.OpenAsync();

                if (await IsLastActiveAdminAsync(conn, id))
                {
                    var languageId = LcmService.ResolveLanguageId(HttpContext);
                    LcmLabels = await _lcmService.GetLabelsForCardAsync(1, 11, 33, languageId);
                    TempData["MembersError"] = GetLabel(23);
                    return RedirectToPage("/FRAMESET/CONTENT/ADMINTOOLS/Members");
                }

                const string delAccessSql = "DELETE FROM [KAB].[tbl_KAB_UPA_UserPageAccess] WHERE UPA_KAP_ID = @Id";
                await using (var cmd1 = new SqlCommand(delAccessSql, conn))
                {
                    cmd1.Parameters.AddWithValue("@Id", id);
                    await cmd1.ExecuteNonQueryAsync();
                }

                const string delUserSql = "DELETE FROM [KAB].[tbl_KAB_KAP_KaballaPassword] WHERE KAP_ID = @Id";
                await using (var cmd2 = new SqlCommand(delUserSql, conn))
                {
                    cmd2.Parameters.AddWithValue("@Id", id);
                    await cmd2.ExecuteNonQueryAsync();
                }

                TempData["MembersStatus"] = "User deleted.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting member {Id}", id);
                TempData["MembersError"] = ex.Message;
            }

            return RedirectToPage("/FRAMESET/CONTENT/ADMINTOOLS/Members");
        }

        private static async Task<bool> IsLastActiveAdminAsync(SqlConnection conn, int targetId)
        {
            const string targetSql = @"
                SELECT ISNULL(KAP_SecurityLevel, 0), ISNULL(KAP_AccountBlocked, 0)
                FROM [KAB].[tbl_KAB_KAP_KaballaPassword]
                WHERE KAP_ID = @Id";
            bool targetIsActiveAdmin = false;
            await using (var cmd = new SqlCommand(targetSql, conn))
            {
                cmd.Parameters.AddWithValue("@Id", targetId);
                await using var reader = await cmd.ExecuteReaderAsync();
                if (await reader.ReadAsync())
                {
                    targetIsActiveAdmin = reader.GetInt32(0) == 99 && reader.GetInt32(1) == 0;
                }
            }

            if (!targetIsActiveAdmin) return false;

            const string otherAdminsSql = @"
                SELECT COUNT(1)
                FROM [KAB].[tbl_KAB_KAP_KaballaPassword]
                WHERE KAP_ID <> @Id
                  AND ISNULL(KAP_SecurityLevel, 0) = 99
                  AND ISNULL(KAP_AccountBlocked, 0) = 0";
            await using var countCmd = new SqlCommand(otherAdminsSql, conn);
            countCmd.Parameters.AddWithValue("@Id", targetId);
            var otherCount = Convert.ToInt32(await countCmd.ExecuteScalarAsync());
            return otherCount == 0;
        }

        private async Task InitPageAsync()
        {
            ViewData["HeaderActive"] = "Admin";
            ViewData["Section"] = "ADMINTOOLS";
            ViewData["LeftNavPath"] = "/Pages/FRAMESET/LEFT_NAV/LN_Admintools.cshtml";
            ViewData["LeftNavSection"] = "Members";
            ViewData["ActivePage"] = "Members";

            var languageId = LcmService.ResolveLanguageId(HttpContext);
            LcmLabels = await _lcmService.GetLabelsForCardAsync(1, 11, 33, languageId);

            if (TempData["MembersStatus"] is string status) StatusMessage = status;
            if (TempData["MembersError"] is string err) ErrorMessage = err;

            await LoadMembersAsync();
        }

        private async Task LoadMembersAsync()
        {
            Members.Clear();
            await using var conn = new SqlConnection(GetKaballaConnectionString());
            await conn.OpenAsync();

            const string sql = @"
                SELECT KAP_ID,
                       ISNULL(KAP_UserID, '') AS KAP_UserID,
                       ISNULL(KAP_SecurityLevel, 1) AS KAP_SecurityLevel,
                       ISNULL(KAP_AccountBlocked, 0) AS KAP_AccountBlocked,
                       KAP_LastLogon
                FROM [KAB].[tbl_KAB_KAP_KaballaPassword]
                ORDER BY KAP_SecurityLevel DESC, KAP_UserID ASC";

            await using var cmd = new SqlCommand(sql, conn);
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                Members.Add(new MemberRow
                {
                    Id = reader.GetInt32(0),
                    UserId = reader.GetString(1),
                    SecurityLevel = reader.GetInt32(2),
                    IsBlocked = reader.GetInt32(3) == 1,
                    LastLogon = reader.IsDBNull(4) ? null : reader.GetDateTime(4)
                });
            }
        }

        private async Task LoadUserForEditAsync(int id)
        {
            var member = Members.FirstOrDefault(m => m.Id == id);
            if (member == null) return;

            IsEditorOpen = true;
            EditId = member.Id;
            InputUserId = member.UserId;
            InputPassword = string.Empty;
            InputSecurityLevel = member.SecurityLevel;
            InputIsBlocked = member.IsBlocked;

            if (member.SecurityLevel != 99)
            {
                var allowed = await _pageAccessService.GetAllowedPagesByAccountIdAsync(member.Id);
                SelectedPages = allowed.ToList();
            }
            else
            {
                SelectedPages = PageAccessService.ManagedPages.Select(p => p.Key).ToList();
            }
        }

        public class MemberRow
        {
            public int Id { get; set; }
            public string UserId { get; set; } = string.Empty;
            public int SecurityLevel { get; set; }
            public bool IsBlocked { get; set; }
            public DateTime? LastLogon { get; set; }
        }
    }
}
