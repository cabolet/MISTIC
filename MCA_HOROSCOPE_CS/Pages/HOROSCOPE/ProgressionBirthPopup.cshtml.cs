// =============================================================================
// Version     : 01.01.001
// File        : ProgressionBirthPopup.cshtml.cs
// Location    : /Pages/HOROSCOPE/ProgressionBirthPopup.cshtml.cs
// Description : Standalone popup page model showing the 3 Progression Birth
//               aspect categories for one selected progression year.
// =============================================================================

using System.Collections.Generic;
using System.Threading.Tasks;
using MCA_HOROSCOPE_CS.Services;
using MCA_Shared.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MCA_HOROSCOPE_CS.Pages.HOROSCOPE
{
    [Microsoft.AspNetCore.Mvc.ResponseCache(Duration = 0, Location = Microsoft.AspNetCore.Mvc.ResponseCacheLocation.None, NoStore = true)]
    public class ProgressionBirthPopupModel : PageModel
    {
        private readonly ProgressionAspectService _aspectService;
        private readonly LcmService _lcmService;

        public Dictionary<(int CardId, int LabelNumber), string> LcmLabels { get; set; } = new();
        public Dictionary<(int CardId, int LabelNumber), string> ProgLabels { get; set; } = new();
        public ProgressionAspectService.ProgressionPopupData? PopupData { get; set; }
        public string WindowMode { get; set; } = "year";
        public string? ErrorMessage { get; set; }

        public ProgressionBirthPopupModel(ProgressionAspectService aspectService, LcmService lcmService)
        {
            _aspectService = aspectService;
            _lcmService = lcmService;
        }

        public string GetLabel(int cardId, int labelNumber)
            => LcmService.GetLabel(LcmLabels, cardId, labelNumber);

        public string GetProgLabel(int cardId, int labelNumber)
            => LcmService.GetLabel(ProgLabels, cardId, labelNumber);

        public async Task OnGetAsync(int progUrdId, int birthUrdId, string mode = "year")
        {
            int lngId = LcmService.ResolveLanguageId(HttpContext);
            LcmLabels = await _lcmService.GetLabelsForFormAsync(1, 6, lngId);
            ProgLabels = await _lcmService.GetLabelsForFormAsync(1, 7, lngId);
            WindowMode = string.Equals(mode, "birthday", StringComparison.OrdinalIgnoreCase) ? "birthday" : "year";

            if (progUrdId > 0 && birthUrdId > 0)
            {
                try
                {
                    PopupData = await _aspectService.CalculateAndSaveProgressionBirthAsync(progUrdId, birthUrdId, lngId, WindowMode);
                }
                catch (System.Exception ex)
                {
                    ErrorMessage = ex.Message;
                }
            }
        }
    }
}
