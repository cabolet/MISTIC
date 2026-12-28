using MCA_HOROSCOPE_CS.Models;
using MCA_HOROSCOPE_CS.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using MCA_Shared.HELPERS;

namespace MCA_HOROSCOPE_CS.Pages.HOROSCOPE
{
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public class Chart_WrapperModel : PageModel
    {
        private readonly UserRadixDataService _userRadixDataService;
        private readonly ProgressionAspectService _progressionAspectService;
        private readonly TransitService _transitService;
        private readonly MCA_Shared.Services.LcmService _lcmService;
        private readonly ILogger<Chart_WrapperModel> _logger;
        private readonly string _connectionString;

        public Dictionary<(int CardId, int LabelNumber), string> LcmLabels { get; set; } = new();
        public Dictionary<(int CardId, int LabelNumber), string> PopupLabels { get; set; } = new();
        public Dictionary<(int CardId, int LabelNumber), string> ChartLabels { get; set; } = new();
        public Dictionary<(int CardId, int LabelNumber), string> ProgBirthLabels { get; set; } = new();
        public Dictionary<(int CardId, int LabelNumber), string> ProgCalcLabels { get; set; } = new();
        public Dictionary<(int CardId, int LabelNumber), string> TransitLabels { get; set; } = new();
        public bool IsTransitChart { get; set; }
        public TransitCalculationResult? TransitData { get; set; }
        public List<UserRadixData> SavedRadixList { get; set; } = new();
        public UserRadixData? CurrentRadix { get; set; }
        public string CurrentHouseSystemName { get; set; } = string.Empty;
        public int CurrentWheelMode { get; set; } = 1;
        public List<WheelTypeItem> WheelTypes { get; set; } = new();
        public List<SavedProgOption> SavedProgressions { get; set; } = new();

        public class SavedProgOption
        {
            public int UrdId { get; set; }
            public int CalculateYear { get; set; }
            public bool GielesMethod { get; set; }
            public DateTime CalculatedDate { get; set; }
        }

        public string SavedHouseTipPositionsJson   { get; set; } = "null";
        public string SavedPlanetTipPositionsJson  { get; set; } = "null";
        public int LanguageNumber { get; set; } = 1;
        public int? ProgUrdId { get; set; }
        public bool IsProgressionChart { get; set; }
        public string ProgressionBannerText { get; set; } = string.Empty;
        public int BioBirthUrdId { get; set; }
        public string ProgressionPersonName { get; set; } = string.Empty;

        public Chart_WrapperModel(UserRadixDataService userRadixDataService,
                                   ProgressionAspectService progressionAspectService,
                                   TransitService transitService,
                                   MCA_Shared.Services.LcmService lcmService,
                                   ILogger<Chart_WrapperModel> logger,
                                   IConfiguration configuration)
        {
            _userRadixDataService = userRadixDataService;
            _progressionAspectService = progressionAspectService;
            _transitService = transitService;
            _lcmService = lcmService;
            _logger = logger;
            _connectionString = ConnectionHelper.GetHoroscopeConnectionString(configuration, logger)
                ?? throw new InvalidOperationException("Connection string 'HOROSCOPE' is not configured.");
        }

        public string GetLabel(int cardId, int labelNumber)
            => MCA_Shared.Services.LcmService.GetLabel(LcmLabels, cardId, labelNumber);

        public string GetPopupLabel(int cardId, int labelNumber)
            => MCA_Shared.Services.LcmService.GetLabel(PopupLabels, cardId, labelNumber);

        public string GetChartLabel(int cardId, int labelNumber)
            => MCA_Shared.Services.LcmService.GetLabel(ChartLabels, cardId, labelNumber);

        public string GetProgBirthLabel(int cardId, int labelNumber)
            => MCA_Shared.Services.LcmService.GetLabel(ProgBirthLabels, cardId, labelNumber);

        public string GetProgCalcLabel(int cardId, int labelNumber)
            => MCA_Shared.Services.LcmService.GetLabel(ProgCalcLabels, cardId, labelNumber);

        public string GetTransitLabel(int cardId, int labelNumber)
            => MCA_Shared.Services.LcmService.GetLabel(TransitLabels, cardId, labelNumber);

        private int ResolveLanguageId()
            => MCA_Shared.Services.LcmService.ResolveLanguageId(HttpContext);

        public async Task OnGetAsync(int? urdId = null, int? progUrdId = null, int? utdId = null)
        {
            ProgUrdId = progUrdId;
            LanguageNumber = ResolveLanguageId();
            LcmLabels = await _lcmService.GetLabelsForFormAsync(1, 5, LanguageNumber);
            PopupLabels = await _lcmService.GetLabelsForFormAsync(1, 5002, LanguageNumber);
            ChartLabels = await _lcmService.GetLabelsForFormAsync(1, 5001, LanguageNumber);
            ProgBirthLabels = await _lcmService.GetLabelsForFormAsync(1, 6, LanguageNumber);
            ProgCalcLabels = await _lcmService.GetLabelsForFormAsync(1, 7, LanguageNumber);

            var userName = User.Identity?.Name;
            if (string.IsNullOrEmpty(userName)) return;

            SavedRadixList = await _userRadixDataService.GetAllUserRadixDataAsync(userName);

            int? effectiveUrdId = UserRadixDataService.ResolveActiveUrdId(HttpContext, urdId);
            CurrentRadix = effectiveUrdId.HasValue
                ? await _userRadixDataService.GetRadixDataByIdAsync(effectiveUrdId.Value)
                : null;
            if (CurrentRadix == null)
                CurrentRadix = await _userRadixDataService.GetLatestUserRadixDataAsync(userName);

            if (CurrentRadix != null)
            {
                IsProgressionChart = (CurrentRadix.URD_HTY_Number == 2);
                IsTransitChart = (CurrentRadix.URD_HTY_Number == 3);
                if (IsTransitChart)
                {
                    ProgUrdId = null;
                    TransitLabels = await _lcmService.GetLabelsForFormAsync(1, 12, LanguageNumber);
                    TransitData = await _transitService.GetTransitDetailsByUrdOrUtdAsync(CurrentRadix.URD_ID, utdId, LanguageNumber);
                    BioBirthUrdId = TransitData?.BirthUrdId ?? CurrentRadix.URD_ID;
                }
                else if (IsProgressionChart)
                {
                    ProgUrdId = null;
                    await LoadProgressionBannerAsync(CurrentRadix);
                }
                else
                {
                    BioBirthUrdId = CurrentRadix.URD_ID;
                    UserRadixDataService.SetActiveUrdId(HttpContext, CurrentRadix.URD_ID, CurrentRadix.URD_HTY_Number);
                    SavedProgressions = await LoadSavedProgressionsAsync(CurrentRadix.URD_ID);

                    if (!ProgUrdId.HasValue || ProgUrdId.Value <= 0)
                    {
                        var sessProgs = HttpContext.Session.GetString($"MCA_SelectedProgs_{CurrentRadix.URD_ID}");
                        if (!string.IsNullOrWhiteSpace(sessProgs))
                        {
                            var firstId = sessProgs.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                                .Select(s => int.TryParse(s, out int id) ? id : 0)
                                .FirstOrDefault(id => id > 0);
                            if (firstId > 0 && SavedProgressions.Any(p => p.UrdId == firstId))
                                ProgUrdId = firstId;
                        }
                    }
                }
            }

            CurrentHouseSystemName = await ResolveHouseSystemNameAsync(CurrentRadix?.URD_HouseSystem, LanguageNumber);
            CurrentWheelMode = CurrentRadix?.URD_WheelMode == 2 ? 2 : 1;
            WheelTypes = await _userRadixDataService.GetWheelTypesAsync(LanguageNumber);

            SavedHouseTipPositionsJson  = await LoadHouseTipPositionsAsync(CurrentRadix?.URD_ID ?? 0);
            SavedPlanetTipPositionsJson = await LoadPlanetTipPositionsAsync(CurrentRadix?.URD_ID ?? 0);
        }

        private async Task<string> LoadHouseTipPositionsAsync(int urdId)        {
            if (urdId == 0) return "null";
            var rows = new List<object>();
            using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync();
            using var cmd = new SqlCommand("[HOR].prc_HOR_SaveUserHoroscopeData", conn)
                { CommandType = System.Data.CommandType.StoredProcedure };
            cmd.Parameters.AddWithValue("@iMethod", "TT_XY_READ");
            cmd.Parameters.AddWithValue("@URD_ID",  urdId);
            using var rdr = await cmd.ExecuteReaderAsync();
            while (await rdr.ReadAsync())
                rows.Add(new {
                    houseNr = rdr.GetInt32(0),
                    x       = rdr.IsDBNull(1) ? (int?)null : rdr.GetInt32(1),
                    y       = rdr.IsDBNull(2) ? (int?)null : rdr.GetInt32(2)
                });
            return System.Text.Json.JsonSerializer.Serialize(rows);
        }

        private async Task<string> LoadPlanetTipPositionsAsync(int urdId)
        {
            if (urdId == 0) return "null";
            var rows = new List<object>();
            using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync();
            using var cmd = new SqlCommand("[HOR].prc_HOR_SaveUserHoroscopeData", conn)
                { CommandType = System.Data.CommandType.StoredProcedure };
            cmd.Parameters.AddWithValue("@iMethod", "PLANET_TT_XY_READ");
            cmd.Parameters.AddWithValue("@URD_ID",  urdId);
            using var rdr = await cmd.ExecuteReaderAsync();
            while (await rdr.ReadAsync())
                rows.Add(new {
                    apn = rdr.GetInt32(0),
                    x   = rdr.IsDBNull(1) ? (int?)null : rdr.GetInt32(1),
                    y   = rdr.IsDBNull(2) ? (int?)null : rdr.GetInt32(2)
                });
            return System.Text.Json.JsonSerializer.Serialize(rows);
        }

        public async Task<IActionResult> OnPostSaveTipPositionsAsync(
            [FromBody] SaveTipPositionsRequest request)
        {
            var dt = new System.Data.DataTable();
            dt.Columns.Add("UHT_HouseNr",       typeof(int));
            dt.Columns.Add("UHR_TT_Location_X", typeof(int));
            dt.Columns.Add("UHR_TT_Location_Y", typeof(int));
            foreach (var p in request.Positions)
                dt.Rows.Add(p.HouseNr, p.X, p.Y);

            using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync();
            using var cmd = new SqlCommand("[HOR].prc_HOR_SaveUserHoroscopeData", conn)
                { CommandType = System.Data.CommandType.StoredProcedure };
            cmd.Parameters.AddWithValue("@iMethod", "TT_XY_SAVE");
            cmd.Parameters.AddWithValue("@URD_ID",  request.UrdId);
            var tvp = cmd.Parameters.AddWithValue("@TT_XY", dt);
            tvp.SqlDbType = System.Data.SqlDbType.Structured;
            tvp.TypeName  = "[HOR].[typ_HOR_UHR_HouseLocations]";
            await cmd.ExecuteNonQueryAsync();
            return new OkResult();
        }

        public async Task<IActionResult> OnPostSavePlanetTipPositionsAsync(
            [FromBody] SavePlanetTipPositionsRequest request)
        {
            var dt = new System.Data.DataTable();
            dt.Columns.Add("UHP_APN_Number",    typeof(int));
            dt.Columns.Add("UHP_TT_Location_X", typeof(int));
            dt.Columns.Add("UHP_TT_Location_Y", typeof(int));
            foreach (var p in request.Positions)
                dt.Rows.Add(p.Apn, p.X, p.Y);

            using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync();
            using var cmd = new SqlCommand("[HOR].prc_HOR_SaveUserHoroscopeData", conn)
                { CommandType = System.Data.CommandType.StoredProcedure };
            cmd.Parameters.AddWithValue("@iMethod", "PLANET_TT_XY_SAVE");
            cmd.Parameters.AddWithValue("@URD_ID",  request.UrdId);
            var tvp = cmd.Parameters.AddWithValue("@PLANET_TT_XY", dt);
            tvp.SqlDbType = System.Data.SqlDbType.Structured;
            tvp.TypeName  = "[HOR].[typ_HOR_UHP_PlanetLocations]";
            await cmd.ExecuteNonQueryAsync();
            return new OkResult();
        }

        public async Task<IActionResult> OnGetLoadPlanetTipPositionsAsync(int urdId)
        {
            var result = new List<object>();
            using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync();
            using var cmd = new SqlCommand("[HOR].prc_HOR_SaveUserHoroscopeData", conn)
                { CommandType = System.Data.CommandType.StoredProcedure };
            cmd.Parameters.AddWithValue("@iMethod", "PLANET_TT_XY_READ");
            cmd.Parameters.AddWithValue("@URD_ID",  urdId);
            using var rdr = await cmd.ExecuteReaderAsync();
            while (await rdr.ReadAsync())
                result.Add(new {
                    apn = rdr.GetInt32(0),
                    x   = rdr.IsDBNull(1) ? (int?)null : rdr.GetInt32(1),
                    y   = rdr.IsDBNull(2) ? (int?)null : rdr.GetInt32(2)
                });
            return new JsonResult(result);
        }

        public static string FormatCoordColon(string? dms, string? dir)
        {
            var dirPart = string.IsNullOrWhiteSpace(dir) ? string.Empty : " " + dir.Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(dms)) return dirPart.Trim();
            var m = System.Text.RegularExpressions.Regex.Match(dms, @"(\d+)\D+(\d+)\D+(\d+)");
            if (m.Success)
            {
                return $"{int.Parse(m.Groups[1].Value):D2}:{int.Parse(m.Groups[2].Value):D2}:{int.Parse(m.Groups[3].Value):D2}{dirPart}";
            }
            return $"{dms.Trim()}{dirPart}".Trim();
        }

