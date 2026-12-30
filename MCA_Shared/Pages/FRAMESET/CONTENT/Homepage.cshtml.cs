/*
 * Project : MCA MISTIC (MCA_Shared)
 * File    : Homepage.cshtml.cs
 * Version : 01.01.182
 * Location: /FRAMESET/CONTENT/Homepage.cshtml.cs
 * Purpose : PageModel for the Homepage showcase tiles (Kaballa, Horoscope, iChing, Tarot, Biorhythm)
 */
using System.Data;
using MCA_Shared.HELPERS;
using MCA_Shared.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace MCA_Shared.Pages.FRAMESET.CONTENT
{
    public class HomepageModel : PageModel
    {
        private readonly IConfiguration _config;
        private readonly ILogger<HomepageModel> _logger;
        private readonly LcmService _lcmService;

        public HomepageModel(
            IConfiguration config,
            ILogger<HomepageModel> logger,
            LcmService lcmService)
        {
            _config = config;
            _logger = logger;
            _lcmService = lcmService;
        }

        public Dictionary<(int CardId, int LabelNumber), string> LcmLabels { get; private set; } = new();

        // Tile 1: Kaballa compact sample
        public string KaballaWord { get; private set; } = "MYSTIC";
        public int[] KaballaDigits { get; private set; } = new[] { 4, 1, 3, 4, 1, 3 };
        public int KaballaTotal { get; private set; } = 16;
        public int KaballaReduced { get; private set; } = 7;

        // Tile 2: Horoscope local time
        public string LocalDateTimeDisplay { get; private set; } = string.Empty;
        public double SunAngleDeg { get; private set; }
        public double MoonAngleDeg { get; private set; }

        // Tile 3: Random iChing hexagram from DB
        public int RandomHexNumber { get; private set; } = 1;
        public string RandomHexName { get; private set; } = string.Empty;
        public string RandomHexSvg { get; private set; } = string.Empty;

        // Tile 4: Random Minor Arcana (22..77)
        public string[] TarotCards { get; private set; } = Array.Empty<string>();

        // Tile 5: Biorhythm SVG paths (centered around today)
        public string BioPhysicalPath { get; private set; } = string.Empty;
        public string BioEmotionalPath { get; private set; } = string.Empty;
        public string BioIntellectualPath { get; private set; } = string.Empty;
        public string BioIntuitivePath { get; private set; } = string.Empty;

        public string GetLabel(int labelNumber)
            => LcmService.GetLabel(LcmLabels, 26, labelNumber);

        public async Task OnGetAsync()
        {
            ViewData["HeaderActive"] = "Home";
            ViewData["Section"] = "HOME";
            ViewData["HideContentHeader"] = true;

            int languageId = LcmService.ResolveLanguageId(HttpContext);
            LcmLabels = await _lcmService.GetLabelsForFormAsync(1, 10, languageId);
            ViewData["Title"] = "MCA MYSTIC";

            // 1. Local time & simple Sun/Moon angle approximation for mini wheel
            var now = DateTime.Now;
            LocalDateTimeDisplay = now.ToString("dd-MM-yyyy HH:mm");
            int dayOfYear = now.DayOfYear;
            SunAngleDeg = ((dayOfYear - 80) * (360.0 / 365.25) + 360.0) % 360.0;
            MoonAngleDeg = (SunAngleDeg + (dayOfYear % 29.53) * 12.19) % 360.0;

            // 2. Random iChing hexagram (1..64) from MCA_ICHING_CS
            RandomHexNumber = Random.Shared.Next(1, 65);
            await LoadRandomHexagramAsync(RandomHexNumber, languageId);

            // 3. Random 3 Minor Arcana cards (22..77)
            var pool = Enumerable.Range(22, 56).OrderBy(_ => Random.Shared.Next()).Take(3).ToArray();
            TarotCards = pool.Select(n => $"/IMAGE/TAROT/{n:00}.png").ToArray();

            // 4. Biorhythm waves for current moment (-10..+10 days around today)
            double daysLived = (now.Date - new DateTime(1990, 1, 1)).TotalDays;
            BioPhysicalPath = BuildBioPath(daysLived, 23.0);
            BioEmotionalPath = BuildBioPath(daysLived, 28.0);
            BioIntellectualPath = BuildBioPath(daysLived, 33.0);
            BioIntuitivePath = BuildBioPath(daysLived, 38.0);
        }

        private async Task LoadRandomHexagramAsync(int hexNum, int languageId)
        {
            int hgnLngId = languageId switch { 2 => 2, 4 => 3, _ => 1 };
            try
            {
                string connStr = ConnectionHelper.GetIChingConnectionString(_config, _logger);
                await using var conn = new SqlConnection(connStr);
                await conn.OpenAsync();
                const string sql = @"
                    SELECT TOP 1
                        ISNULL(htg.HTG_SVG, N'') AS HTG_SVG,
                        ISNULL(hgn.HGN_HextagramName, N'') AS HGN_HextagramName
                    FROM [ICH].[tbl_ICH_HTG_Hextagram] htg
                    LEFT JOIN [ICH].[tbl_ICH_HGN_HextagramName] hgn
                           ON hgn.HGN_HTG_ID = htg.HTG_ID
                          AND hgn.HGN_LNG_ID = @LngId
                    WHERE htg.HTG_Number = @HexNum;";
                await using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@HexNum", hexNum);
                cmd.Parameters.AddWithValue("@LngId", hgnLngId);

                await using var rdr = await cmd.ExecuteReaderAsync();
                if (await rdr.ReadAsync())
                {
                    RandomHexSvg = rdr.GetString(0);
                    RandomHexName = rdr.GetString(1);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not load random iChing hexagram {HexNum} for Homepage", hexNum);
            }
        }

        private static string BuildBioPath(double baseDays, double cycle)
        {
            var pts = new List<string>(21);
            for (int d = -10; d <= 10; d++)
            {
                double x = 10.0 + ((d + 10) * 11.0); // 10..230
                double val = Math.Sin(2.0 * Math.PI * (baseDays + d) / cycle);
                double y = 50.0 - (val * 38.0);     // 12..88
                pts.Add($"{x.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)},{y.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)}");
            }
            return "M " + string.Join(" L ", pts);
        }
    }
}