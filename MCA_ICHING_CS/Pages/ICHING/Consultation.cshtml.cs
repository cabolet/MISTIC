/*
 * Project : MCA MISTIC (MCA_ICHING_CS)
 * File    : Consultation.cshtml.cs
 * Version : 01.01.141
 * Purpose : PageModel for iChing Consultation question input, update-by-ID, soft-delete and history.
 *           Uses [ICH].[prc_ICH_ICQ_UserQuestions] and LCM (PRJ=3, FRM=302, CRD=302).
 */
using System.Data;
using MCA_ICHING_CS.Services;
using MCA_Shared.HELPERS;
using MCA_Shared.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace MCA_ICHING_CS.Pages.ICHING
{
    public class ConsultationModel : PageModel
    {
        private readonly IConfiguration _config;
        private readonly ILogger<ConsultationModel> _logger;
        private readonly LcmService _lcmService;

        public ConsultationModel(
            IConfiguration config,
            ILogger<ConsultationModel> logger,
            LcmService lcmService)
        {
            _config = config;
            _logger = logger;
            _lcmService = lcmService;
        }

        [BindProperty]
        public string QuestionText { get; set; } = string.Empty;

        [BindProperty]
        public int SelectedQuestionId { get; set; }

        [BindProperty]
        public string CastLines { get; set; } = string.Empty;

        [BindProperty]
        public string CastMethod { get; set; } = "ALL";

        public bool IsSaved { get; private set; }
        public string? OutcomeSavedMessage { get; private set; }
        public List<UserQuestionItem> Questions { get; set; } = new();
        public Dictionary<(int CardId, int LabelNumber), string> LcmLabels { get; private set; } = new();
        public int ActiveGudId { get; private set; }
        public int ActiveUrdId { get; private set; }
        public string? ErrorMessage { get; set; }

        public sealed class UserQuestionItem
        {
            public int Id { get; set; }
            public string Question { get; set; } = string.Empty;
            public DateTime FirstAsked { get; set; }
            public DateTime LastAsked { get; set; }
            public bool KeepHistory { get; set; }
            public int HistoryCount { get; set; }
        }

        public string GetLabel(int labelNumber)
            => LcmService.GetLabel(LcmLabels, 302, labelNumber);

        public string GetCastLabel(int labelNumber)
            => LcmService.GetLabel(LcmLabels, 304, labelNumber);

        public async Task OnGetAsync(int? savedId = null, bool outcomeSaved = false, string? lines = null)
        {
            await InitializePageAsync();
            if (savedId.HasValue && savedId.Value > 0 && string.IsNullOrEmpty(ErrorMessage))
            {
                var item = Questions.FirstOrDefault(q => q.Id == savedId.Value);
                if (item != null)
                {
                    SelectedQuestionId = item.Id;
                    QuestionText = item.Question;
                    IsSaved = true;
                }
            }
            if (!string.IsNullOrWhiteSpace(lines))
            {
                CastLines = lines;
            }
            if (outcomeSaved && string.IsNullOrEmpty(ErrorMessage))
            {
                OutcomeSavedMessage = GetCastLabel(17);
            }
        }

        public async Task<IActionResult> OnGetHexagramSvgAsync(int hexNum)
        {
            if (hexNum < 1 || hexNum > 64)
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
                cmd.Parameters.AddWithValue("@iMethod", "GET_HEXAGRAM_SVG");
                cmd.Parameters.AddWithValue("@HTG_Number", hexNum);

                await using var rdr = await cmd.ExecuteReaderAsync();
                if (!await rdr.ReadAsync())
                {
                    return new JsonResult(new { found = false });
                }

                string svg = rdr.GetString(rdr.GetOrdinal("HTG_SVG"));
                return new JsonResult(new { found = !string.IsNullOrEmpty(svg), svg });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading hexagram SVG for HTG={Hex}", hexNum);
                return new JsonResult(new { found = false });
            }
        }

        public async Task<IActionResult> OnPostSaveAsync()
        {
            await InitializePageAsync();
            if (!string.IsNullOrEmpty(ErrorMessage))
            {
                return Page();
            }

            string trimmed = (QuestionText ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(trimmed))
            {
                IsSaved = false;
                return Page();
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
                cmd.Parameters.AddWithValue("@iMethod", "SAVE_QUESTION");
                cmd.Parameters.AddWithValue("@ICQ_ID", SelectedQuestionId > 0 ? SelectedQuestionId : DBNull.Value);
                cmd.Parameters.AddWithValue("@ICQ_GUD_ID", ActiveGudId);
                cmd.Parameters.AddWithValue("@ICQ_URD_ID", ActiveUrdId);
                cmd.Parameters.AddWithValue("@ICQ_Question", trimmed);

                object? result = await cmd.ExecuteScalarAsync();
                int savedId = result != null && result != DBNull.Value ? Convert.ToInt32(result) : 0;
                return RedirectToPage(new { savedId });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving iChing question for GUD_ID={GudId}, URD_ID={UrdId}", ActiveGudId, ActiveUrdId);
                ErrorMessage = ex.Message;
                return Page();
            }
        }

        public async Task<IActionResult> OnPostDeleteAsync(int deleteId)
        {
            await InitializePageAsync();
            if (!string.IsNullOrEmpty(ErrorMessage) || deleteId <= 0)
            {
                return Page();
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
                cmd.Parameters.AddWithValue("@iMethod", "DELETE_QUESTION");
                cmd.Parameters.AddWithValue("@ICQ_ID", deleteId);
                cmd.Parameters.AddWithValue("@ICQ_GUD_ID", ActiveGudId);
                cmd.Parameters.AddWithValue("@ICQ_URD_ID", ActiveUrdId);

                await cmd.ExecuteNonQueryAsync();
                return RedirectToPage();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting iChing question ICQ_ID={DeleteId}", deleteId);
                ErrorMessage = ex.Message;
                return Page();
            }
        }

        public async Task<IActionResult> OnPostSaveOutcomeAsync()
        {
            await InitializePageAsync();
            if (!string.IsNullOrEmpty(ErrorMessage))
            {
                return Page();
            }

            int targetQuestionId = SelectedQuestionId;
            if (targetQuestionId <= 0)
            {
                string trimmedQ = (QuestionText ?? string.Empty).Trim();
                if (string.IsNullOrWhiteSpace(trimmedQ))
                {
                    ErrorMessage = GetCastLabel(16);
                    return Page();
                }

                string qConnStr = ConnectionHelper.GetIChingConnectionString(_config, _logger);
                await using var qConn = new SqlConnection(qConnStr);
                await qConn.OpenAsync();
                await using var qCmd = new SqlCommand("[ICH].[prc_ICH_ICQ_UserQuestions]", qConn)
                {
                    CommandType = CommandType.StoredProcedure
                };
                qCmd.Parameters.AddWithValue("@iMethod", "SAVE_QUESTION");
                qCmd.Parameters.AddWithValue("@ICQ_GUD_ID", ActiveGudId);
                qCmd.Parameters.AddWithValue("@ICQ_URD_ID", ActiveUrdId);
                qCmd.Parameters.AddWithValue("@ICQ_Question", trimmedQ);
                object? qRes = await qCmd.ExecuteScalarAsync();
                targetQuestionId = qRes != null && qRes != DBNull.Value ? Convert.ToInt32(qRes) : 0;
            }

            if (targetQuestionId <= 0)
            {
                ErrorMessage = GetCastLabel(16);
                return Page();
            }

            int[] parsedLines = (CastLines ?? string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(s => int.TryParse(s, out int v) ? v : 0)
                .ToArray();

            var outcome = IChingCalculator.Evaluate(parsedLines);
            if (outcome == null)
            {
                return Page();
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
                cmd.Parameters.AddWithValue("@iMethod", "ADD_HISTORY");
                cmd.Parameters.AddWithValue("@ICQ_ID", targetQuestionId);
                cmd.Parameters.AddWithValue("@ICQ_GUD_ID", ActiveGudId);
                cmd.Parameters.AddWithValue("@ICQ_URD_ID", ActiveUrdId);
                cmd.Parameters.AddWithValue("@IHS_Lines", string.Join(",", outcome.Lines));
                cmd.Parameters.AddWithValue("@IHS_PrimaryHexagram", outcome.PrimaryNumber);
                cmd.Parameters.AddWithValue("@IHS_FutureHexagram", outcome.FutureNumber.HasValue ? outcome.FutureNumber.Value : DBNull.Value);
                cmd.Parameters.AddWithValue("@IHS_ChangingLines", outcome.ChangingLines.Length > 0 ? string.Join(",", outcome.ChangingLines) : DBNull.Value);
                cmd.Parameters.AddWithValue("@IHS_CastMethod", string.IsNullOrWhiteSpace(CastMethod) ? "ALL" : CastMethod.Trim().ToUpperInvariant());

                await cmd.ExecuteNonQueryAsync();
                return RedirectToPage(new { savedId = targetQuestionId, outcomeSaved = true, lines = string.Join(",", outcome.Lines) });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving iChing outcome for ICQ_ID={IcqId}", SelectedQuestionId);
                ErrorMessage = ex.Message;
                return Page();
            }
        }

        private async Task InitializePageAsync()
        {
            ViewData["HideLeftNav"] = true;
            ViewData["ActivePage"] = "Consultation";
            ViewData["HeaderActive"] = "iChing";
            ViewData["HideContentHeader"] = true;

            int languageId = LcmService.ResolveLanguageId(HttpContext);
            LcmLabels = await _lcmService.GetLabelsForFormAsync(3, 302, languageId);
            ViewData["Title"] = GetLabel(1);

            string? userName = User.Identity?.Name;
            if (User.Identity?.IsAuthenticated != true || string.IsNullOrWhiteSpace(userName))
            {
                ErrorMessage = GetLabel(11);
                return;
            }

            ActiveGudId = await ResolveGudIdAsync(userName, User.FindFirst("AccountID")?.Value);
            if (ActiveGudId <= 0)
            {
                ErrorMessage = GetLabel(11);
                return;
            }

            ActiveUrdId = await ResolveActiveUrdIdAsync(userName);
            if (ActiveUrdId <= 0)
            {
                ErrorMessage = GetLabel(12);
                return;
            }

            await LoadQuestionsAsync();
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

        private async Task LoadQuestionsAsync()
        {
            string connStr = ConnectionHelper.GetIChingConnectionString(_config, _logger);
            await using var conn = new SqlConnection(connStr);
            await conn.OpenAsync();
            await using var cmd = new SqlCommand("[ICH].[prc_ICH_ICQ_UserQuestions]", conn)
            {
                CommandType = CommandType.StoredProcedure
            };
            cmd.Parameters.AddWithValue("@iMethod", "GET_QUESTIONS");
            cmd.Parameters.AddWithValue("@ICQ_GUD_ID", ActiveGudId);
            cmd.Parameters.AddWithValue("@ICQ_URD_ID", ActiveUrdId);

            await using var reader = await cmd.ExecuteReaderAsync();
            Questions.Clear();
            while (await reader.ReadAsync())
            {
                Questions.Add(new UserQuestionItem
                {
                    Id = reader.GetInt32(reader.GetOrdinal("ICQ_ID")),
                    Question = reader.GetString(reader.GetOrdinal("ICQ_Question")),
                    FirstAsked = reader.GetDateTime(reader.GetOrdinal("ICQ_FirstAsked")),
                    LastAsked = reader.GetDateTime(reader.GetOrdinal("ICQ_LastAsked")),
                    KeepHistory = reader.GetBoolean(reader.GetOrdinal("ICQ_KeepHistory")),
                    HistoryCount = reader.GetInt32(reader.GetOrdinal("HistoryCount"))
                });
            }
        }
    }
}