        private async Task<string> ResolveHouseSystemNameAsync(int? houseSystemId, int languageId)
        {
            var id = houseSystemId ?? 1;
            try
            {
                var systems = await _userRadixDataService.GetHouseSystemsAsync(languageId);
                var match = systems.FirstOrDefault(h => h.HST_ID == id)
                         ?? systems.FirstOrDefault(h => h.HST_Order == id);
                return match?.HST_Name ?? id.ToString();
            }
            catch
            {
                return id.ToString();
            }
        }

        public object? BuildRadixInfo(UserRadixData? r, string? houseSystemName = null)
        {
            if (r == null) return null;
            return new
            {
                title          = GetLabel(17, 19),
                lblName        = GetLabel(17, 20),
                lblDate        = GetLabel(17, 21),
                lblTime        = GetLabel(17, 22),
                lblGmt         = GetLabel(17, 30),
                lblCity        = GetLabel(17, 23),
                lblLat         = GetLabel(17, 24),
                lblLong        = GetLabel(17, 25),
                lblTz          = GetLabel(17, 26),
                lblDst         = GetLabel(17, 27),
                lblHouseSystem = GetLabel(17, 31),
                name = string.Join(" ", new[] { r.URD_Name, r.URD_MiddleName, r.URD_LastName }.Where(x => !string.IsNullOrWhiteSpace(x))),
                date = r.URD_BirthDay.ToString("d", System.Globalization.CultureInfo.CurrentCulture),
                time = r.URD_BirthTime?.ToString(@"hh\:mm\:ss") ?? "-",
                gmt  = r.URD_GMT?.ToString(@"hh\:mm\:ss") ?? "-",
                city = r.URD_BirthCity ?? "-",
                lat  = FormatCoordColon(r.URD_Latitude_DMS, r.URD_Lat_NS),
                lng  = FormatCoordColon(r.URD_Longitude_DMS, r.URD_Long_EW),
                tz   = r.URD_TimeZone?.ToString("0.##") ?? "0",
                dst  = (r.URD_IsDST ? (r.URD_DSTOffset ?? 1m) : 0m).ToString("0.##"),
                houseSystem = houseSystemName ?? CurrentHouseSystemName
            };
        }

