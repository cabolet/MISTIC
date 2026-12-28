using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MCA_HOROSCOPE_CS.Models;
using MCA_HOROSCOPE_CS.Services;
using MCA_Shared.HELPERS;
using MCA_Shared.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace MCA_HOROSCOPE_CS.Pages.HOROSCOPE
{
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public class AstroModel : PageModel
    {
        private readonly UserRadixDataService _userRadixDataService;
        private readonly HoroscopeAnalysisContextService _contextService;
        private readonly TransitService _transitService;
        private readonly OllamaService _ollamaService;
        private readonly LcmService _lcmService;
        private readonly IConfiguration _configuration;
        private readonly ILogger<AstroModel> _logger;

        public Dictionary<(int CardId, int LabelNumber), string> LcmLabels { get; set; } = new();
        public Dictionary<(int CardId, int LabelNumber), string> ProgLabels { get; set; } = new();
        public List<UserRadixData> SavedRadixList { get; set; } = new();
        public List<SavedProgressionItem> SavedProgressions { get; set; } = new();
        public List<int> SelectedProgressionIds { get; set; } = new();
        public List<SelectedProgressionColumn> SelectedProgressionColumns { get; set; } = new();
        public int? SelectedUrdId { get; set; }
        public int? LatestTransitUrdId { get; set; }
        public int? LatestUtdId { get; set; }
        public HoroscopeFactSheet? FactSheet { get; set; }
        public List<ChartAnalyseVersionItem> SavedVersions { get; set; } = new();
        public ChartAnalyseResultItem? CurrentAnalysis { get; set; }
        public string? ErrorMessage { get; set; }
        public bool IsOllamaOnline { get; set; }
        public string? OllamaError { get; set; }
        public string OllamaInfo => $"{_ollamaService.DefaultModel} @ {_ollamaService.BaseUrl}";

        public AstroModel(
            UserRadixDataService userRadixDataService,
            HoroscopeAnalysisContextService contextService,
            TransitService transitService,
            OllamaService ollamaService,
            LcmService lcmService,
            IConfiguration configuration,
            ILogger<AstroModel> logger)
        {
            _userRadixDataService = userRadixDataService;
            _contextService = contextService;
            _transitService = transitService;
            _ollamaService = ollamaService;
            _lcmService = lcmService;
            _configuration = configuration;
            _logger = logger;
        }

        public class SavedProgressionItem
        {
            public int UrdId { get; set; }
            public int CalculateYear { get; set; }
            public int Age { get; set; }
            public bool GielesMethod { get; set; }
            public DateTime CalculatedDate { get; set; }
            public string CalculatedTimeGmt { get; set; } = "12:00:00";
            public bool IsSelected { get; set; }
        }

        public class SelectedProgressionColumn
        {
            public SavedProgressionItem Meta { get; init; } = new();
            public HoroscopeFactSheet FactSheet { get; init; } = new();
        }

        public string GetLabel(int cardId, int labelNumber)
            => LcmService.GetLabel(LcmLabels, cardId, labelNumber);

        public string GetProgLabel(int cardId, int labelNumber)
            => LcmService.GetLabel(ProgLabels, cardId, labelNumber);

        public async Task OnGetAsync(int? urdId = null, int? carId = null, string? progIds = null)
        {
            ViewData["LeftNavPath"] = "/Pages/FRAMESET/LEFT_NAV/LN_Horoscope.cshtml";
            ViewData["ActivePage"] = "Horoscope";
            ViewData["HeaderActive"] = "Horoscope";
            ViewData["ShowHoroscopeTopBar"] = true;

            int languageId = LcmService.ResolveLanguageId(HttpContext);
            LcmLabels = await _lcmService.GetLabelsForFormAsync(1, 6, languageId);
            ProgLabels = await _lcmService.GetLabelsForFormAsync(1, 7, languageId);

            var userName = User.Identity?.Name;
            if (string.IsNullOrEmpty(userName))
            {
                ErrorMessage = GetLabel(22, 10);
                return;
            }

            var (reachable, err) = await _ollamaService.CheckHealthAsync();
            IsOllamaOnline = reachable;
            OllamaError = err;

            SavedRadixList = await _userRadixDataService.GetAllUserRadixDataAsync(userName);
            if (!SavedRadixList.Any())
            {
                ErrorMessage = GetLabel(22, 11);
                return;
            }

            int? effectiveUrdId = urdId;
            if (!effectiveUrdId.HasValue && int.TryParse(Request.Cookies["MCA_ActiveUrdId"], out int cookieUrdId))
            {
                effectiveUrdId = cookieUrdId;
            }

            var targetRadix = effectiveUrdId.HasValue
                ? SavedRadixList.FirstOrDefault(r => r.URD_ID == effectiveUrdId.Value)
                : SavedRadixList.FirstOrDefault();

            if (targetRadix == null)
                targetRadix = SavedRadixList.First();

            SelectedUrdId = targetRadix.URD_ID;
            Response.Cookies.Append("MCA_ActiveUrdId", targetRadix.URD_ID.ToString(), new Microsoft.AspNetCore.Http.CookieOptions
            {
                Path = "/",
                SameSite = Microsoft.AspNetCore.Http.SameSiteMode.Lax,
                IsEssential = true
            });
            FactSheet = await _contextService.BuildFactSheetAsync(targetRadix.URD_ID, languageId);
            SavedProgressions = await LoadSavedProgressionsAsync(targetRadix.URD_ID, targetRadix.URD_BirthDay.Year);
            var latestTr = (await _transitService.GetSavedTransitsAsync(targetRadix.URD_ID)).FirstOrDefault();
            if (latestTr != null)
            {
                LatestTransitUrdId = latestTr.TransitUrdId;
                LatestUtdId = latestTr.UtdId;
            }

            if (string.Equals(progIds, "none", StringComparison.OrdinalIgnoreCase))
            {
                await SaveSelectedProgressionsAsync(targetRadix.URD_ID, new HashSet<int>());
                foreach (var p in SavedProgressions) p.IsSelected = false;
            }
            else if (!string.IsNullOrWhiteSpace(progIds))
            {
                var requestedIds = progIds
                    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Select(s => int.TryParse(s, out int id) ? id : 0)
                    .Where(id => id > 0)
                    .Distinct()
                    .ToHashSet();

                await SaveSelectedProgressionsAsync(targetRadix.URD_ID, requestedIds);
                foreach (var p in SavedProgressions) p.IsSelected = requestedIds.Contains(p.UrdId);
            }

            var orderedSelected = SavedProgressions
                .Where(p => p.IsSelected)
                .OrderBy(p => p.CalculatedDate)
                .ThenBy(p => p.CalculatedTimeGmt)
                .ToList();

            if (orderedSelected.Count > 0)
            {
                SelectedProgressionIds = orderedSelected.Select(p => p.UrdId).ToList();

                foreach (var prog in orderedSelected)
                {
                    var progFacts = await _contextService.BuildFactSheetAsync(prog.UrdId, languageId, htyNumber: 2);
                    if (progFacts != null)
                    {
                        SelectedProgressionColumns.Add(new SelectedProgressionColumn
                        {
                            Meta = prog,
                            FactSheet = progFacts
                        });
                    }
                }
            }

            int gudId = await _contextService.ResolveGudIdAsync(userName, User.FindFirst("AccountID")?.Value);
            if (gudId > 0)
            {
                SavedVersions = await _contextService.GetSavedVersionsAsync(gudId, targetRadix.URD_ID);
                if (carId.HasValue && carId.Value > 0)
                {
                    CurrentAnalysis = await _contextService.GetAnalysisByIdAsync(carId.Value, gudId);
                }
                else
                {
                    CurrentAnalysis = await _contextService.GetLatestAnalysisAsync(
                        gudId,
                        targetRadix.URD_ID,
                        languageId,
                        targetRadix.URD_HouseSystem ?? 1,
                        1);
                }
            }
        }

        public sealed class AnalyzeRequest
        {
            public int UrdId { get; set; }
            public string? CustomQuestion { get; set; }
        }

        public async Task<IActionResult> OnPostAnalyzeAsync([FromBody] AnalyzeRequest request)
        {
            int languageId = LcmService.ResolveLanguageId(HttpContext);
            LcmLabels = await _lcmService.GetLabelsForFormAsync(1, 6, languageId);
            ProgLabels = await _lcmService.GetLabelsForFormAsync(1, 7, languageId);

            var userName = User.Identity?.Name;
            if (string.IsNullOrEmpty(userName))
            {
                return new JsonResult(new { success = false, errorMessage = GetLabel(22, 10) });
            }

            var radix = await _userRadixDataService.GetRadixDataByIdAsync(request.UrdId);
            if (radix == null || !MCA_Shared.HELPERS.SecurityHelper.CanAccessRadix(User, radix.URD_User))
            {
                return new JsonResult(new { success = false, errorMessage = GetLabel(22, 11) });
            }

            var factSheet = await _contextService.BuildFactSheetAsync(request.UrdId, languageId);
            if (factSheet == null || !factSheet.Planets.Any())
            {
                return new JsonResult(new { success = false, errorMessage = GetLabel(22, 12) });
            }

            var prompt = factSheet.PromptText;
            if (!string.IsNullOrWhiteSpace(request.CustomQuestion))
            {
                prompt += Environment.NewLine + Environment.NewLine +
                          $"SPECIFIEKE VRAAG VAN DE GEBRUIKER: {request.CustomQuestion.Trim()}";
            }

            _logger.LogInformation("Sending Horoscope FactSheet for URD_ID {UrdId} to Ollama ({Model})", request.UrdId, _ollamaService.DefaultModel);
            var result = await _ollamaService.ChatAsync(prompt);

            int carId = 0;
            int version = 0;
            if (result.Success && !string.IsNullOrWhiteSpace(result.Content))
            {
                int gudId = await _contextService.ResolveGudIdAsync(userName, User.FindFirst("AccountID")?.Value);
                if (gudId > 0)
                {
                    (carId, version) = await _contextService.SaveAnalysisResultAsync(
                        gudId,
                        radix.URD_ID,
                        languageId,
                        radix.URD_HouseSystem ?? 1,
                        1,
                        result.Model,
                        request.CustomQuestion,
                        result.DurationMs,
                        result.Content);
                }
            }

            return new JsonResult(new
            {
                success = result.Success,
                content = result.Content,
                model = result.Model,
                durationMs = result.DurationMs,
                carId,
                version,
                savedLabel = version > 0 ? string.Format(GetLabel(23, 16), version) : string.Empty,
                errorMessage = result.ErrorMessage
            });
        }

        private async Task<List<SavedProgressionItem>> LoadSavedProgressionsAsync(int parentUrdId, int birthYear)
        {
            var list = new List<SavedProgressionItem>();
            try
            {
                var connStr = ConnectionHelper.GetConnectionString(_configuration, "HOROSCOPE", _logger);
                using var connection = new SqlConnection(connStr);
                await connection.OpenAsync();

                const string sql = @"
                    SELECT URD_ID, URD_CalculateYear, URD_GielesMethod, URD_BirthDay, URD_GMT, ISNULL(URD_IsSelected, 0)
                    FROM [HOR].[tbl_HOR_URD_UserRadixData]
                    WHERE URD_Parent_URD_ID = @ParentId
                      AND URD_HTY_Number = 2
                    ORDER BY URD_BirthDay ASC, URD_GMT ASC;";

                using var cmd = new SqlCommand(sql, connection);
                cmd.Parameters.AddWithValue("@ParentId", parentUrdId);
                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    int calcYear = reader.IsDBNull(1) ? DateTime.Now.Year : reader.GetInt32(1);
                    bool gieles = !reader.IsDBNull(2) && reader.GetBoolean(2);
                    DateTime calcDate = reader.GetDateTime(3);
                    TimeSpan gmt = reader.IsDBNull(4) ? new TimeSpan(12, 0, 0) : reader.GetTimeSpan(4);
                    bool isSelected = !reader.IsDBNull(5) && reader.GetBoolean(5);

                    list.Add(new SavedProgressionItem
                    {
                        UrdId = reader.GetInt32(0),
                        CalculateYear = calcYear,
                        Age = Math.Max(0, calcYear - birthYear),
                        GielesMethod = gieles,
                        CalculatedDate = calcDate,
                        CalculatedTimeGmt = gmt.ToString(@"hh\:mm\:ss"),
                        IsSelected = isSelected
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading saved progressions for URD_ID={UrdId}", parentUrdId);
            }
            return list;
        }

        private async Task SaveSelectedProgressionsAsync(int parentUrdId, HashSet<int> selectedIds)
        {
            try
            {
                var connStr = ConnectionHelper.GetConnectionString(_configuration, "HOROSCOPE", _logger);
                using var connection = new SqlConnection(connStr);
                await connection.OpenAsync();

                const string resetSql = @"
                    UPDATE [HOR].[tbl_HOR_URD_UserRadixData]
                    SET URD_IsSelected = 0
                    WHERE URD_Parent_URD_ID = @ParentId
                      AND URD_HTY_Number = 2;";

                using (var resetCmd = new SqlCommand(resetSql, connection))
                {
                    resetCmd.Parameters.AddWithValue("@ParentId", parentUrdId);
                    await resetCmd.ExecuteNonQueryAsync();
                }

                if (selectedIds.Count > 0)
                {
                    var idParams = selectedIds.Select((id, i) => $"@id{i}").ToList();
                    string setSql = $@"
                        UPDATE [HOR].[tbl_HOR_URD_UserRadixData]
                        SET URD_IsSelected = 1
                        WHERE URD_Parent_URD_ID = @ParentId
                          AND URD_HTY_Number = 2
                          AND URD_ID IN ({string.Join(",", idParams)});";

                    using var setCmd = new SqlCommand(setSql, connection);
                    setCmd.Parameters.AddWithValue("@ParentId", parentUrdId);
                    int idx = 0;
                    foreach (var id in selectedIds)
                    {
                        setCmd.Parameters.AddWithValue($"@id{idx++}", id);
                    }
                    await setCmd.ExecuteNonQueryAsync();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving selected progressions for URD_ID={UrdId}", parentUrdId);
            }
        }
    }
}
