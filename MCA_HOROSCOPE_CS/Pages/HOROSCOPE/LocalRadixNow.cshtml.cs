// =============================================================================
// Version     : 01.01.001
// File        : LocalRadixNow.cshtml.cs
// Location    : /Pages/HOROSCOPE/LocalRadixNow.cshtml.cs
// Description : Displays the full-width live Chart_v5 for the current local
//               date/time and coordinates, plus live Chart & Aspect Matrix
//               popup buttons (independent of any saved user radix).
// =============================================================================

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MCA_Shared.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MCA_HOROSCOPE_CS.Pages.HOROSCOPE
{
    [Microsoft.AspNetCore.Mvc.ResponseCache(Duration = 0, Location = Microsoft.AspNetCore.Mvc.ResponseCacheLocation.None, NoStore = true)]
    public class LocalRadixNowModel : PageModel
    {
        private readonly LcmService _lcmService;

        public Dictionary<(int CardId, int LabelNumber), string> LcmLabels { get; set; } = new();
        public decimal Latitude { get; set; } = 52.0705m;
        public decimal Longitude { get; set; } = 4.3007m;
        public DateTime LocalNow { get; set; }
        public DateTime UtcNow { get; set; }

        public string LatitudeDms => FormatDms(Latitude, isLatitude: true);
        public string LongitudeDms => FormatDms(Longitude, isLatitude: false);

        private static string FormatDms(decimal decimalDeg, bool isLatitude)
        {
            string hemi = isLatitude
                ? (decimalDeg >= 0 ? "N" : "S")
                : (decimalDeg >= 0 ? "E" : "W");

            double abs = Math.Abs((double)decimalDeg);
            int deg = (int)Math.Floor(abs);
            double minFull = (abs - deg) * 60.0;
            int min = (int)Math.Floor(minFull);
            int sec = (int)Math.Round((minFull - min) * 60.0);
            if (sec == 60) { sec = 0; min++; }
            if (min == 60) { min = 0; deg++; }

            return $"{deg:00}° {min:00}' {sec:00}\" {hemi}";
        }

        public LocalRadixNowModel(LcmService lcmService)
        {
            _lcmService = lcmService;
        }

        public string GetLabel(int cardId, int labelNumber)
            => LcmService.GetLabel(LcmLabels, cardId, labelNumber);

        public async Task OnGetAsync(decimal? lat = null, decimal? lon = null)
        {
            int languageId = LcmService.ResolveLanguageId(HttpContext);
            LcmLabels = await _lcmService.GetLabelsForFormAsync(1, 6, languageId);

            ViewData["Section"] = "HOROSCOPE";
            ViewData["HeaderActive"] = "Horoscope";
            ViewData["ShowHoroscopeTopBar"] = false;
            ViewData["ForceMainHoroscopeNav"] = true;
            Response.Cookies.Delete("mca_horo_tab", new Microsoft.AspNetCore.Http.CookieOptions { Path = "/" });

            Latitude = lat ?? 52.0705m;
            Longitude = lon ?? 4.3007m;
            LocalNow = DateTime.Now;
            UtcNow = DateTime.UtcNow;
        }
    }
}