        public async Task<IActionResult> OnGetSetCurrentRadixAsync(int urdId)
        {
            LanguageNumber = ResolveLanguageId();
            LcmLabels = await _lcmService.GetLabelsForFormAsync(1, 5, LanguageNumber);
            HttpContext.Session.SetInt32("CurrentUrdId", urdId);
            var radix = urdId > 0 ? await _userRadixDataService.GetRadixDataByIdAsync(urdId) : null;
            var hsName = radix != null ? await ResolveHouseSystemNameAsync(radix.URD_HouseSystem, LanguageNumber) : string.Empty;
            var wm = radix?.URD_WheelMode == 2 ? 2 : 1;
            return new JsonResult(new { success = true, wheelMode = wm, radixInfo = BuildRadixInfo(radix, hsName) });
        }

        public async Task<IActionResult> OnGetSaveWheelModeAsync(int urdId, int wheelMode)
        {
            var mode = wheelMode == 2 ? 2 : 1;
            if (urdId > 0)
            {
                await _userRadixDataService.SaveWheelModeAsync(urdId, mode);
            }
            HttpContext.Session.SetInt32("LastWheelMode", mode);
            Response.Cookies.Append("MCA_WheelMode", mode.ToString(), new CookieOptions
            {
                Expires = DateTimeOffset.UtcNow.AddYears(1),
                HttpOnly = false,
                IsEssential = true,
                SameSite = SameSiteMode.Lax
            });
            return new JsonResult(new { success = true, wheelMode = mode });
        }

