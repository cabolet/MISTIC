// =============================================================================
// Created: 2024-12-30
// File: RadixResult.cshtml.cs
// Location: /Pages/RADIX/RadixResult.cshtml.cs
// Purpose: Page model for displaying radix calculation results with input data
// =============================================================================

using MCA_HOROSCOPE_SC.Models;
using MCA_HOROSCOPE_SC.Services;
using MCA_HOROSCOPE_CS.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace MCA_HOROSCOPE_SC.Pages.RADIX
{
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public class RadixResultModel : PageModel
    {
        private readonly RadixRenderer _radixRenderer;
        private readonly RadixService _radixService;
        private readonly UserRadixDataService _userRadixDataService;
        private readonly MCA_Shared.Services.LcmService _lcmService;
        private readonly IConfiguration _configuration;
        private readonly ILogger<RadixResultModel> _logger;

        public Dictionary<(int CardId, int LabelNumber), string> LcmLabels { get; set; } = new();

        public string GetLabel(int cardId, int labelNumber) =>
            MCA_Shared.Services.LcmService.GetLabel(LcmLabels, cardId, labelNumber);

        public RadixData? RadixData { get; set; }
        public RadixInputData? InputData { get; set; }
        public string SvgChart { get; set; } = string.Empty;
        public int URD_ID { get; set; }
        public bool AreHousesSaved { get; set; }  // ✅ Indicator of houses opgeslagen zijn
        public string? SuccessMessage { get; set; }
        public string? ErrorMessage { get; set; }

        public RadixResultModel(
            RadixRenderer radixRenderer, 
            RadixService radixService,
            UserRadixDataService userRadixDataService,
            MCA_Shared.Services.LcmService lcmService,
            IConfiguration configuration,
            ILogger<RadixResultModel> logger)
        {
            _radixRenderer = radixRenderer;
            _radixService = radixService;
            _userRadixDataService = userRadixDataService;
            _lcmService = lcmService;
            _configuration = configuration;
            _logger = logger;
        }

        private int ResolveLanguageId()
            => MCA_Shared.Services.LcmService.ResolveLanguageId(HttpContext);

        public async Task OnGetAsync([FromQuery] int? id)
        {
            _logger.LogInformation("RadixResult OnGetAsync called with id: {Id}", id);
            LcmLabels = await _lcmService.GetLabelsForFormAsync(1, 1001, ResolveLanguageId());

            // ✅ Check TempData for messages
            if (TempData["SuccessMessage"] != null)
            {
                SuccessMessage = TempData["SuccessMessage"].ToString();
            }
            if (TempData["ErrorMessage"] != null)
            {
                ErrorMessage = TempData["ErrorMessage"].ToString();
            }

            if (!id.HasValue || id.Value <= 0)
            {
                _logger.LogWarning("No URD_ID provided or invalid: {Id}", id);
                return;
            }

            URD_ID = id.Value;  // ✅ Store URD_ID for buttons

            // ✅ Ensure session is loaded before reading values
            await HttpContext.Session.LoadAsync();

            try
            {
                _logger.LogInformation("Fetching radix data from database for URD_ID: {Id}", id.Value);

                // Get radix data from database by URD_ID
                var savedRadixData = await _userRadixDataService.GetRadixDataByIdAsync(id.Value);

                if (savedRadixData == null)
                {
                    _logger.LogWarning("No radix data found in database for URD_ID: {Id}", id.Value);
                    ErrorMessage = "Geen radix data gevonden.";
                    return;
                }

                _logger.LogInformation("Radix data found: {Name} {LastName}, Birth: {BirthDate}", 
                    savedRadixData.URD_Name, savedRadixData.URD_LastName, savedRadixData.URD_BirthDay);

                // Set initial success message if no TempData message
                if (string.IsNullOrEmpty(SuccessMessage) && string.IsNullOrEmpty(ErrorMessage))
                {
                    var displayName = "";
                    if (!string.IsNullOrEmpty(savedRadixData.URD_Name))
                    {
                        displayName = savedRadixData.URD_Name;
                        if (!string.IsNullOrEmpty(savedRadixData.URD_LastName))
                            displayName += " " + savedRadixData.URD_LastName;
                    }
                    else if (!string.IsNullOrEmpty(savedRadixData.URD_LastName))
                    {
                        displayName = savedRadixData.URD_LastName;
                    }
                    else
                    {
                        displayName = "Onbekend";
                    }

                    SuccessMessage = string.Format(GetLabel(5, 7), displayName, savedRadixData.URD_BirthDay.ToString("dd-MM-yyyy"));
                }

                // Populate InputData for display
                var languageId = ResolveLanguageId();
                _logger.LogInformation("🌐 Language resolution: Resolved={Resolved}", languageId);

                InputData = new RadixInputData
                {
                    Name = savedRadixData.URD_Name,
                    MiddleName = savedRadixData.URD_MiddleName,
                    LastName = savedRadixData.URD_LastName,
                    BirthDate = savedRadixData.URD_BirthDay.ToString("dd-MM-yyyy"),
                    BirthTime = savedRadixData.URD_BirthTime?.ToString(@"hh\:mm") ?? "",
                    GMTTime = savedRadixData.URD_GMT?.ToString(@"hh\:mm") ?? "",  // Show GMT time
                    SiderealTime = savedRadixData.URD_SiderealTime,  // Show Sidereal Time from database
                    CityName = savedRadixData.URD_BirthCity,
                    Country = savedRadixData.URD_Country,
                    Region = savedRadixData.URD_Region,
                    LatitudeDMS = savedRadixData.URD_Latitude_DMS,
                    Lat_NS = savedRadixData.URD_Lat_NS,
                    LatitudeDecimal = savedRadixData.URD_Latitude_Decimal,  // Decimal latitude
                    LongitudeDMS = savedRadixData.URD_Longitude_DMS,
                    Long_EW = savedRadixData.URD_Long_EW,
                    LongitudeDecimal = savedRadixData.URD_Longitude_Decimal,  // Decimal longitude
                    TimeZoneOffset = savedRadixData.URD_TimeZone,
                    IsDST = savedRadixData.URD_IsDST,
                    HouseSystemType = savedRadixData.URD_HouseSystem ?? 1,
                    HouseSystemName = await GetHouseSystemNameAsync(savedRadixData.URD_HouseSystem ?? 1, languageId)
                };

                _logger.LogInformation("InputData populated successfully");

                // Calculate radix using GMT time from database
                // URD_GMT is the calculated GMT/UTC time that should be used for house calculations
                if (!savedRadixData.URD_GMT.HasValue)
                {
                    _logger.LogError("URD_GMT is null for URD_ID: {Id} - cannot calculate radix without GMT time", id.Value);
                    return;
                }

                var effectiveDate = savedRadixData.URD_EffectiveDate ?? savedRadixData.URD_BirthDay;
                var gmtDateTime = effectiveDate.Date + savedRadixData.URD_GMT.Value;

                _logger.LogInformation("Creating RadixRequest with GMT: {GMT}, Lat: {Lat}, Long: {Long}", 
                    gmtDateTime, savedRadixData.URD_Latitude_Decimal, savedRadixData.URD_Longitude_Decimal);

                var request = new RadixRequest
                {
                    BirthDateTime = gmtDateTime,  // Use GMT time for calculation
                    CityName = savedRadixData.URD_BirthCity ?? string.Empty,
                    HouseSystemType = savedRadixData.URD_HouseSystem ?? 2,
                    LanguageId = languageId,
                    IsDST = savedRadixData.URD_IsDST,
                    LatitudeDecimal = savedRadixData.URD_Latitude_Decimal,
                    LongitudeDecimal = savedRadixData.URD_Longitude_Decimal
                };

                // Calculate radix
                _logger.LogInformation("Calling RadixService.CalculateRadixAsync...");
                RadixData = await _radixService.CalculateRadixAsync(request);

                if (RadixData != null && RadixData.Houses != null)
                {
                    _logger.LogInformation("Radix calculated successfully - {HouseCount} houses found", RadixData.Houses.Count);
                }
                else
                {
                    _logger.LogWarning("Radix calculation returned null or no houses");
                }

                // ✅ Auto-save houses (same pattern as planets: always write, SP handles insert/update)
                if (RadixData?.Houses != null && RadixData.Houses.Count > 0)
                {
                    await SaveHousesToDatabaseAsync(id.Value, savedRadixData, languageId, RadixData.Houses);
                    AreHousesSaved = true;
                }
                else
                {
                    AreHousesSaved = false;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading and calculating radix for URD_ID: {Id}", id.Value);
                ErrorMessage = $"Fout bij laden radix: {ex.Message}";
            }
        }

        /// <summary>
        /// Save calculated houses to database via SP (auto-save on page load)
        /// </summary>
        private async Task SaveHousesToDatabaseAsync(int urdId, MCA_HOROSCOPE_CS.Models.UserRadixData radix, int languageId, List<House> houses)
        {
            try
            {
                var housesTable = new System.Data.DataTable();
                housesTable.Columns.Add("UHR_House_Number", typeof(int));
                housesTable.Columns.Add("UHR_ASI_Number", typeof(int));
                housesTable.Columns.Add("UHR_str_PlanetCoordinate", typeof(string));
                housesTable.Columns.Add("UHR_Longitude_Decimal", typeof(decimal));
                housesTable.Columns.Add("UHR_Latitude_Decimal", typeof(decimal));

                foreach (var house in houses)
                {
                    housesTable.Rows.Add(
                        house.HouseNumber,
                        house.SignNumber,
                        house.FormattedPosition ?? "",
                        (decimal)house.Longitude,
                        0m
                    );
                }

                var connStr = MCA_Shared.HELPERS.ConnectionHelper.GetHoroscopeConnectionString(_configuration, _logger);
                using var connection = new SqlConnection(connStr);
                await connection.OpenAsync();

                using var command = new SqlCommand("[HOR].[prc_HOR_SaveUserHoroscopeData]", connection);
                command.CommandType = System.Data.CommandType.StoredProcedure;
                command.Parameters.AddWithValue("@iMethod", "RADIX");
                command.Parameters.AddWithValue("@URD_ID", urdId);
                command.Parameters.AddWithValue("@HTY_Number", radix.URD_HouseSystem ?? 1);
                command.Parameters.AddWithValue("@LNG", languageId);

                var tvpHouses = command.Parameters.AddWithValue("@Houses", housesTable);
                tvpHouses.SqlDbType = System.Data.SqlDbType.Structured;
                tvpHouses.TypeName = "[HOR].[typ_HOR_UHR_UserHoroscopeRadix]";

                var emptyPlanets = new System.Data.DataTable();
                emptyPlanets.Columns.Add("UHP_APN_Number", typeof(int));
                emptyPlanets.Columns.Add("UHP_ASI_Number", typeof(int));
                emptyPlanets.Columns.Add("UHP_str_PlanetCoordinate", typeof(string));
                emptyPlanets.Columns.Add("UHP_Direction", typeof(string));
                emptyPlanets.Columns.Add("UHP_Speed_Decimal", typeof(decimal));
                emptyPlanets.Columns.Add("UHP_Longitude_Decimal", typeof(decimal));
                emptyPlanets.Columns.Add("UHP_Latitude_Decimal", typeof(decimal));
                emptyPlanets.Columns.Add("UHP_Coordiname_Degree", typeof(int));
                emptyPlanets.Columns.Add("UHP_Coordiname_Minute", typeof(int));
                emptyPlanets.Columns.Add("UHP_Coordiname_Second", typeof(decimal));
                var tvpPlanets = command.Parameters.AddWithValue("@Planets", emptyPlanets);
                tvpPlanets.SqlDbType = System.Data.SqlDbType.Structured;
                tvpPlanets.TypeName = "[HOR].[typ_HOR_UHP_UserHoroscopePlanets]";

                var emptyTtXy = new System.Data.DataTable();
                emptyTtXy.Columns.Add("UHT_HouseNr", typeof(int));
                emptyTtXy.Columns.Add("UHR_TT_Location_X", typeof(decimal));
                emptyTtXy.Columns.Add("UHR_TT_Location_Y", typeof(decimal));
                var tvpTtXy = command.Parameters.AddWithValue("@TT_XY", emptyTtXy);
                tvpTtXy.SqlDbType = System.Data.SqlDbType.Structured;
                tvpTtXy.TypeName = "[HOR].[typ_HOR_UHR_HouseLocations]";

                var emptyPlanetTtXy = new System.Data.DataTable();
                emptyPlanetTtXy.Columns.Add("UHP_APN_Number", typeof(int));
                emptyPlanetTtXy.Columns.Add("UHP_TT_Location_X", typeof(decimal));
                emptyPlanetTtXy.Columns.Add("UHP_TT_Location_Y", typeof(decimal));
                var tvpPlanetTtXy = command.Parameters.AddWithValue("@PLANET_TT_XY", emptyPlanetTtXy);
                tvpPlanetTtXy.SqlDbType = System.Data.SqlDbType.Structured;
                tvpPlanetTtXy.TypeName = "[HOR].[typ_HOR_UHP_PlanetLocations]";

                await command.ExecuteNonQueryAsync();

                _logger.LogInformation("✅ Auto-saved {Count} houses for URD_ID={UrdId}", houses.Count, urdId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error auto-saving houses for URD_ID: {UrdId}", urdId);
                // Non-fatal: page still renders with calculated data
            }
        }

        private async Task<string> GetHouseSystemNameAsync(int houseSystemType, int languageId)
        {
            try
            {
                var houseSystems = await _userRadixDataService.GetHouseSystemsAsync(languageId);
                var match = houseSystems.FirstOrDefault(h => h.HST_Order == houseSystemType);
                return match?.HST_Name ?? houseSystemType.ToString();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching house system name for type {Type}", houseSystemType);
                return houseSystemType.ToString();
            }
        }

        /// <summary>
        /// AJAX handler: Delete saved houses from database (NOT the URD!)
        /// </summary>
        public async Task<IActionResult> OnPostDeleteHousesAsync([FromBody] DeleteHousesRequest request)
        {
            try
            {
                _logger.LogWarning("🗑️ Delete houses request received: URD_ID={UrdId}", request.UrdId);

                var userName = User.Identity?.Name;

                // Get radix data to verify ownership
                var radix = await _userRadixDataService.GetRadixDataByIdAsync(request.UrdId);
                if (radix == null)
                {
                    return new JsonResult(new { success = false, message = "Radix niet gevonden." });
                }

                // Verify user owns this radix
                if (!MCA_Shared.HELPERS.SecurityHelper.CanAccessRadix(User, radix.URD_User))
                {
                    _logger.LogError("❌ ACCESS DENIED! User={User}, Owner={Owner}", userName, radix.URD_User);
                    return new JsonResult(new { success = false, message = "Geen toegang tot deze radix." });
                }

                // Delete ONLY houses from database (NOT URD!)
                var connStr = MCA_Shared.HELPERS.ConnectionHelper.GetHoroscopeConnectionString(_configuration, _logger);
                using var connection = new SqlConnection(connStr);
                await connection.OpenAsync();

                var command = new SqlCommand(
                    "DELETE FROM [HOR].[tbl_HOR_UHR_UserHoroscopeRadix] WHERE UHR_URD_ID = @URD_ID",
                    connection);
                command.Parameters.AddWithValue("@URD_ID", request.UrdId);

                var rowsDeleted = await command.ExecuteNonQueryAsync();

                _logger.LogInformation("Deleted {Rows} houses for URD_ID: {UrdId}", rowsDeleted, request.UrdId);

                // ✅ Store message in TempData for persistence after reload
                TempData["SuccessMessage"] = $"{rowsDeleted} huizen verwijderd ✓";

                return new JsonResult(new
                {
                    success = true,
                    message = $"{rowsDeleted} huizen verwijderd ✓",
                    reload = true
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting houses for URD_ID: {UrdId}", request.UrdId);
                return new JsonResult(new { success = false, message = $"Fout: {ex.Message}" });
            }
        }
    }

    /// <summary>
    /// Request model for delete houses
    /// </summary>
    public class DeleteHousesRequest
    {
        public int UrdId { get; set; }
    }

    /// <summary>
    /// Format Sidereal Time in hours to HH:MM:SS format
    /// </summary>
    public static class SiderealTimeHelper
    {
        public static string FormatSiderealTime(decimal siderealHours)
        {
            var totalSeconds = (double)siderealHours * 3600.0;
            var hours = (int)Math.Floor(totalSeconds / 3600.0);
            var minutes = (int)Math.Floor((totalSeconds % 3600.0) / 60.0);
            var seconds = (int)Math.Round(totalSeconds % 60.0);

            return $"{hours:D2}:{minutes:D2}:{seconds:D2}";
        }
    }

    /// <summary>
    /// Input data for radix calculation display
    /// </summary>
    public class RadixInputData
    {
        public string? Name { get; set; }
        public string? MiddleName { get; set; }
        public string? LastName { get; set; }
        public string BirthDate { get; set; } = string.Empty;
        public string BirthTime { get; set; } = string.Empty;
        public string GMTTime { get; set; } = string.Empty;  // GMT/UTC time for display
        public string? CityName { get; set; }
        public string? Country { get; set; }
        public string? Region { get; set; }
        public string? LatitudeDMS { get; set; }
        public string? Lat_NS { get; set; }
        public decimal? LatitudeDecimal { get; set; }  // Decimal latitude for display
        public string? LongitudeDMS { get; set; }
        public string? Long_EW { get; set; }
        public decimal? LongitudeDecimal { get; set; }  // Decimal longitude for display
        public decimal? TimeZoneOffset { get; set; }
        public bool IsDST { get; set; }
        public decimal? SiderealTime { get; set; }  // Sidereal time in hours
        public int HouseSystemType { get; set; }
        public string HouseSystemName { get; set; } = string.Empty;
    }
}
