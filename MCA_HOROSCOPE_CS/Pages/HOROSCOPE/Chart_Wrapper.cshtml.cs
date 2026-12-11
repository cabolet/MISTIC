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
        private readonly MCA_Shared.Services.LcmService _lcmService;
        private readonly ILogger<Chart_WrapperModel> _logger;
        private readonly string _connectionString;

        public Dictionary<(int CardId, int LabelNumber), string> LcmLabels { get; set; } = new();
        public Dictionary<(int CardId, int LabelNumber), string> PopupLabels { get; set; } = new();
        public List<UserRadixData> SavedRadixList { get; set; } = new();
        public UserRadixData? CurrentRadix { get; set; }

        public string SavedHouseTipPositionsJson   { get; set; } = "null";
        public string SavedPlanetTipPositionsJson  { get; set; } = "null";
        public int LanguageNumber { get; set; } = 1;

        public Chart_WrapperModel(UserRadixDataService userRadixDataService,
                                   MCA_Shared.Services.LcmService lcmService,
                                   ILogger<Chart_WrapperModel> logger,
                                   IConfiguration configuration)
        {
            _userRadixDataService = userRadixDataService;
            _lcmService = lcmService;
            _logger = logger;
            _connectionString = ConnectionHelper.GetHoroscopeConnectionString(configuration, logger)
                ?? throw new InvalidOperationException("Connection string 'HOROSCOPE' is not configured.");
        }

        public string GetLabel(int cardId, int labelNumber)
            => MCA_Shared.Services.LcmService.GetLabel(LcmLabels, cardId, labelNumber);

        public string GetPopupLabel(int cardId, int labelNumber)
            => MCA_Shared.Services.LcmService.GetLabel(PopupLabels, cardId, labelNumber);

        private int ResolveLanguageId()
            => MCA_Shared.Services.LcmService.ResolveLanguageId(HttpContext);

        public async Task OnGetAsync(int? urdId = null)
        {
            LanguageNumber = ResolveLanguageId();
            LcmLabels = await _lcmService.GetLabelsForFormAsync(1, 5, LanguageNumber);
            PopupLabels = await _lcmService.GetLabelsForFormAsync(1, 5002, LanguageNumber);

            var userName = User.Identity?.Name;
            if (string.IsNullOrEmpty(userName)) return;

            SavedRadixList = await _userRadixDataService.GetAllUserRadixDataAsync(userName);

            CurrentRadix = urdId.HasValue
                ? await _userRadixDataService.GetRadixDataByIdAsync(urdId.Value)
                : await _userRadixDataService.GetLatestUserRadixDataAsync(userName);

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

        public IActionResult OnGetSetCurrentRadix(int urdId)
        {
            HttpContext.Session.SetInt32("CurrentUrdId", urdId);
            return new OkResult();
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
