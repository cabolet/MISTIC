// =============================================================================
// Created: 2025-01-30
// File: Aspects.cshtml.cs
// Location: /Pages/ASPECTS/Aspects.cshtml.cs
// Purpose: Page model for aspect display and management
//
// IMPORTANT: Aspect calculation requires default records in 
// [HOR].[TBL_HOR_UAT_USERASPECTTYPE] for each user!
// 
// The SP [HOR].[prc_HOR_GAD_GetAspectData] automatically creates default 
// aspect type settings if they don't exist for a user (auto-seed).
// No C# code needed - handled entirely in database layer.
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

namespace MCA_HOROSCOPE_CS.Pages.ASPECTS
{
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public class AspectsModel : PageModel
    {
        private readonly UserRadixDataService _userRadixDataService;
        private readonly MCA_Shared.Services.LcmService _lcmService;
        private readonly IConfiguration _configuration;
        private readonly ILogger<AspectsModel> _logger;

        public Dictionary<(int CardId, int LabelNumber), string> LcmLabels { get; set; } = new();
        public List<UserAspect> Aspects { get; set; } = new();
        public UserRadixData? RadixData { get; set; }       
        public List<UserRadixData> SavedRadixList { get; set; } = new();
        public bool AreAspectsSaved { get; set; }
        public string? ErrorMessage { get; set; }
        public string? SuccessMessage { get; set; }

        // ✅ NIEUW: Aspect Grid Data
        public AspectGridData AspectGrid { get; set; } = new();

        // ✅ NIEUW: Planeet Posities uit UHP tabel
        public List<MCA_HOROSCOPE_SC.Models.UserHoroscopePlanet> PlanetPositions { get; set; } = new();

        // ✅ NIEUW: Highlighted planets voor huidige gebruiker
        public int? HighlightBasePlanet { get; set; }
        public int? HighlightTargetPlanet { get; set; }

        public AspectsModel(
            UserRadixDataService userRadixDataService,
            MCA_Shared.Services.LcmService lcmService,
            IConfiguration configuration,
            ILogger<AspectsModel> logger)
        {
            _userRadixDataService = userRadixDataService;
            _lcmService = lcmService;
            _configuration = configuration;
            _logger = logger;
        }

        public string GetLabel(int cardId, int labelNumber)
            => MCA_Shared.Services.LcmService.GetLabel(LcmLabels, cardId, labelNumber);

        private int ResolveLanguageId()
            => MCA_Shared.Services.LcmService.ResolveLanguageId(HttpContext);

        /// <summary>
        /// Load aspects for selected radix
        /// </summary>
        public async Task OnGetAsync(int? urdId = null, int? basePlanet = null, int? targetPlanet = null)
        {
            try
            {
                int languageId = ResolveLanguageId();
                LcmLabels = await _lcmService.GetLabelsForFormAsync(1, 3, languageId);

                // Get current user
                var userName = User.Identity?.Name;
                if (string.IsNullOrEmpty(userName))
                {
                    ErrorMessage = "U moet ingelogd zijn om aspecten te bekijken.";
                    return;
                }

                // ✅ Check TempData for messages
                if (TempData["SuccessMessage"] != null)
                {
                    SuccessMessage = TempData["SuccessMessage"].ToString();
                }
                if (TempData["ErrorMessage"] != null)
                {
                    ErrorMessage = TempData["ErrorMessage"].ToString();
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

                UserRadixDataService.SetActiveUrdId(HttpContext, targetRadix.URD_ID, targetRadix.URD_HTY_Number);

                RadixData = targetRadix;

                // Auto-save: calculate and write aspects to DB (Full=1), then load for display
                await CalculateAndSaveAspectsAsync(RadixData.URD_ID, languageId);

                Aspects = await LoadAspectsFromDatabaseAsync(RadixData.URD_ID);
                AreAspectsSaved = Aspects.Any();

                if (Aspects.Any())
                {
                    PlanetPositions = await LoadPlanetPositionsAsync(RadixData.URD_ID);
                    var planetDefinitions = await LoadPlanetDefinitionsAsync();
                    AspectGrid = BuildAspectGrid(Aspects, planetDefinitions);
                    _logger.LogInformation("Aspect grid built with {Count} planets and {GridSize} cells",
                        AspectGrid.Planets.Count, AspectGrid.Grid.Count);
                }

                // ✅ Sla highlight parameters op voor de view
                HighlightBasePlanet = basePlanet;
                HighlightTargetPlanet = targetPlanet;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading aspects");
                ErrorMessage = $"Fout bij laden: {ex.Message}";
            }
        }

        /// <summary>
        /// Helper method to safely get column ordinal (returns -1 if column doesn't exist)
        /// </summary>
        private int GetOrdinalSafe(SqlDataReader reader, string columnName)
        {
            try
            {
                return reader.GetOrdinal(columnName);
            }
            catch (IndexOutOfRangeException)
            {
                return -1;
            }
        }

        /// <summary>
        /// Load aspects from database using stored procedure
        /// </summary>
        private async Task<List<UserAspect>> LoadAspectsFromDatabaseAsync(int urdId)
        {
            var aspects = new List<UserAspect>();

            try
            {
                var languageNumber = ResolveLanguageId();

                var connStr = MCA_Shared.HELPERS.ConnectionHelper.GetHoroscopeConnectionString(_configuration, _logger);
                using var connection = new SqlConnection(connStr);
                await connection.OpenAsync();

                // ✅ USE STORED PROCEDURE with @Full = 2 to get aspects with planet names
                using var command = new SqlCommand("[HOR].[prc_HOR_GAD_GetAspectData]", connection);
                command.CommandType = System.Data.CommandType.StoredProcedure;

                command.Parameters.AddWithValue("@iMethod", "PLANET_ASPECTS");
                command.Parameters.AddWithValue("@Full", 2);  // VIEW mode - returns data
                command.Parameters.AddWithValue("@URD_ID", urdId);
                command.Parameters.AddWithValue("@LNG", languageNumber);

                using var reader = await command.ExecuteReaderAsync();

                _logger.LogWarning("🔍 URD_ID={UrdId}, LNG={Lng}, HasRows={HasRows}", urdId, languageNumber, reader.HasRows);

                while (await reader.ReadAsync())
                {
                    var baseApn = reader.GetInt32(reader.GetOrdinal("UHA_Base_APN_Number"));
                    var targetApn = reader.GetInt32(reader.GetOrdinal("UHA_Target_APN_Number"));
                    var aspectSymbol = reader.IsDBNull(reader.GetOrdinal("UHA_AspectSymbol")) ? "" : reader.GetString(reader.GetOrdinal("UHA_AspectSymbol"));

                    // ✅ FILTER: Houses never form aspects with other houses (only objects with objects or house cusps)
                    if (baseApn >= 101 && targetApn >= 101)
                    {
                        continue;
                    }

                    // ✅ FILTER: Skip inherente aspecten (ASC-DESC oppositie, MC-IC oppositie)
                    if (IsInherentAspect(baseApn, targetApn, aspectSymbol))
                    {
                        _logger.LogDebug("Skipping inherent aspect: {Base} {Aspect} {Target}", baseApn, aspectSymbol, targetApn);
                        continue;
                    }

                    var baseName = reader.IsDBNull(reader.GetOrdinal("BasePlanetName")) ? "" : reader.GetString(reader.GetOrdinal("BasePlanetName"));
                    var targetName = reader.IsDBNull(reader.GetOrdinal("TargetPlanetName")) ? "" : reader.GetString(reader.GetOrdinal("TargetPlanetName"));

                    if (string.IsNullOrEmpty(baseName))
                    {
                        _logger.LogWarning("⚠️ BasePlanetName empty for APN {Apn}", baseApn);
                    }
                    if (string.IsNullOrEmpty(targetName))
                    {
                        _logger.LogWarning("⚠️ TargetPlanetName empty for APN {Apn}", targetApn);
                    }

                    // ✅ Get column ordinals safely
                    var baseHouseOrd = GetOrdinalSafe(reader, "UHA_BaseHouse_Number");
                    var targetHouseOrd = GetOrdinalSafe(reader, "UHA_TargetHouse_Number");
                    var baseCoordOrd = GetOrdinalSafe(reader, "UHA_BaseCoordinate");
                    var baseLongOrd = GetOrdinalSafe(reader, "UHA_BaseLongitude");
                    var targetCoordOrd = GetOrdinalSafe(reader, "UHA_TargetCoordinate");
                    var targetLongOrd = GetOrdinalSafe(reader, "UHA_TargetLongitude");
                    var realDistOrd = GetOrdinalSafe(reader, "UHA_RealDistance");
                    var orbDistOrd = GetOrdinalSafe(reader, "UHA_OrbDistance");

                    aspects.Add(new UserAspect
                    {
                        UHA_Base_ASI_Number = reader.GetInt32(reader.GetOrdinal("UHA_Base_ASI_Number")),
                        UHA_Target_ASI_Number = reader.GetInt32(reader.GetOrdinal("UHA_Target_ASI_Number")),
                        UHA_Base_APN_Number = baseApn,
                        UHA_Target_APN_Number = targetApn,
                        UHA_BaseSign = reader.IsDBNull(reader.GetOrdinal("UHA_BaseSign")) ? "" : reader.GetString(reader.GetOrdinal("UHA_BaseSign")),
                        UHA_TargetSign = reader.IsDBNull(reader.GetOrdinal("UHA_TargetSign")) ? "" : reader.GetString(reader.GetOrdinal("UHA_TargetSign")),
                        UHA_AspectSymbol = aspectSymbol,
                        UHA_AspectName = reader.IsDBNull(reader.GetOrdinal("UHA_AspectName")) ? "" : reader.GetString(reader.GetOrdinal("UHA_AspectName")),
                        UHA_BaseHouse_Number = baseHouseOrd >= 0 && !reader.IsDBNull(baseHouseOrd) ? reader.GetInt32(baseHouseOrd) : null,
                        UHA_TargetHouse_Number = targetHouseOrd >= 0 && !reader.IsDBNull(targetHouseOrd) ? reader.GetInt32(targetHouseOrd) : null,
                        UHA_BaseCoordinate = baseCoordOrd >= 0 && !reader.IsDBNull(baseCoordOrd) ? reader.GetString(baseCoordOrd) : "",
                        UHA_BaseLongitude = baseLongOrd >= 0 && !reader.IsDBNull(baseLongOrd) ? reader.GetDecimal(baseLongOrd) : null,
                        UHA_TargetCoordinate = targetCoordOrd >= 0 && !reader.IsDBNull(targetCoordOrd) ? reader.GetString(targetCoordOrd) : "",
                        UHA_TargetLongitude = targetLongOrd >= 0 && !reader.IsDBNull(targetLongOrd) ? reader.GetDecimal(targetLongOrd) : null,
                        UHA_RealDistance = realDistOrd >= 0 && !reader.IsDBNull(realDistOrd) ? reader.GetDecimal(realDistOrd) : null,
                        UHA_OrbDistance = orbDistOrd >= 0 && !reader.IsDBNull(orbDistOrd) ? reader.GetDecimal(orbDistOrd) : null,
                        UHA_IsValidAspect = 1,
                        BasePlanetName = baseName,
                        BasePlanetSymbol = reader.IsDBNull(reader.GetOrdinal("BasePlanetSymbol")) ? "" : reader.GetString(reader.GetOrdinal("BasePlanetSymbol")),
                        BasePlanetDirection = reader.IsDBNull(reader.GetOrdinal("BasePlanetDirection")) ? "D" : reader.GetString(reader.GetOrdinal("BasePlanetDirection")),
                        TargetPlanetName = targetName,
                        TargetPlanetSymbol = reader.IsDBNull(reader.GetOrdinal("TargetPlanetSymbol")) ? "" : reader.GetString(reader.GetOrdinal("TargetPlanetSymbol")),
                        TargetPlanetDirection = reader.IsDBNull(reader.GetOrdinal("TargetPlanetDirection")) ? "D" : reader.GetString(reader.GetOrdinal("TargetPlanetDirection"))
                    });
                }

                _logger.LogInformation("✅ Loaded {Count} aspects from database for URD_ID: {UrdId} using SP", aspects.Count, urdId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading aspects from database for URD_ID: {UrdId}", urdId);
            }

            return aspects;
        }

        /// <summary>
        /// Check if aspects are already saved in database using stored procedure
        /// </summary>
        private async Task<bool> CheckIfAspectsSavedAsync(int urdId)
        {
            try
            {
                var connStr = MCA_Shared.HELPERS.ConnectionHelper.GetHoroscopeConnectionString(_configuration, _logger);
                using var connection = new SqlConnection(connStr);
                await connection.OpenAsync();

                using var command = new SqlCommand("[HOR].[prc_HOR_GAD_GetAspectData]", connection);
                command.CommandType = System.Data.CommandType.StoredProcedure;

                command.Parameters.AddWithValue("@iMethod", "GET_SAVEDASPECTCOUNT");
                command.Parameters.AddWithValue("@URD_ID", urdId);

                var result = await command.ExecuteScalarAsync();
                var count = result != null ? Convert.ToInt32(result) : 0;
                return count > 0;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking if aspects are saved for URD_ID: {UrdId}", urdId);
                return false;
            }
        }

        /// <summary>
        /// Load planet definitions (taalgevoelig) voor matrix headers
        /// </summary>
        private async Task<List<(int Number, string Symbol, string Name, int Order)>> LoadPlanetDefinitionsAsync()
        {
            var definitions = new List<(int Number, string Symbol, string Name, int Order)>();

            try
            {
                var languageNumber = ResolveLanguageId();

                var connStr = MCA_Shared.HELPERS.ConnectionHelper.GetHoroscopeConnectionString(_configuration, _logger);
                using var connection = new SqlConnection(connStr);
                await connection.OpenAsync();

                using var command = new SqlCommand("[HOR].[prc_HOR_GetHoroscopePlanets]", connection);
                command.CommandType = System.Data.CommandType.StoredProcedure;

                command.Parameters.AddWithValue("@iMethod", "GET_PLANET_NAMES");
                command.Parameters.AddWithValue("@LNG", languageNumber);
                command.Parameters.AddWithValue("@iECHO", 0);

                using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    var number = reader.GetInt32(reader.GetOrdinal("APN_Number"));
                    definitions.Add((
                        Number: number,
                        Symbol: reader.IsDBNull(reader.GetOrdinal("APN_Symbol")) ? "" : reader.GetString(reader.GetOrdinal("APN_Symbol")),
                        Name: reader.IsDBNull(reader.GetOrdinal("APN_Name")) ? "" : reader.GetString(reader.GetOrdinal("APN_Name")),
                        Order: number
                    ));
                }

                _logger.LogInformation("✅ Loaded {Count} planet definitions using SP for language {Lang}", definitions.Count, languageNumber);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading planet definitions");
            }

            return definitions;
        }

        /// <summary>
        /// Load planet positions from database using stored procedure (including ASC/MC)
        /// </summary>
        private async Task<List<MCA_HOROSCOPE_SC.Models.UserHoroscopePlanet>> LoadPlanetPositionsAsync(int urdId)
        {
            var planets = new List<MCA_HOROSCOPE_SC.Models.UserHoroscopePlanet>();

            try
            {
                var languageNumber = ResolveLanguageId();

                var connStr = MCA_Shared.HELPERS.ConnectionHelper.GetHoroscopeConnectionString(_configuration, _logger);
                using var connection = new SqlConnection(connStr);
                await connection.OpenAsync();

                using var command = new SqlCommand("[HOR].[prc_HOR_CreateAspectMatrix]", connection);
                command.CommandType = System.Data.CommandType.StoredProcedure;

                command.Parameters.AddWithValue("@iMethod", "GET_PLANETNAME");
                command.Parameters.AddWithValue("@URD_ID", urdId);
                command.Parameters.AddWithValue("@LNG", languageNumber);
                command.Parameters.AddWithValue("@iEcho", 0);

                using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    planets.Add(new MCA_HOROSCOPE_SC.Models.UserHoroscopePlanet
                    {
                        UHP_APN_Number = reader.GetInt32(reader.GetOrdinal("UHP_APN_Number")),
                        PlanetSymbol = reader.IsDBNull(reader.GetOrdinal("APN_Symbol")) ? "" : reader.GetString(reader.GetOrdinal("APN_Symbol")),
                        PlanetName = reader.IsDBNull(reader.GetOrdinal("APN_Name")) ? "" : reader.GetString(reader.GetOrdinal("APN_Name")),
                        SignSymbol = reader.IsDBNull(reader.GetOrdinal("ASI_Symbol")) ? "" : reader.GetString(reader.GetOrdinal("ASI_Symbol")),
                        SignName = reader.IsDBNull(reader.GetOrdinal("ASI_Name")) ? "" : reader.GetString(reader.GetOrdinal("ASI_Name")),
                        UHP_str_PlanetCoordinate = reader.IsDBNull(reader.GetOrdinal("UHP_str_PlanetCoordinate")) ? "" : reader.GetString(reader.GetOrdinal("UHP_str_PlanetCoordinate")),
                        UHP_Direction = reader.IsDBNull(reader.GetOrdinal("UHP_Direction")) ? "" : reader.GetString(reader.GetOrdinal("UHP_Direction")),
                        UHP_Longitude_Decimal = reader.IsDBNull(reader.GetOrdinal("UHP_Longitude_Decimal")) ? 0 : reader.GetDecimal(reader.GetOrdinal("UHP_Longitude_Decimal"))
                    });
                }

                _logger.LogInformation("✅ Loaded {Count} planet positions using SP for URD_ID: {UrdId}", planets.Count, urdId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading planet positions for URD_ID: {UrdId}", urdId);
            }

            return planets;
        }

        /// <summary>
        /// Calculate and save aspects to database (Full=1)
        /// </summary>
        private async Task CalculateAndSaveAspectsAsync(int urdId, int? languageId)
        {
            try
            {
                var connStr = MCA_Shared.HELPERS.ConnectionHelper.GetHoroscopeConnectionString(_configuration, _logger);
                using var connection = new SqlConnection(connStr);
                await connection.OpenAsync();

                using var command = new SqlCommand("[HOR].[prc_HOR_GAD_GetAspectData]", connection);
                command.CommandType = System.Data.CommandType.StoredProcedure;
                command.CommandTimeout = 60;
                command.Parameters.AddWithValue("@iMethod", "PLANET_ASPECTS");
                command.Parameters.AddWithValue("@Full", 1);
                command.Parameters.AddWithValue("@URD_ID", urdId);
                command.Parameters.AddWithValue("@LNG", languageId);

                await command.ExecuteNonQueryAsync();
                _logger.LogInformation("✅ Aspects calculated and saved for URD_ID: {UrdId}", urdId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calculating/saving aspects for URD_ID: {UrdId}", urdId);
            }
        }

        /// <summary>
        /// AJAX handler: Delete saved aspects from database
        /// </summary>
        public async Task<IActionResult> OnPostDeleteAspectsAsync([FromBody] DeleteAspectsRequest request)
        {
            try
            {
                _logger.LogWarning("🗑️ Delete aspects request received: URD_ID={UrdId}", request.UrdId);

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

                // Delete aspecten uit database via SP
                var connStr = MCA_Shared.HELPERS.ConnectionHelper.GetHoroscopeConnectionString(_configuration, _logger);
                using var connection = new SqlConnection(connStr);
                await connection.OpenAsync();

                using var command = new SqlCommand("[HOR].[prc_HOR_GAD_GetAspectData]", connection);
                command.CommandType = System.Data.CommandType.StoredProcedure;

                command.Parameters.AddWithValue("@iMethod", "DELETE_ASPECTSFROMDB");
                command.Parameters.AddWithValue("@URD_ID", request.UrdId);

                var result = await command.ExecuteScalarAsync();
                var rowsDeleted = result != null ? Convert.ToInt32(result) : 0;

                _logger.LogInformation("Deleted {Rows} aspects for URD_ID: {UrdId}", rowsDeleted, request.UrdId);

                TempData["SuccessMessage"] = $"{rowsDeleted} aspecten verwijderd ✓";

                return new JsonResult(new
                {
                    success = true,
                    message = $"{rowsDeleted} aspecten verwijderd ✓",
                    reload = true
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting aspects for URD_ID: {UrdId}", request.UrdId);
                return new JsonResult(new { success = false, message = $"Fout: {ex.Message}" });
            }
        }

        /// <summary>
        /// Build Aspect Grid Data from aspect list
        /// </summary>
        private AspectGridData BuildAspectGrid(List<UserAspect> aspects, List<(int Number, string Symbol, string Name, int Order)> planetDefinitions)
        {
            var grid = new AspectGridData();

            // ✅ Bouw planet list uit database (taalgevoelig!)
            grid.Planets = planetDefinitions
                .Select(p => new GridPlanet
                {
                    PlanetNumber = p.Number,
                    Symbol = p.Symbol,
                    Name = p.Name,
                    DisplayOrder = p.Order
                })
                .OrderBy(p => p.DisplayOrder)
                .ToList();

            // ✅ Initialize grid dictionary met lege cellen
            foreach (var rowPlanet in grid.Planets)
            {
                foreach (var colPlanet in grid.Planets)
                {
                    var key = $"{rowPlanet.PlanetNumber}_{colPlanet.PlanetNumber}";

                    // Diagonaal (planet vs zichzelf) = zwart vakje
                    if (rowPlanet.PlanetNumber == colPlanet.PlanetNumber)
                    {
                        grid.Grid[key] = new AspectGridCell
                        {
                            RowPlanetNumber = rowPlanet.PlanetNumber,
                            ColPlanetNumber = colPlanet.PlanetNumber,
                            IsDiagonal = true,
                            CssClass = "diagonal"
                        };
                    }
                    else
                    {
                        // Lege cel (wordt later gevuld met aspect indien aanwezig)
                        grid.Grid[key] = new AspectGridCell
                        {
                            RowPlanetNumber = rowPlanet.PlanetNumber,
                            ColPlanetNumber = colPlanet.PlanetNumber,
                            IsDiagonal = false,
                            CssClass = "empty"
                        };
                    }
                }
            }

            // ✅ Vul grid met aspecten uit database
            foreach (var aspect in aspects.Where(a => a.UHA_IsValidAspect == 1))
            {
                var basePlanet = aspect.UHA_Base_APN_Number;
                var targetPlanet = aspect.UHA_Target_APN_Number;

                // Check beide richtingen (symmetrisch)
                var key1 = $"{basePlanet}_{targetPlanet}";
                var key2 = $"{targetPlanet}_{basePlanet}";

                foreach (var key in new[] { key1, key2 })
                {
                    if (grid.Grid.ContainsKey(key))
                    {
                        var cell = grid.Grid[key];
                        cell.AspectSymbol = aspect.UHA_AspectSymbol;
                        cell.AspectName = aspect.UHA_AspectName;
                        cell.OrbDistance = aspect.UHA_OrbDistance;
                        cell.IsValidAspect = true;
                        cell.CssClass = GetAspectCssClass(aspect.UHA_AspectSymbol);
                    }
                }
            }

            return grid;
        }

        /// <summary>
        /// Check if aspect is inherent (ASC-DESC oppositie, MC-IC oppositie)
        /// These are always 180° apart and don't need to be shown
        /// </summary>
        private bool IsInherentAspect(int baseApn, int targetApn, string aspectSymbol)
        {
            if (aspectSymbol != "☍") return false; // Alleen opposities zijn inherent

            // ASC (101) en MC (102) opposities naar elkaar zijn inherent
            if ((baseApn == 101 && targetApn == 102) || (baseApn == 102 && targetApn == 101))
            {
                return true;
            }

            return false;
        }

        /// <summary>
        /// Get CSS class for aspect symbol (voor kleurcodering)
        /// </summary>
        private string GetAspectCssClass(string? aspectSymbol)
        {
            return aspectSymbol switch
            {
                "☌" => "aspect-conjunction",      // Conjunctie - Geel
                "⚹" => "aspect-sextile",          // Sextiel - Blauw
                "□" => "aspect-square",           // Vierkant - Rood
                "△" => "aspect-trine",            // Trigoon - Groen
                "☍" => "aspect-opposition",       // Oppositie - Paars/Rood
                "⚺" => "aspect-semisextile",      // Semi-sextiel - Lichtblauw
                "⚼" => "aspect-quincunx",         // Quincunx - Grijs
                "∠" => "aspect-semisquare",       // Semi-vierkant - Oranje
                _ => "aspect-other"               // Minor aspect - Grijs
            };
        }
    }

    /// <summary>
    /// Request model for delete aspects
    /// </summary>
    public class DeleteAspectsRequest
    {
        public int UrdId { get; set; }
    }
}


