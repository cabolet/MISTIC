// =============================================================================
// Created: 2025-01-07
// File: Planets.cshtml.cs
// Location: /Pages/PLANETS/Planets.cshtml.cs
// Purpose: Page model for planet position display
// =============================================================================

using MCA_HOROSCOPE_CS.Models;
using MCA_HOROSCOPE_CS.Services;
using MCA_HOROSCOPE_SC.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace MCA_HOROSCOPE_CS.Pages.PLANETS
{
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public class PlanetsModel : PageModel
    {
        private readonly PlanetService _planetService;
        private readonly UserRadixDataService _userRadixDataService;
        private readonly HoroscopeService _horoscopeService;
        private readonly RadixService _radixService;
        private readonly MCA_Shared.Services.LcmService _lcmService;
        private readonly IConfiguration _configuration;
        private readonly ILogger<PlanetsModel> _logger;

        public Dictionary<(int CardId, int LabelNumber), string> LcmLabels { get; set; } = new();
        public List<PlanetFull> Planets { get; set; } = new();
        public List<House> Houses { get; set; } = new();  // ✅ Huizen voor huis berekening
        public House? Ascendant { get; set; }  // ✅ NIEUW - Huis 1 = ASC
        public House? MediumCoeli { get; set; }  // ✅ NIEUW - Huis 10 = MC
        public UserRadixData? RadixData { get; set; }
        public List<UserRadixData> SavedRadixList { get; set; } = new();
        public bool ArePlanetsSaved { get; set; }  // ✅ Indicator of planeten al opgeslagen zijn
        public string? ErrorMessage { get; set; }
        public string? SuccessMessage { get; set; }

        public PlanetsModel(
            PlanetService planetService,
            UserRadixDataService userRadixDataService,
            HoroscopeService horoscopeService,
            RadixService radixService,
            MCA_Shared.Services.LcmService lcmService,
            IConfiguration configuration,
            ILogger<PlanetsModel> logger)
        {
            _planetService = planetService;
            _userRadixDataService = userRadixDataService;
            _horoscopeService = horoscopeService;
            _radixService = radixService;
            _lcmService = lcmService;
            _configuration = configuration;
            _logger = logger;
        }

        public string GetLabel(int cardId, int labelNumber)
            => MCA_Shared.Services.LcmService.GetLabel(LcmLabels, cardId, labelNumber);

        private int ResolveLanguageId()
            => MCA_Shared.Services.LcmService.ResolveLanguageId(HttpContext);

        /// <summary>
        /// Load planets for last used radix (URD)
        /// </summary>
        public async Task OnGetAsync(int? urdId = null)
        {
            try
            {
                int languageId = ResolveLanguageId();
                LcmLabels = await _lcmService.GetLabelsForFormAsync(1, 2, languageId);

                // Get current user
                var userName = User.Identity?.Name;
                if (string.IsNullOrEmpty(userName))
                {
                    ErrorMessage = "U moet ingelogd zijn om planeten te bekijken.";
                    return;
                }

                // ✅ Load all saved radix data for dropdown
                SavedRadixList = await _userRadixDataService.GetAllUserRadixDataAsync(userName);

                // Get radix data - either specified urdId or latest
                UserRadixData? targetRadix = null;
                int? effectiveUrdId = UserRadixDataService.ResolveActiveUrdId(HttpContext, urdId);

                if (effectiveUrdId.HasValue)
                {
                    targetRadix = await _userRadixDataService.GetRadixDataByIdAsync(effectiveUrdId.Value);

                    if (targetRadix == null || !MCA_Shared.HELPERS.SecurityHelper.CanAccessRadix(User, targetRadix.URD_User))
                    {
                        if (urdId.HasValue)
                        {
                            ErrorMessage = "Radix niet gevonden of geen toegang.";
                            return;
                        }
                        targetRadix = null;
                    }
                }

                if (targetRadix == null)
                {
                    targetRadix = await _userRadixDataService.GetLatestUserRadixDataAsync(userName);
                }

                if (targetRadix == null)
                {
                    ErrorMessage = "Geen radix data gevonden. Ga eerst naar Calculate om een radix te maken.";
                    return;
                }

                RadixData = targetRadix;
                UserRadixDataService.SetActiveUrdId(HttpContext, targetRadix.URD_ID, targetRadix.URD_HTY_Number);

                // ✅ Gebruik opgeslagen GMT-tijd direct uit de radix
                var birthDateTimeForCalc = (targetRadix.URD_EffectiveDate ?? targetRadix.URD_BirthDay).Date;
                var birthTimeGmt         = targetRadix.URD_GMT ?? new TimeSpan(12, 0, 0);

                _logger.LogInformation("Calculating planets for URD_ID {UrdId}: Date={Date}, Time={Time}",
                    targetRadix.URD_ID, birthDateTimeForCalc.ToString("yyyy-MM-dd"), birthTimeGmt.ToString(@"hh\:mm\:ss"));

                // ✅ Check if planets are already saved in database
                ArePlanetsSaved = await CheckIfPlanetsSavedAsync(targetRadix.URD_ID);

                // ✅ Load planets: use SAVED if available (has House_Number), otherwise calculate
                if (ArePlanetsSaved)
                {
                    _logger.LogInformation("Loading SAVED planets for URD_ID {UrdId} via GET_SAVED_PLANETS (has House_Number)", targetRadix.URD_ID);
                    Planets = await LoadSavedPlanetsAsync(targetRadix.URD_ID, languageId);
                }
                else
                {
                    _logger.LogInformation("Calculating NEW planets for URD_ID {UrdId} via PLANETS_FULL (no House_Number)", targetRadix.URD_ID);
                    Planets = await LoadPlanetsWithUrdIdAsync(targetRadix.URD_ID, birthDateTimeForCalc, birthTimeGmt, languageId);
                }

                // ✅ DEBUG: Log Chiron's APN_Number
                var chiron = Planets.FirstOrDefault(p => p.APN_Name?.Contains("CHIRON") == true);
                if (chiron != null)
                {
                    _logger.LogWarning("🔍 DEBUG CHIRON: APN_Number={Num}, APN_Name={Name}, APN_Symbol={Symbol}", 
                        chiron.APN_Number, chiron.APN_Name, chiron.APN_Symbol);
                }

                // ✅ Load houses DIRECT from DATABASE (already calculated and saved!)
                Houses = await LoadHousesFromDatabaseAsync(targetRadix.URD_ID, languageId);

                // ✅ Extract ASC and MC for special display
                Ascendant = Houses.FirstOrDefault(h => h.HouseNumber == 1);
                MediumCoeli = Houses.FirstOrDefault(h => h.HouseNumber == 10);

                _logger.LogInformation("✅ Loaded {HouseCount} houses from DATABASE for URD_ID {UrdId}",
                    Houses.Count, targetRadix.URD_ID);

                if (Ascendant != null)
                    _logger.LogInformation("  ASC (Huis 1): {Pos} in {Sign}", Ascendant.FormattedPosition, Ascendant.SignSymbol);
                if (MediumCoeli != null)
                    _logger.LogInformation("  MC (Huis 10): {Pos} in {Sign}", MediumCoeli.FormattedPosition, MediumCoeli.SignSymbol);

                // Override with TempData message if present (from Save/Delete)
                if (TempData["SuccessMessage"] != null)
                {
                    SuccessMessage = TempData["SuccessMessage"]?.ToString();
                }

                _logger.LogInformation("Loaded {Count} planets for URD_ID {UrdId}", Planets.Count, targetRadix.URD_ID);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading planets");
                ErrorMessage = $"Fout bij laden planeten: {ex.Message}";
            }
        }

        /// <summary>
        /// Build display name from radix data
        /// </summary>
        private string BuildDisplayName(UserRadixData radix)
        {
            var name = "";
            if (!string.IsNullOrEmpty(radix.URD_Name))
            {
                name = radix.URD_Name;
                if (!string.IsNullOrEmpty(radix.URD_MiddleName))
                    name += " " + radix.URD_MiddleName;
                if (!string.IsNullOrEmpty(radix.URD_LastName))
                    name += " " + radix.URD_LastName;
            }
            else if (!string.IsNullOrEmpty(radix.URD_LastName))
            {
                name = radix.URD_LastName;
            }
            else
            {
                name = "Onbekend";
            }
            return name;
        }

        /// <summary>
        /// Check if planets are already saved in database for this URD_ID
        /// </summary>
        private async Task<bool> CheckIfPlanetsSavedAsync(int urdId)
        {
            try
            {
                var connStr = MCA_Shared.HELPERS.ConnectionHelper.GetHoroscopeConnectionString(_configuration, _logger);
                using var connection = new SqlConnection(connStr);
                await connection.OpenAsync();

                using var command = new SqlCommand("[HOR].[prc_HOR_GetHoroscopePlanets]", connection);
                command.CommandType = System.Data.CommandType.StoredProcedure;

                command.Parameters.AddWithValue("@iMethod", "GET_SAVEDPLANETSCOUNT");
                command.Parameters.AddWithValue("@URD_ID", urdId);
                command.Parameters.AddWithValue("@iECHO", 0);

                var count = (int)(await command.ExecuteScalarAsync() ?? 0);
                return count > 0;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking if planets are saved for URD_ID: {UrdId}", urdId);
                return false;
            }
        }

        /// <summary>
        /// Load planets using SP with @URD_ID parameter (consistent results - always 13 planets)
        /// This ensures Pars Fortuna and other extra planets are included
        /// </summary>
        private async Task<List<PlanetFull>> LoadPlanetsWithUrdIdAsync(int urdId, DateTime birthDate, TimeSpan gmtTime, int languageId)
        {
            var planets = new List<PlanetFull>();

            try
            {
                var connStr = MCA_Shared.HELPERS.ConnectionHelper.GetHoroscopeConnectionString(_configuration, _logger);
                using var connection = new SqlConnection(connStr);
                await connection.OpenAsync();

                using var command = new SqlCommand("[HOR].[prc_HOR_GetHoroscopePlanets]", connection);
                command.CommandType = System.Data.CommandType.StoredProcedure;

                command.Parameters.AddWithValue("@iMethod", "PLANETS_FULL");
                command.Parameters.AddWithValue("@URD_ID", urdId);
                command.Parameters.AddWithValue("@B_Date", birthDate);
                command.Parameters.AddWithValue("@B_Time", gmtTime);
                command.Parameters.AddWithValue("@LNG", languageId);
                command.Parameters.AddWithValue("@iECHO", 0);

                using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    var longitude = reader.IsDBNull(reader.GetOrdinal("Longitude_Decimal")) ? 0 : reader.GetDecimal(reader.GetOrdinal("Longitude_Decimal"));

                    // Try to read House_Number from SP, fallback to 0 if column doesn't exist
                    int houseNumber = 0;
                    try
                    {
                        var houseOrdinal = reader.GetOrdinal("House_Number");
                        if (!reader.IsDBNull(houseOrdinal))
                        {
                            houseNumber = reader.GetInt32(houseOrdinal);
                        }
                    }
                    catch (IndexOutOfRangeException)
                    {
                        // Column doesn't exist - will calculate later in view
                        houseNumber = 0;
                    }

                    planets.Add(new PlanetFull
                    {
                        APN_Number = reader.GetInt32(reader.GetOrdinal("APN_Number")),
                        APN_Symbol = reader.IsDBNull(reader.GetOrdinal("APN_Symbol")) ? "" : reader.GetString(reader.GetOrdinal("APN_Symbol")),
                        APN_Name = reader.IsDBNull(reader.GetOrdinal("APN_Name")) ? "" : reader.GetString(reader.GetOrdinal("APN_Name")),
                        ASI_Number = reader.GetInt32(reader.GetOrdinal("ASI_Number")),
                        ASI_Symbol = reader.IsDBNull(reader.GetOrdinal("ASI_Symbol")) ? "" : reader.GetString(reader.GetOrdinal("ASI_Symbol")),
                        ASI_Name = reader.IsDBNull(reader.GetOrdinal("ASI_Name")) ? "" : reader.GetString(reader.GetOrdinal("ASI_Name")),
                        ASI_SVG_XML = "", // Not returned by PLANETS_FULL in SP
                        str_PlanetCoordinate = reader.IsDBNull(reader.GetOrdinal("str_PlanetCoordinate")) ? "" : reader.GetString(reader.GetOrdinal("str_PlanetCoordinate")),
                        Direction = reader.IsDBNull(reader.GetOrdinal("Direction")) ? "D" : reader.GetString(reader.GetOrdinal("Direction")),
                        Longitude_Decimal = longitude,
                        Date = reader.IsDBNull(reader.GetOrdinal("Date")) ? DateTime.MinValue : reader.GetDateTime(reader.GetOrdinal("Date")),
                        Time = reader.IsDBNull(reader.GetOrdinal("Time")) ? TimeSpan.Zero : reader.GetTimeSpan(reader.GetOrdinal("Time")),
                        Speed_Decimal = reader.IsDBNull(reader.GetOrdinal("Speed_Decimal")) ? 0 : reader.GetDecimal(reader.GetOrdinal("Speed_Decimal")),
                        Latitude_Decimal = reader.IsDBNull(reader.GetOrdinal("Latitude_Decimal")) ? 0 : reader.GetDecimal(reader.GetOrdinal("Latitude_Decimal")),
                        JulianDay = reader.IsDBNull(reader.GetOrdinal("JulianDay")) ? 0 : reader.GetDecimal(reader.GetOrdinal("JulianDay")),
                        SideralTime = reader.IsDBNull(reader.GetOrdinal("SideralTime")) ? TimeSpan.Zero : reader.GetTimeSpan(reader.GetOrdinal("SideralTime")),
                        HouseNumber = houseNumber
                    });
                }

                _logger.LogInformation("✅ Loaded {Count} planets via SP with @URD_ID for URD_ID {UrdId}", planets.Count, urdId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading planets with URD_ID for URD_ID: {UrdId}", urdId);
            }

            return planets;
        }

        /// <summary>
        /// Load saved planets from DATABASE using stored procedure
        /// </summary>
        private async Task<List<PlanetFull>> LoadSavedPlanetsAsync(int urdId, int languageId)
        {
            var planets = new List<PlanetFull>();

            try
            {
                var connStr = MCA_Shared.HELPERS.ConnectionHelper.GetHoroscopeConnectionString(_configuration, _logger);
                using var connection = new SqlConnection(connStr);
                await connection.OpenAsync();

                using var command = new SqlCommand("[HOR].[prc_HOR_GetHoroscopePlanets]", connection);
                command.CommandType = System.Data.CommandType.StoredProcedure;

                command.Parameters.AddWithValue("@iMethod", "GET_SAVED_PLANETS");
                command.Parameters.AddWithValue("@URD_ID", urdId);
                command.Parameters.AddWithValue("@LNG", languageId);
                command.Parameters.AddWithValue("@iECHO", 0);

                using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    planets.Add(new PlanetFull
                    {
                        APN_Number = reader.GetInt32(reader.GetOrdinal("UHP_APN_Number")),
                        APN_Symbol = reader.IsDBNull(reader.GetOrdinal("APN_Symbol")) ? "" : reader.GetString(reader.GetOrdinal("APN_Symbol")),
                        APN_Name = reader.IsDBNull(reader.GetOrdinal("APN_Name")) ? "" : reader.GetString(reader.GetOrdinal("APN_Name")),
                        ASI_Number = reader.IsDBNull(reader.GetOrdinal("UHP_ASI_Number")) ? 0 : reader.GetInt32(reader.GetOrdinal("UHP_ASI_Number")),  // ✅ FIX: Read ASI_Number!
                        ASI_Symbol = reader.IsDBNull(reader.GetOrdinal("ASI_Symbol")) ? "" : reader.GetString(reader.GetOrdinal("ASI_Symbol")),
                        ASI_Name = reader.IsDBNull(reader.GetOrdinal("ASI_Name")) ? "" : reader.GetString(reader.GetOrdinal("ASI_Name")),
                        ASI_SVG_XML = reader.IsDBNull(reader.GetOrdinal("ASI_SVG_XML")) ? "" : reader.GetString(reader.GetOrdinal("ASI_SVG_XML")),
                        str_PlanetCoordinate = reader.IsDBNull(reader.GetOrdinal("UHP_str_PlanetCoordinate")) ? "" : reader.GetString(reader.GetOrdinal("UHP_str_PlanetCoordinate")),
                        Direction = reader.IsDBNull(reader.GetOrdinal("UHP_Direction")) ? "D" : reader.GetString(reader.GetOrdinal("UHP_Direction")),
                        Longitude_Decimal = reader.IsDBNull(reader.GetOrdinal("UHP_Longitude_Decimal")) ? 0 : reader.GetDecimal(reader.GetOrdinal("UHP_Longitude_Decimal")),
                        Latitude_Decimal = reader.IsDBNull(reader.GetOrdinal("UHP_Latitude_Decimal")) ? 0 : reader.GetDecimal(reader.GetOrdinal("UHP_Latitude_Decimal")),
                        Speed_Decimal = reader.IsDBNull(reader.GetOrdinal("UHP_Speed_Decimal")) ? 0 : reader.GetDecimal(reader.GetOrdinal("UHP_Speed_Decimal")),
                        HouseNumber = reader.IsDBNull(reader.GetOrdinal("House_Number")) ? 0 : reader.GetInt32(reader.GetOrdinal("House_Number"))
                    });
                }

                _logger.LogInformation("✅ Loaded {Count} SAVED planets from DATABASE for URD_ID {UrdId}", planets.Count, urdId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading saved planets from database for URD_ID: {UrdId}", urdId);
                ErrorMessage = $"Fout bij laden opgeslagen planeten (URD_ID={urdId}): {ex.Message}";
            }

            return planets;
        }

        /// <summary>
        /// Load house cusps from DATABASE (already calculated radix)
        /// </summary>
        private async Task<List<House>> LoadHousesFromDatabaseAsync(int urdId, int languageId)
        {
            var houses = new List<House>();

            try
            {
                var connStr = MCA_Shared.HELPERS.ConnectionHelper.GetHoroscopeConnectionString(_configuration, _logger);
                using var connection = new SqlConnection(connStr);
                await connection.OpenAsync();

                using var command = new SqlCommand("[HOR].[prc_HOR_RadixData]", connection);
                command.CommandType = System.Data.CommandType.StoredProcedure;
                command.Parameters.AddWithValue("@iMethod",    "GET_USER_RADIX");
                command.Parameters.AddWithValue("@URD_ID",     urdId);
                command.Parameters.AddWithValue("@LNG", languageId);

                using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    houses.Add(new House
                    {
                        HouseNumber = reader.GetInt32(reader.GetOrdinal("UHR_House_Number")),
                        Longitude = (double)(reader.IsDBNull(reader.GetOrdinal("UHR_Longitude_Decimal"))
                            ? 0 : reader.GetDecimal(reader.GetOrdinal("UHR_Longitude_Decimal"))),
                        FormattedPosition = reader.IsDBNull(reader.GetOrdinal("UHR_str_PlanetCoordinate"))
                            ? "" : reader.GetString(reader.GetOrdinal("UHR_str_PlanetCoordinate")),
                        SignSymbol = reader.IsDBNull(reader.GetOrdinal("ASI_Symbol"))
                            ? "" : reader.GetString(reader.GetOrdinal("ASI_Symbol")),
                        SignName = reader.IsDBNull(reader.GetOrdinal("ASI_Name"))
                            ? "" : reader.GetString(reader.GetOrdinal("ASI_Name"))
                    });
                }

                _logger.LogInformation("✅ Loaded {Count} houses from DATABASE for URD_ID {UrdId}", houses.Count, urdId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading houses from database for URD_ID: {UrdId}", urdId);
            }

            return houses;
        }

        /// <summary>
        /// Calculate which house a planet is in based on longitude
        /// </summary>
        public int CalculateHouseNumber(decimal planetLongitude)
        {
            if (Houses == null || Houses.Count == 0)
                return 0;

            // Normalize planet longitude to 0-360 range
            var normalizedLong = (double)planetLongitude;
            while (normalizedLong < 0) normalizedLong += 360;
            while (normalizedLong >= 360) normalizedLong -= 360;

            // Find which house the planet is in
            // A planet is in a house if its longitude is >= house cusp and < next house cusp
            for (int i = 0; i < Houses.Count; i++)
            {
                var currentHouseLong = Houses[i].Longitude;
                var nextHouseLong = i < Houses.Count - 1 
                    ? Houses[i + 1].Longitude 
                    : Houses[0].Longitude; // Wrap around to house 1

                // Handle wrap-around at 0°/360°
                if (nextHouseLong < currentHouseLong)
                {
                    // House spans across 0° (e.g., House 12: 330° to 30°)
                    if (normalizedLong >= currentHouseLong || normalizedLong < nextHouseLong)
                    {
                        return Houses[i].HouseNumber;
                    }
                }
                else
                {
                    // Normal case (no wrap)
                    if (normalizedLong >= currentHouseLong && normalizedLong < nextHouseLong)
                    {
                        return Houses[i].HouseNumber;
                    }
                }
            }

            // Fallback (should not happen)
            return 1;
        }

        /// <summary>
        /// AJAX handler: Delete saved planets from database
        /// </summary>
        public async Task<IActionResult> OnPostDeletePlanetsAsync([FromBody] DeletePlanetsRequest request)
        {
            try
            {
                _logger.LogWarning("🗑️ Delete request received: URD_ID={UrdId}", request.UrdId);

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

                // Delete planets from database using SP
                var connStr = MCA_Shared.HELPERS.ConnectionHelper.GetHoroscopeConnectionString(_configuration, _logger);
                using var connection = new SqlConnection(connStr);
                await connection.OpenAsync();

                using var command = new SqlCommand("[HOR].[prc_HOR_GetHoroscopePlanets]", connection);
                command.CommandType = System.Data.CommandType.StoredProcedure;

                command.Parameters.AddWithValue("@iMethod", "DELETE_PLANETSFROMDB");
                command.Parameters.AddWithValue("@URD_ID", request.UrdId);

                var rowsDeleted = await command.ExecuteNonQueryAsync();

                _logger.LogInformation("Deleted {Rows} planets for URD_ID: {UrdId}", rowsDeleted, request.UrdId);

                // ✅ Store message in TempData for persistence after reload
                TempData["SuccessMessage"] = $"{rowsDeleted} planeten verwijderd ✓";

                return new JsonResult(new
                {
                    success = true,
                    message = $"{rowsDeleted} planeten verwijderd ✓",
                    reload = true  // Signal to reload
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting planets for URD_ID: {UrdId}", request.UrdId);
                return new JsonResult(new { success = false, message = $"Fout: {ex.Message}" });
            }
        }


        /// <summary>
        /// Request model for delete planets
        /// </summary>
        public class DeletePlanetsRequest
        {
            public int UrdId { get; set; }
        }
    }
}
