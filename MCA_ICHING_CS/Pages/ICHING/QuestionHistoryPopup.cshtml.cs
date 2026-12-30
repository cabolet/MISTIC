/*
 * Project : MCA MISTIC (MCA_ICHING_CS)
 * File    : QuestionHistoryPopup.cshtml.cs
 * Version : 01.01.141
 * Purpose : Popup PageModel showing iChing hexagram history for a question (ICQ_ID)
 *           and managing ICQ_KeepHistory delete-protection lock.
 */
using System.Data;
using MCA_Shared.HELPERS;
using MCA_Shared.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace MCA_ICHING_CS.Pages.ICHING
{
    public class QuestionHistoryPopupModel : PageModel
    {
        private readonly IConfiguration _config;
        private readonly ILogger<QuestionHistoryPopupModel> _logger;
        private readonly LcmService _lcmService;

        public QuestionHistoryPopupModel(
            IConfiguration config,
            ILogger<QuestionHistoryPopupModel> logger,
            LcmService lcmService)
        {
            _config = config;
            _logger = logger;
            _lcmService = lcmService;
        }

        [BindProperty(SupportsGet = true)]
        public int IcqId { get; set; }

        [BindProperty]
        public bool KeepHistory { get; set; }

        [BindProperty(SupportsGet = true)]
        public int BaseVersion { get; set; } = 0;

        public int EffectiveBaseVersion { get; private set; } = 2;
        public string ActiveLanguageCode { get; private set; } = "NL";
        public string QuestionText { get; private set; } = string.Empty;
        public List<HistoryRow> HistoryRows { get; private set; } = new();
        public Dictionary<(int CardId, int LabelNumber), string> LcmLabels { get; private set; } = new();
        public bool SavedJustNow { get; private set; }
        public string? ErrorMessage { get; private set; }

        public sealed class HistoryRow
        {
            public int Id { get; set; }
            public DateTime CastDate { get; set; }
            public string Lines { get; set; } = string.Empty;
            public int PrimaryHexagram { get; set; }
            public int? FutureHexagram { get; set; }
            public string? ChangingLines { get; set; }
            public string CastMethod { get; set; } = "ALL";
        }

        public string GetLabel(int labelNumber)
            => LcmService.GetLabel(LcmLabels, 303, labelNumber);

        public async Task OnGetAsync(bool saved = false)
        {
            SavedJustNow = saved;
            await LoadDataAsync();
        }

        public async Task<IActionResult> OnGetHexagramTextAsync(int hexNum, int versionLngId)
        {
            if (hexNum < 1 || hexNum > 64 || versionLngId < 1 || versionLngId > 3)
            {
                return new JsonResult(new { found = false });
            }

            try
            {
                string connStr = ConnectionHelper.GetIChingConnectionString(_config, _logger);
                await using var conn = new SqlConnection(connStr);
                await conn.OpenAsync();
                await using var cmd = new SqlCommand("[ICH].[prc_ICH_ICQ_UserQuestions]", conn)
                {
                    CommandType = CommandType.StoredProcedure
                };
                cmd.Parameters.AddWithValue("@iMethod", "GET_HEXAGRAM_TEXT");
                cmd.Parameters.AddWithValue("@HTG_Number", hexNum);
                cmd.Parameters.AddWithValue("@HXT_LNG_ID", versionLngId);

                await using var rdr = await cmd.ExecuteReaderAsync();
                if (!await rdr.ReadAsync())
                {
                    return new JsonResult(new { found = false });
                }

                return new JsonResult(new
                {
                    found = true,
                    hexNumber = rdr.GetInt32(rdr.GetOrdinal("HTG_Number")),
                    svg = rdr.GetString(rdr.GetOrdinal("HTG_SVG")),
                    name = rdr.GetString(rdr.GetOrdinal("HGN_HextagramName")),
                    title = rdr.GetString(rdr.GetOrdinal("HXT_Title")),
                    trigrams = rdr.GetString(rdr.GetOrdinal("HXT_Trigrams")),
                    introduction = rdr.GetString(rdr.GetOrdinal("HXT_Introduction")),
                    judgment = rdr.GetString(rdr.GetOrdinal("HXT_Judgment")),
                    judgmentText = rdr.GetString(rdr.GetOrdinal("HXT_JudgmentText")),
                    image = rdr.GetString(rdr.GetOrdinal("HXT_Image")),
                    imageText = rdr.GetString(rdr.GetOrdinal("HXT_ImageText")),
                    commentary = rdr.GetString(rdr.GetOrdinal("HXT_Commentary"))
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading hexagram text for HTG={Hex}, LNG={Lng}", hexNum, versionLngId);
                return new JsonResult(new { found = false, error = ex.Message });
            }
        }

        public async Task<IActionResult> OnPostSaveLockAsync()
        {
            int languageId = LcmService.ResolveLanguageId(HttpContext);
            LcmLabels = await _lcmService.GetLabelsForFormAsync(3, 303, languageId);

            string? userName = User.Identity?.Name;
            if (User.Identity?.IsAuthenticated != true || string.IsNullOrWhiteSpace(userName) || IcqId <= 0)
            {
                return Page();
            }

            int gudId = await ResolveGudIdAsync(userName, User.FindFirst("AccountID")?.Value);
            int urdId = await ResolveActiveUrdIdAsync(userName);

            try
            {
                string connStr = ConnectionHelper.GetIChingConnectionString(_config, _logger);
                await using var conn = new SqlConnection(connStr);
                await conn.OpenAsync();
                await using var cmd = new SqlCommand("[ICH].[prc_ICH_ICQ_UserQuestions]", conn)
                {
                    CommandType = CommandType.StoredProcedure
                };
                cmd.Parameters.AddWithValue("@iMethod", "SET_KEEP_HISTORY");
                cmd.Parameters.AddWithValue("@ICQ_ID", IcqId);
                cmd.Parameters.AddWithValue("@ICQ_GUD_ID", gudId);
                cmd.Parameters.AddWithValue("@ICQ_URD_ID", urdId);
                cmd.Parameters.AddWithValue("@ICQ_KeepHistory", KeepHistory);

                await cmd.ExecuteNonQueryAsync();
                return RedirectToPage(new { icqId = IcqId, saved = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating KeepHistory for ICQ_ID={IcqId}", IcqId);
                ErrorMessage = ex.Message;
                await LoadDataAsync();
                return Page();
            }
        }

        public async Task<IActionResult> OnPostDeleteHistoryAsync(int deleteIhsId)
        {
            int languageId = LcmService.ResolveLanguageId(HttpContext);
            LcmLabels = await _lcmService.GetLabelsForFormAsync(3, 303, languageId);

            string? userName = User.Identity?.Name;
            if (User.Identity?.IsAuthenticated != true || string.IsNullOrWhiteSpace(userName) || IcqId <= 0 || deleteIhsId <= 0)
            {
                return Page();
            }

            int gudId = await ResolveGudIdAsync(userName, User.FindFirst("AccountID")?.Value);
            int urdId = await ResolveActiveUrdIdAsync(userName);

            try
            {
                string connStr = ConnectionHelper.GetIChingConnectionString(_config, _logger);
                await using var conn = new SqlConnection(connStr);
                await conn.OpenAsync();
                await using var cmd = new SqlCommand("[ICH].[prc_ICH_ICQ_UserQuestions]", conn)
                {
                    CommandType = CommandType.StoredProcedure
                };
                cmd.Parameters.AddWithValue("@iMethod", "DELETE_HISTORY");
                cmd.Parameters.AddWithValue("@IHS_ID", deleteIhsId);
                cmd.Parameters.AddWithValue("@ICQ_ID", IcqId);
                cmd.Parameters.AddWithValue("@ICQ_GUD_ID", gudId);
                cmd.Parameters.AddWithValue("@ICQ_URD_ID", urdId);

                await cmd.ExecuteNonQueryAsync();
                return RedirectToPage(new { icqId = IcqId, saved = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting history IHS_ID={IhsId} for ICQ_ID={IcqId}", deleteIhsId, IcqId);
                ErrorMessage = ex.Message;
                await LoadDataAsync();
                return Page();
            }
        }

        private async Task LoadDataAsync()
        {
            int languageId = LcmService.ResolveLanguageId(HttpContext);
            ActiveLanguageCode = languageId switch { 1 => "EN", 2 => "NL", 3 => "FR", 4 => "DE", _ => "EN" };
            EffectiveBaseVersion = BaseVersion is >= 1 and <= 3 ? BaseVersion : 2;
            LcmLabels = await _lcmService.GetLabelsForFormAsync(3, 303, languageId);

            string? userName = User.Identity?.Name;
            if (User.Identity?.IsAuthenticated != true || string.IsNullOrWhiteSpace(userName) || IcqId <= 0)
            {
                return;
            }

            int gudId = await ResolveGudIdAsync(userName, User.FindFirst("AccountID")?.Value);
            int urdId = await ResolveActiveUrdIdAsync(userName);

            string connStr = ConnectionHelper.GetIChingConnectionString(_config, _logger);
            await using var conn = new SqlConnection(connStr);
            await conn.OpenAsync();

            await using (var qCmd = new SqlCommand("[ICH].[prc_ICH_ICQ_UserQuestions]", conn) { CommandType = CommandType.StoredProcedure })
            {
                qCmd.Parameters.AddWithValue("@iMethod", "GET_QUESTIONS");
                qCmd.Parameters.AddWithValue("@ICQ_GUD_ID", gudId);
                qCmd.Parameters.AddWithValue("@ICQ_URD_ID", urdId);
                await using var rdr = await qCmd.ExecuteReaderAsync();
                while (await rdr.ReadAsync())
                {
                    if (rdr.GetInt32(rdr.GetOrdinal("ICQ_ID")) == IcqId)
                    {
                        QuestionText = rdr.GetString(rdr.GetOrdinal("ICQ_Question"));
                        KeepHistory = rdr.GetBoolean(rdr.GetOrdinal("ICQ_KeepHistory"));
                        break;
                    }
                }
            }

            await using (var hCmd = new SqlCommand("[ICH].[prc_ICH_ICQ_UserQuestions]", conn) { CommandType = CommandType.StoredProcedure })
            {
                hCmd.Parameters.AddWithValue("@iMethod", "GET_BY_QUESTION");
                hCmd.Parameters.AddWithValue("@ICQ_ID", IcqId);
                hCmd.Parameters.AddWithValue("@ICQ_GUD_ID", gudId);
                hCmd.Parameters.AddWithValue("@ICQ_URD_ID", urdId);
                await using var rdr = await hCmd.ExecuteReaderAsync();
                HistoryRows.Clear();
                while (await rdr.ReadAsync())
                {
                    int futOrd = rdr.GetOrdinal("IHS_FutureHexagram");
                    int chgOrd = rdr.GetOrdinal("IHS_ChangingLines");
                    int mthOrd = rdr.GetOrdinal("IHS_CastMethod");
                    HistoryRows.Add(new HistoryRow
                    {
                        Id = rdr.GetInt32(rdr.GetOrdinal("IHS_ID")),
                        CastDate = rdr.GetDateTime(rdr.GetOrdinal("IHS_CastDate")),
                        Lines = rdr.GetString(rdr.GetOrdinal("IHS_Lines")),
                        PrimaryHexagram = rdr.GetInt32(rdr.GetOrdinal("IHS_PrimaryHexagram")),
                        FutureHexagram = rdr.IsDBNull(futOrd) ? null : rdr.GetInt32(futOrd),
                        ChangingLines = rdr.IsDBNull(chgOrd) ? null : rdr.GetString(chgOrd),
                        CastMethod = rdr.IsDBNull(mthOrd) ? "ALL" : rdr.GetString(mthOrd)
                    });
                }
            }
        }

        private async Task<int> ResolveGudIdAsync(string userName, string? accountIdClaim)
        {
            if (int.TryParse(accountIdClaim, out int claimId) && claimId > 0)
            {
                return claimId;
            }

            string connStr = ConnectionHelper.GetSharedConnectionString(_config, _logger);
            await using var conn = new SqlConnection(connStr);
            await conn.OpenAsync();
            const string sql = @"
                SELECT TOP 1 GUD_ID
                FROM [SHA].[tbl_SHA_GUD_GlobalUserDB]
                WHERE GUD_UserName = @UserName OR GUD_Email = @UserName;";
            await using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@UserName", userName);
            var res = await cmd.ExecuteScalarAsync();
            return res != null && res != DBNull.Value ? Convert.ToInt32(res) : 0;
        }

        private async Task<int> ResolveActiveUrdIdAsync(string userName)
        {
            if (int.TryParse(Request.Cookies["MCA_ActiveUrdId"], out int cookieUrdId) && cookieUrdId > 0)
            {
                return cookieUrdId;
            }

            string connStr = ConnectionHelper.GetHoroscopeConnectionString(_config, _logger);
            await using var conn = new SqlConnection(connStr);
            await conn.OpenAsync();
            const string sql = @"
                SELECT TOP 1 URD_ID
                FROM [HOR].[tbl_HOR_URD_UserRadixData]
                WHERE URD_User = @UserName
                  AND ISNULL(URD_Parent_URD_ID, 0) = 0
                ORDER BY ISNULL(URD_IsSelected, 0) DESC, URD_ID ASC;";
            await using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@UserName", userName);
            var res = await cmd.ExecuteScalarAsync();
            return res != null && res != DBNull.Value ? Convert.ToInt32(res) : 0;
        }
    }
}
