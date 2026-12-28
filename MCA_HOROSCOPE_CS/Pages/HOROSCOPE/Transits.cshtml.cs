// =============================================================================
// Version     : 01.01.064
// File        : Transits.cshtml.cs
// Location    : /Pages/HOROSCOPE/Transits.cshtml.cs
// Description : Compact popup PageModel for managing Transit dates/locations
//               per Birth Radix (Create, Edit, Delete, Run -> Chart_Wrapper).
// =============================================================================

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MCA_HOROSCOPE_CS.Models;
using MCA_HOROSCOPE_CS.Services;
using MCA_Shared.HELPERS;
using MCA_Shared.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace MCA_HOROSCOPE_CS.Pages.HOROSCOPE
{
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public class TransitsModel : PageModel
    {
        private readonly LcmService _lcmService;
        private readonly UserRadixDataService _userRadixDataService;
        private readonly RadixLocationService _locationService;
        private readonly TransitService _transitService;
        private readonly RadixService _radixService;
        private readonly IConfiguration _configuration;
        private readonly ILogger<TransitsModel> _logger;

        public TransitsModel(
            LcmService lcmService,
            UserRadixDataService userRadixDataService,
            RadixLocationService locationService,
            TransitService transitService,
            RadixService radixService,
            IConfiguration configuration,
            ILogger<TransitsModel> logger)
        {
            _lcmService = lcmService;
            _userRadixDataService = userRadixDataService;
            _locationService = locationService;
            _transitService = transitService;
            _radixService = radixService;
            _configuration = configuration;
            _logger = logger;
        }

        public Dictionary<(int CardId, int LabelNumber), string> LcmLabels { get; set; } = new();
        public List<UserRadixData> BirthRadices { get; set; } = new();
        public List<ProgressYearOption> ProgressYears { get; set; } = new();
        public List<RadixLocationDto> Locations { get; set; } = new();
        public List<SavedTransitRow> SavedTransits { get; set; } = new();

        public int? SelectedBirthUrdId { get; set; }
        public int? SelectedProgressUrdId { get; set; }
        public int? SelectedUrlId { get; set; }
        public int? EditUtdId { get; set; }
        public DateTime TransitDateTime { get; set; } = DateTime.Now;
        public string? StatusWarning { get; set; }

        public class ProgressYearOption
        {
            public int UrdId { get; set; }
            public int CalculateYear { get; set; }
            public bool GielesMethod { get; set; }
        }

        public string GetLabel(int cardId, int labelNumber)
            => LcmService.GetLabel(LcmLabels, cardId, labelNumber);

        public async Task OnGetAsync(int? birthUrdId = null, int? urdId = null)
        {
            int languageId = LcmService.ResolveLanguageId(HttpContext);
            await LoadLabelsAsync(languageId);

            var allRadices = await _userRadixDataService.GetAllUserRadixDataAsync(ResolveUserEmail());
            BirthRadices = allRadices.Where(r => (r.URD_HTY_Number ?? 1) == 1).ToList();

            int? requestedId = UserRadixDataService.ResolveActiveUrdId(HttpContext, birthUrdId ?? urdId);
            SelectedBirthUrdId = (requestedId.HasValue && BirthRadices.Any(r => r.URD_ID == requestedId.Value))
                ? requestedId.Value
                : BirthRadices.FirstOrDefault()?.URD_ID;
            TransitDateTime = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, DateTime.Now.Hour, DateTime.Now.Minute, 0);

            if (SelectedBirthUrdId.HasValue && SelectedBirthUrdId.Value > 0)
            {
                await LoadContextForRadixAsync(SelectedBirthUrdId.Value);
                SelectedProgressUrdId = ProgressYears.FirstOrDefault()?.UrdId;
                SelectedUrlId = Locations.FirstOrDefault(l => l.IsDefault)?.UrlId ?? Locations.FirstOrDefault()?.UrlId;
            }
        }

        public async Task<IActionResult> OnPostSaveTransitAsync(
            int birthUrdId,
            int? editUtdId,
            int? progressUrdId,
            int? urlId,
            DateTime transitDateTime)
        {
            int languageId = LcmService.ResolveLanguageId(HttpContext);
            await LoadLabelsAsync(languageId);

            var allRadices = await _userRadixDataService.GetAllUserRadixDataAsync(ResolveUserEmail());
            BirthRadices = allRadices.Where(r => (r.URD_HTY_Number ?? 1) == 1).ToList();

            SelectedBirthUrdId = birthUrdId;
            SelectedProgressUrdId = progressUrdId;
            SelectedUrlId = urlId;
            TransitDateTime = transitDateTime;

            var result = await _transitService.CalculateAndSaveTransitAsync(
                birthUrdId,
                progressUrdId,
                urlId,
                transitDateTime,
                languageId,
                editUtdId);

            if (result != null && result.DstWarning)
                StatusWarning = GetLabel(34, 11);

            await LoadContextForRadixAsync(birthUrdId);
            return Page();
        }

        public async Task<IActionResult> OnPostDeleteTransitAsync(int birthUrdId, int utdId)
        {
            await _transitService.DeleteTransitAsync(utdId);
            return RedirectToPage(new { birthUrdId, popup = 1 });
        }

        public async Task<IActionResult> OnGetSearchCitiesAsync(string query)
        {
            if (string.IsNullOrWhiteSpace(query) || query.Trim().Length < 2)
                return new JsonResult(new List<MCA_HOROSCOPE_SC.Models.CitySearchResult>());

            var results = await _radixService.SearchCitiesAsync(query.Trim(), DateTime.Today);
            return new JsonResult(results.Take(100));
        }

        public async Task<IActionResult> OnGetCityDetailsAsync(int wccId, DateTime? targetDate = null)
        {
            var details = await _radixService.GetCityDetailsAsync(wccId, targetDate ?? DateTime.Today);
            if (details == null) return NotFound();
            return new JsonResult(details);
        }

        public async Task<IActionResult> OnPostSaveLocationAsync([FromBody] RadixLocationDto dto)
        {
            if (dto == null || dto.BirthUrdId <= 0 || string.IsNullOrWhiteSpace(dto.LocationName))
                return BadRequest(new { error = "Invalid location data." });

            dto.LongEw = dto.LongitudeDecimal < 0 ? "W" : "E";
            dto.LatNs = dto.LatitudeDecimal < 0 ? "S" : "N";
            int savedId = await _locationService.SaveLocationAsync(dto, isUpdate: dto.UrlId > 0);
            var list = await _locationService.GetLocationsByRadixAsync(dto.BirthUrdId);
            return new JsonResult(new { savedId, locations = list });
        }

        public async Task<IActionResult> OnPostDeleteLocationAsync(int birthUrdId, int urlId)
        {
            await _locationService.DeleteLocationAsync(birthUrdId, urlId);
            var list = await _locationService.GetLocationsByRadixAsync(birthUrdId);
            return new JsonResult(new { locations = list });
        }

        private async Task LoadLabelsAsync(int languageId)
        {
            var f12 = await _lcmService.GetLabelsForFormAsync(1, 12, languageId);
            var f1201 = await _lcmService.GetLabelsForFormAsync(1, 1201, languageId);
            foreach (var kv in f12) LcmLabels[kv.Key] = kv.Value;
            foreach (var kv in f1201) LcmLabels[kv.Key] = kv.Value;
        }

        private async Task LoadContextForRadixAsync(int birthUrdId)
        {
            Locations = await _locationService.GetLocationsByRadixAsync(birthUrdId);
            SavedTransits = await _transitService.GetSavedTransitsAsync(birthUrdId);
            ProgressYears = new List<ProgressYearOption>();

            var connStr = ConnectionHelper.GetConnectionString(_configuration, "HOROSCOPE", _logger);
            await using var conn = new SqlConnection(connStr);
            await conn.OpenAsync();
            const string sql = @"
                SELECT URD_ID, ISNULL(URD_CalculateYear, YEAR(GETDATE())), ISNULL(URD_GielesMethod, 0)
                FROM [HOR].[tbl_HOR_URD_UserRadixData]
                WHERE URD_Parent_URD_ID = @BirthId AND URD_HTY_Number = 2
                ORDER BY URD_CalculateYear DESC, URD_GielesMethod DESC, URD_ID DESC;";
            await using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@BirthId", birthUrdId);
            await using var rdr = await cmd.ExecuteReaderAsync();
            while (await rdr.ReadAsync())
            {
                ProgressYears.Add(new ProgressYearOption
                {
                    UrdId = rdr.GetInt32(0),
                    CalculateYear = rdr.GetInt32(1),
                    GielesMethod = rdr.GetBoolean(2)
                });
            }
        }

        private string ResolveUserEmail()
            => User?.Identity?.Name ?? "mike@cabolet.com";
    }
}