        public async Task<IActionResult> OnGetProgressionBirthAspectsAsync(int progUrdId, int birthUrdId, string mode = "year")
        {
            if (progUrdId <= 0 || birthUrdId <= 0)
                return new JsonResult(new { ok = false });

            int lngId = ResolveLanguageId();
            string winMode = string.Equals(mode, "birthday", StringComparison.OrdinalIgnoreCase) ? "birthday" : "year";
            var data = await _progressionAspectService.GetProgressionBirthWithCompanionAsync(progUrdId, birthUrdId, lngId, winMode);
            if (data == null)
                return new JsonResult(new { ok = false });

            return new JsonResult(new { ok = true, windowMode = winMode, data });
        }

        public async Task<IActionResult> OnGetProgressionYearAspectsAsync(int progUrdId, string mode = "year")
        {
            if (progUrdId <= 0)
                return new JsonResult(new { ok = false });

            int lngId = ResolveLanguageId();
            string winMode = string.Equals(mode, "birthday", StringComparison.OrdinalIgnoreCase) ? "birthday" : "year";
            var data = await _progressionAspectService.GetProgressionYearWithCompanionAsync(progUrdId, lngId, winMode);
            if (data == null)
                return new JsonResult(new { ok = false });

            return new JsonResult(new { ok = true, windowMode = winMode, data });
        }

