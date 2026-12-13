using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MCA_HOROSCOPE_CS.Models;
using MCA_HOROSCOPE_CS.Services;
using MCA_Shared.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging;

namespace MCA_HOROSCOPE_CS.Pages.HOROSCOPE
{
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public class AstroModel : PageModel
    {
        private readonly UserRadixDataService _userRadixDataService;
        private readonly HoroscopeAnalysisContextService _contextService;
        private readonly OllamaService _ollamaService;
        private readonly LcmService _lcmService;
        private readonly ILogger<AstroModel> _logger;

        public Dictionary<(int CardId, int LabelNumber), string> LcmLabels { get; set; } = new();
        public List<UserRadixData> SavedRadixList { get; set; } = new();
        public int? SelectedUrdId { get; set; }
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
            OllamaService ollamaService,
            LcmService lcmService,
            ILogger<AstroModel> logger)
        {
            _userRadixDataService = userRadixDataService;
            _contextService = contextService;
            _ollamaService = ollamaService;
            _lcmService = lcmService;
            _logger = logger;
        }

        public string GetLabel(int cardId, int labelNumber)
            => LcmService.GetLabel(LcmLabels, cardId, labelNumber);

        public async Task OnGetAsync(int? urdId = null, int? carId = null)
        {
            ViewData["LeftNavPath"] = "/Pages/FRAMESET/LEFT_NAV/LN_Horoscope.cshtml";
            ViewData["ActivePage"] = "Horoscope";
            ViewData["HeaderActive"] = "Horoscope";

            int languageId = LcmService.ResolveLanguageId(HttpContext);
            LcmLabels = await _lcmService.GetLabelsForFormAsync(1, 6, languageId);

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

            var targetRadix = urdId.HasValue
                ? SavedRadixList.FirstOrDefault(r => r.URD_ID == urdId.Value)
                : SavedRadixList.FirstOrDefault();

            if (targetRadix == null)
                targetRadix = SavedRadixList.First();

            SelectedUrdId = targetRadix.URD_ID;
            FactSheet = await _contextService.BuildFactSheetAsync(targetRadix.URD_ID, languageId);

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

            var userName = User.Identity?.Name;
            if (string.IsNullOrEmpty(userName))
            {
                return new JsonResult(new { success = false, errorMessage = GetLabel(22, 10) });
            }

            var radix = await _userRadixDataService.GetRadixDataByIdAsync(request.UrdId);
            if (radix == null || !string.Equals(radix.URD_User, userName, StringComparison.OrdinalIgnoreCase))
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
                savedLabel = version > 0 ? string.Format(GetLabel(23, 17), version) : string.Empty,
                errorMessage = result.ErrorMessage
            });
        }
    }
}