        private async Task<List<SavedProgOption>> LoadSavedProgressionsAsync(int parentUrdId)
        {
            var list = new List<SavedProgOption>();
            try
            {
                using var conn = new SqlConnection(_connectionString);
                await conn.OpenAsync();
                const string sql = @"
                    SELECT URD_ID, URD_CalculateYear, ISNULL(URD_GielesMethod, 0), URD_BirthDay
                    FROM [HOR].[tbl_HOR_URD_UserRadixData]
                    WHERE URD_Parent_URD_ID = @ParentId
                      AND URD_HTY_Number = 2
                    ORDER BY URD_BirthDay ASC, URD_GMT ASC;";
                using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@ParentId", parentUrdId);
                using var rdr = await cmd.ExecuteReaderAsync();
                while (await rdr.ReadAsync())
                {
                    list.Add(new SavedProgOption
                    {
                        UrdId = rdr.GetInt32(0),
                        CalculateYear = rdr.IsDBNull(1) ? DateTime.Now.Year : rdr.GetInt32(1),
                        GielesMethod = !rdr.IsDBNull(2) && rdr.GetBoolean(2),
                        CalculatedDate = rdr.GetDateTime(3)
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not load saved progressions for URD_ID {UrdId}", parentUrdId);
            }
            return list;
        }

        private async Task LoadProgressionBannerAsync(UserRadixData progRadix)
        {
            try
            {
                using var conn = new SqlConnection(_connectionString);
                await conn.OpenAsync();
                const string sql = @"
                    SELECT
                        p.URD_CalculateYear,
                        ISNULL(p.URD_GielesMethod, 0),
                        LTRIM(RTRIM(CONCAT(ISNULL(b.URD_Name, p.URD_Name), ' ', ISNULL(b.URD_MiddleName, p.URD_MiddleName), ' ', ISNULL(b.URD_LastName, p.URD_LastName)))),
                        ISNULL(p.URD_Parent_URD_ID, p.URD_ID)
                    FROM [HOR].[tbl_HOR_URD_UserRadixData] p
                    LEFT JOIN [HOR].[tbl_HOR_URD_UserRadixData] b ON b.URD_ID = p.URD_Parent_URD_ID
                    WHERE p.URD_ID = @ProgUrdId;";
                using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@ProgUrdId", progRadix.URD_ID);
                using var rdr = await cmd.ExecuteReaderAsync();
                if (await rdr.ReadAsync())
                {
                    int calcYear = rdr.IsDBNull(0) ? progRadix.URD_BirthDay.Year : rdr.GetInt32(0);
                    bool gieles = !rdr.IsDBNull(1) && rdr.GetBoolean(1);
                    string pName = rdr.IsDBNull(2) ? string.Empty : rdr.GetString(2).Trim();
                    BioBirthUrdId = rdr.IsDBNull(3) ? progRadix.URD_ID : rdr.GetInt32(3);
                    ProgressionPersonName = pName;
                    string gmtStr = progRadix.URD_GMT?.ToString(@"hh\:mm\:ss") ?? "12:00:00";
                    string prefix = GetChartLabel(19, 5);
                    string namePart = string.IsNullOrWhiteSpace(pName) ? string.Empty : $"{pName} — ";
                    ProgressionBannerText = $"{prefix}: {namePart}{calcYear} ({progRadix.URD_BirthDay:dd-MM-yyyy} {gmtStr} GMT){(gieles ? " [G]" : "")}";
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not load progression banner for URD_ID {UrdId}", progRadix.URD_ID);
            }
        }
    }

    public class SaveTipPositionsRequest
    {
        public int UrdId { get; set; }
        public List<HousePosition> Positions { get; set; } = [];
    }
    public class HousePosition
    {
        public int HouseNr { get; set; }
        public int X       { get; set; }
        public int Y       { get; set; }
    }
    public class SavePlanetTipPositionsRequest
    {
        public int UrdId { get; set; }
        public List<PlanetTipPosition> Positions { get; set; } = [];
    }
    public class PlanetTipPosition
    {
        public int Apn { get; set; }
        public int X   { get; set; }
        public int Y   { get; set; }
    }
}
