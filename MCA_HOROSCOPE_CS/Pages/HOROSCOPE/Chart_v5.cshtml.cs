using MCA_HOROSCOPE_CS.Models;        // UserRadixData
using MCA_HOROSCOPE_CS.Services;      // UserRadixDataService
using Microsoft.AspNetCore.Http;      // Session
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace MCA_HOROSCOPE_CS.Pages.HOROSCOPE
{
    [Microsoft.AspNetCore.Mvc.ResponseCache(Duration = 0, Location = Microsoft.AspNetCore.Mvc.ResponseCacheLocation.None, NoStore = true)]
    public class Chart_v5Model : PageModel
    {
        private readonly UserRadixDataService _userRadixDataService;
        private readonly MCA_Shared.Services.LcmService _lcmService;
        private readonly IConfiguration _configuration;
        private readonly ILogger<Chart_v5Model> _logger;

        public Dictionary<(int CardId, int LabelNumber), string> LcmLabels { get; set; } = new();
        public UserRadixData? RadixData { get; set; }
        public List<UserRadixData> SavedRadixList { get; set; } = new();
        public string? ErrorMessage { get; set; }
        public string ChartDataJson { get; set; } = "{}";
        public string PlanetNamesJson { get; set; } = "{}";
        public string SignNamesJson { get; set; } = "[]";
        public string AspectsJson { get; set; } = "{}";
        public string ValidAspectsJson { get; set; } = "[]";
        public string PlanetSvgMapJson { get; set; } = "{}";   // AstroChart key → SVG XML
        public string SignSvgMapJson { get; set; } = "{}";     // sign index 0-11 → SVG XML
        public string SignIndexMapJson { get; set; } = "{}";   // English sign name → 0-based index (for AstroChart)

        // ✅ APN Number → AstroChart naam mapping
        private static readonly Dictionary<int, string> AstroChartNames = new()
        {
            {  1, "Sun"     }, {  2, "Moon"    }, {  3, "Mercury" },
            {  4, "Venus"   }, {  5, "Mars"    }, {  6, "Jupiter" },
            {  7, "Saturn"  }, {  8, "Uranus"  }, {  9, "Neptune" },
            { 10, "Pluto"   }, { 11, "NNode"   }, { 12, "Chiron"  },
            {                   14, "SNode"   }, { 15, "Fortune" }  // ✅ Custom versie
        };

        public Chart_v5Model(
            UserRadixDataService userRadixDataService,
            MCA_Shared.Services.LcmService lcmService,
            IConfiguration configuration,
            ILogger<Chart_v5Model> logger)
        {
            _userRadixDataService = userRadixDataService;
            _lcmService = lcmService;
            _configuration = configuration;
            _logger = logger;
        }

        public string GetLabel(int cardId, int labelNumber)
            => MCA_Shared.Services.LcmService.GetLabel(LcmLabels, cardId, labelNumber);

        private int ResolveLanguageId(int? lngQuery)
            => MCA_Shared.Services.LcmService.ResolveLanguageId(HttpContext, lngQuery);

        public async Task OnGetAsync(int? urdId = null, int? lng = null)
        {
            try
            {
                var languageNumber = ResolveLanguageId(lng);
                LcmLabels = await _lcmService.GetLabelsForFormAsync(1, 5001, languageNumber);

                var userName = User.Identity?.Name;
                if (string.IsNullOrEmpty(userName))
                {
                    ErrorMessage = GetLabel(19, 2);
                    return;
                }

                _logger.LogWarning("=== Chart_v5 OnGetAsync: lng={Lng}, session={Session}, resolved={Resolved} ===",
                    lng, HttpContext.Session.GetInt32("LanguageNumber"), languageNumber);

                SavedRadixList = await _userRadixDataService.GetAllUserRadixDataAsync(userName);

                UserRadixData? targetRadix = null;
                if (urdId.HasValue)
                {
                    targetRadix = await _userRadixDataService.GetRadixDataByIdAsync(urdId.Value);
                    if (targetRadix == null || !MCA_Shared.HELPERS.SecurityHelper.CanAccessRadix(User, targetRadix.URD_User))
                    {
                        ErrorMessage = GetLabel(19, 3);
                        return;
                    }
                }
                else
                {
                    targetRadix = await _userRadixDataService.GetLatestUserRadixDataAsync(userName);
                }

                if (targetRadix == null)
                {
                    ErrorMessage = GetLabel(19, 4);
                    return;
                }

                RadixData = targetRadix;

                // ✅ Laad alle posities (planeten + huis-cuspen)
                var allPositions = await LoadAllPositionsAsync(RadixData.URD_ID);

                // ✅ Splits planeten (APN 1-15) en huis-cuspen (APN 101-112)
                // ✅ In OnGetAsync - gebruik Speed als tweede element
                var planetDict = new Dictionary<string, double[]>();
                foreach (var pos in allPositions.Where(p => p.APN <= 15))
                {
                    if (AstroChartNames.TryGetValue(pos.APN, out var chartName))
                        planetDict[chartName] = new double[]
                        {
                            (double)pos.Longitude,
                            (double)pos.Speed   // ✅ negatief = retrograde (AstroChart: planets[name][1] < 0)
                        };
                }

                // ✅ Nieuw - tuple namen
                var cusps = allPositions
                    .Where(p => p.APN >= 101 && p.APN <= 112)
                    .OrderBy(p => p.APN)
                    .Select(p => (double)p.Longitude)
                    .ToList();

                // ✅ Fallback: geen cuspen → gelijke huizen
                if (cusps.Count == 0)
                    cusps = Enumerable.Range(0, 12).Select(i => (double)(i * 30)).ToList();

                ChartDataJson = JsonSerializer.Serialize(new { planets = planetDict, cusps });

                PlanetNamesJson  = await LoadPlanetNamesAsync(languageNumber);
                SignNamesJson    = await LoadSignNamesAsync(languageNumber);
                PlanetSvgMapJson  = await LoadPlanetSvgMapAsync(languageNumber);
                SignSvgMapJson    = await LoadSignSvgMapAsync(languageNumber);
                SignIndexMapJson  = await LoadSignIndexMapAsync();
                AspectsJson     = await LoadAspectsAsync(RadixData.URD_ID);
                ValidAspectsJson = await LoadValidAspectsFromDbAsync(RadixData.URD_ID);

                _logger.LogInformation("Chart data built: {Planets} planeten, {Cusps} cuspen",
                    planetDict.Count, cusps.Count);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading chart data");
                ErrorMessage = $"Fout bij laden chart: {ex.Message}";
            }
        }

        // Aspect name → AstroChart key (lowercase, no hyphens/spaces)
        private static string ToAspectKey(string name) =>
            name.ToLowerInvariant().Replace("-", "").Replace(" ", "");

        // Aspect name → display color
        private static readonly Dictionary<string, string> AspectColors =
            new(StringComparer.OrdinalIgnoreCase)
            {
                ["Conjunction"]    = "#555555",
                ["Sextile"]        = "#2980b9",
                ["Square"]         = "#e74c3c",
                ["Trine"]          = "#2980b9",
                ["Opposition"]     = "#e74c3c",
                ["Semi-Sextile"]   = "#888888",
                ["Quincunx"]       = "#f39c12",
                ["Semi-Square"]    = "#f39c12",
                ["Sesquiquadrate"] = "#f39c12"
            };

        private async Task<string> LoadValidAspectsFromDbAsync(int urdId)
        {
            var list = new List<object>();
            var uatMap = new Dictionary<int, (string key, double degree)>
            {
                [1] = ("conjunction", 0),
                [2] = ("sextile", 60),
                [3] = ("square", 90),
                [4] = ("trine", 120),
                [5] = ("opposition", 180),
                [6] = ("semisextile", 30),
                [7] = ("quincunx", 150),
                [8] = ("semisquare", 45),
                [9] = ("sesquiquadrate", 135)
            };

            try
            {
                var connStr = MCA_Shared.HELPERS.ConnectionHelper.GetHoroscopeConnectionString(_configuration, _logger);
                using var connection = new SqlConnection(connStr);
                await connection.OpenAsync();

                const string sql = @"
                    SELECT
                        UHA_Base_APN_Number,
                        UHA_Target_APN_Number,
                        UHA_UAT_Number,
                        UHA_OrbDistance
                    FROM [HOR].[tbl_HOR_UHA_UserHoroscopeAspects]
                    WHERE UHA_URD_ID = @URD_ID
                      AND UHA_IsValidAspect = 1
                      AND UHA_Base_APN_Number <= 15
                      AND (UHA_Target_APN_Number <= 15 OR (UHA_Target_APN_Number >= 101 AND UHA_Target_APN_Number <= 112))";

                using var command = new SqlCommand(sql, connection);
                command.Parameters.AddWithValue("@URD_ID", urdId);

                static string? ResolveAspectObjectKey(int apn)
                {
                    if (AstroChartNames.TryGetValue(apn, out var pKey)) return pKey;
                    if (apn >= 101 && apn <= 112) return $"H{apn - 100}";
                    return null;
                }

                using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    int apn1 = reader.GetInt32(0);
                    int apn2 = reader.GetInt32(1);
                    int uat  = reader.GetInt32(2);
                    double orb = reader.IsDBNull(3) ? 0.0 : Convert.ToDouble(reader.GetDecimal(3));

                    var p1 = ResolveAspectObjectKey(apn1);
                    var p2 = ResolveAspectObjectKey(apn2);
                    if (p1 != null && p2 != null && uatMap.TryGetValue(uat, out var aspInfo))
                    {
                        list.Add(new
                        {
                            p1,
                            p2,
                            aspect = aspInfo.key,
                            degree = aspInfo.degree,
                            orb
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading valid aspects from tbl_HOR_UHA_UserHoroscopeAspects for URD_ID: {UrdId}", urdId);
            }

            return JsonSerializer.Serialize(list);
        }

        private async Task<string> LoadAspectsAsync(int urdId)
        {
            // Builds the astrology.ASPECTS object keyed by lowercase aspect name
            var result = new Dictionary<string, object>();
            try
            {
                var languageNumber = HttpContext.Session.GetInt32("LanguageNumber") ?? 2;
                var connStr = MCA_Shared.HELPERS.ConnectionHelper.GetHoroscopeConnectionString(_configuration, _logger);
                using var connection = new SqlConnection(connStr);
                await connection.OpenAsync();

                using var command = new SqlCommand("[HOR].[prc_HOR_GAD_GetAspectData]", connection);
                command.CommandType = System.Data.CommandType.StoredProcedure;
                command.Parameters.AddWithValue("@iMethod", "GET_USER_ASPECTS");
                command.Parameters.AddWithValue("@URD_ID", urdId);
                command.Parameters.AddWithValue("@LNG",    languageNumber);

                using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    var name  = reader.GetString(reader.GetOrdinal("UAT_Name"));
                    var angle = (double)reader.GetDecimal(reader.GetOrdinal("UAT_Angle"));
                    var orb   = (double)reader.GetDecimal(reader.GetOrdinal("UAT_Orbdefault"));
                    var color = AspectColors.TryGetValue(name, out var c) ? c : "#888888";

                    result[ToAspectKey(name)] = new { degree = angle, orbit = orb, color };
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading aspects for URD_ID: {UrdId}", urdId);
            }
            return JsonSerializer.Serialize(result);
        }

        private async Task<string> LoadPlanetNamesAsync(int languageNumber)
        {
            // Maps APN number → AstroChart name → localized name
            var result = new Dictionary<string, string>();
            try
            {
                var connStr = MCA_Shared.HELPERS.ConnectionHelper.GetHoroscopeConnectionString(_configuration, _logger);
                using var connection = new SqlConnection(connStr);
                await connection.OpenAsync();

                using var command = new SqlCommand("[HOR].[prc_HOR_GetHoroscopePlanets]", connection);
                command.CommandType = System.Data.CommandType.StoredProcedure;
                command.Parameters.AddWithValue("@iMethod", "GET_SVG_PLANET_LIST");
                command.Parameters.AddWithValue("@LNG", languageNumber);

                using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    var apn = reader.GetInt32(reader.GetOrdinal("PLI_Number"));
                    var name = reader.IsDBNull(reader.GetOrdinal("PLN_Name"))
                        ? string.Empty
                        : reader.GetString(reader.GetOrdinal("PLN_Name"));

                    if (!string.IsNullOrEmpty(name) && AstroChartNames.TryGetValue(apn, out var chartKey))
                        result[chartKey] = name;
                }
                _logger.LogWarning("=== LoadPlanetNamesAsync: lng={Lng}, {Count} names: {Names} ===",
                    languageNumber, result.Count, string.Join(", ", result.Select(kv => $"{kv.Key}={kv.Value}")));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading planet names");
            }
            return JsonSerializer.Serialize(result);
        }

        // ✅ Tuple met Speed in plaats van Direction
        private async Task<string> LoadSignNamesAsync(int languageNumber)
        {
            var names = new List<string>();
            try
            {
                var connStr = MCA_Shared.HELPERS.ConnectionHelper.GetHoroscopeConnectionString(_configuration, _logger);
                using var connection = new SqlConnection(connStr);
                await connection.OpenAsync();

                using var command = new SqlCommand("[HOR].[prc_HOR_GetHoroscopePlanets]", connection);
                command.CommandType = System.Data.CommandType.StoredProcedure;
                command.Parameters.AddWithValue("@iMethod", "GET_SVG_HOUSE_LIST");
                command.Parameters.AddWithValue("@LNG",     languageNumber);

                using var reader = await command.ExecuteReaderAsync();

                // Log the actual column names returned by the SP
                var cols = Enumerable.Range(0, reader.FieldCount)
                                     .Select(i => $"{i}:{reader.GetName(i)}")
                                     .ToList();
                _logger.LogWarning("=== LoadSignNamesAsync: lng={Lng}, columns=[{Cols}] ===",
                    languageNumber, string.Join(", ", cols));

                // Try known column names in order of preference
                string? nameCol = null;
                foreach (var candidate in new[] { "ASI_Name", "PLN_Name", "SignName", "Name" })
                {
                    try { reader.GetOrdinal(candidate); nameCol = candidate; break; }
                    catch { /* not found */ }
                }

                // Fallback: use the last string column
                if (nameCol == null)
                {
                    for (int i = reader.FieldCount - 1; i >= 0; i--)
                    {
                        if (reader.GetFieldType(i) == typeof(string))
                        {
                            nameCol = reader.GetName(i);
                            break;
                        }
                    }
                }

                _logger.LogWarning("=== LoadSignNamesAsync: using column '{Col}' ===", nameCol ?? "(none)");

                while (await reader.ReadAsync())
                {
                    var name = nameCol != null && !reader.IsDBNull(reader.GetOrdinal(nameCol))
                        ? reader.GetString(reader.GetOrdinal(nameCol)).Trim()
                        : string.Empty;
                    names.Add(name);
                }

                _logger.LogWarning("=== LoadSignNamesAsync: {Count} sign names: [{Names}] ===",
                    names.Count, string.Join(", ", names));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading sign names");
            }
            return JsonSerializer.Serialize(names);
        }

        private async Task<string> LoadSignIndexMapAsync()
        {
            // Always LNG=1 (English) — AstroChart internally passes English sign names to getSymbol()
            var result = new Dictionary<string, int>();
            try
            {
                var connStr = MCA_Shared.HELPERS.ConnectionHelper.GetHoroscopeConnectionString(_configuration, _logger);
                using var connection = new SqlConnection(connStr);
                await connection.OpenAsync();

                using var command = new SqlCommand("[HOR].[prc_HOR_GetHoroscopePlanets]", connection);
                command.CommandType = System.Data.CommandType.StoredProcedure;
                command.Parameters.AddWithValue("@iMethod", "GET_SVG_HOUSE_LIST");
                command.Parameters.AddWithValue("@LNG", 1);  // English — must match AstroChart internal keys

                using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    var num  = reader.GetInt32(reader.GetOrdinal("ASI_Number"));
                    var name = reader.IsDBNull(reader.GetOrdinal("ASI_Name"))
                        ? string.Empty
                        : reader.GetString(reader.GetOrdinal("ASI_Name")).Trim();

                    if (!string.IsNullOrEmpty(name))
                        result[name] = num - 1;   // 0-based
                }
                _logger.LogWarning("=== LoadSignIndexMapAsync: {Count} entries: [{Map}] ===",
                    result.Count, string.Join(", ", result.Select(kv => $"{kv.Key}={kv.Value}")));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading sign index map");
            }
            return JsonSerializer.Serialize(result);
        }

        private async Task<string> LoadPlanetSvgMapAsync(int languageNumber)
        {
            // AstroChart key (e.g. "Sun") → SVG XML string
            var result = new Dictionary<string, string>();
            try
            {
                var connStr = MCA_Shared.HELPERS.ConnectionHelper.GetHoroscopeConnectionString(_configuration, _logger);
                using var connection = new SqlConnection(connStr);
                await connection.OpenAsync();

                using var command = new SqlCommand("[HOR].[prc_HOR_GetHoroscopePlanets]", connection);
                command.CommandType = System.Data.CommandType.StoredProcedure;
                command.Parameters.AddWithValue("@iMethod", "GET_SVG_PLANET_LIST");
                command.Parameters.AddWithValue("@LNG", languageNumber);

                using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    var pli = reader.GetInt32(reader.GetOrdinal("PLI_Number"));
                    var svg = reader.IsDBNull(reader.GetOrdinal("PLI_SVG_XML"))
                        ? string.Empty
                        : reader.GetString(reader.GetOrdinal("PLI_SVG_XML"));

                    if (!string.IsNullOrEmpty(svg) && AstroChartNames.TryGetValue(pli, out var key))
                        result[key] = svg;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading planet SVG map");
            }
            return JsonSerializer.Serialize(result);
        }

        private async Task<string> LoadSignSvgMapAsync(int languageNumber)
        {
            // sign index 0-11 → SVG XML string (ASI_Number 1-12, shift by -1 for 0-based index)
            var result = new Dictionary<string, string>();
            try
            {
                var connStr = MCA_Shared.HELPERS.ConnectionHelper.GetHoroscopeConnectionString(_configuration, _logger);
                using var connection = new SqlConnection(connStr);
                await connection.OpenAsync();

                using var command = new SqlCommand("[HOR].[prc_HOR_GetHoroscopePlanets]", connection);
                command.CommandType = System.Data.CommandType.StoredProcedure;
                command.Parameters.AddWithValue("@iMethod", "GET_SVG_HOUSE_LIST");
                command.Parameters.AddWithValue("@LNG", languageNumber);

                using var reader = await command.ExecuteReaderAsync();

                // Log actual columns to diagnose missing sign SVGs
                var cols = Enumerable.Range(0, reader.FieldCount).Select(i => reader.GetName(i)).ToList();
                _logger.LogWarning("=== LoadSignSvgMapAsync: columns=[{Cols}] ===", string.Join(", ", cols));

                while (await reader.ReadAsync())
                {
                    var num = reader.GetInt32(reader.GetOrdinal("ASI_Number"));
                    var svg = reader.IsDBNull(reader.GetOrdinal("HLI_SVG_XML"))
                        ? string.Empty
                        : reader.GetString(reader.GetOrdinal("HLI_SVG_XML"));

                    if (!string.IsNullOrEmpty(svg))
                        result[(num - 1).ToString()] = svg;   // 0-based key
                }
                _logger.LogWarning("=== LoadSignSvgMapAsync: {Count} sign SVGs loaded ===", result.Count);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading sign SVG map");
            }
            return JsonSerializer.Serialize(result);
        }

        private async Task<List<(int APN, decimal Longitude, decimal Speed)>> LoadAllPositionsAsync(int urdId)
        {
            var result = new List<(int APN, decimal Longitude, decimal Speed)>();
            try
            {
                var languageNumber = HttpContext.Session.GetInt32("LanguageNumber") ?? 2;
                var connStr = MCA_Shared.HELPERS.ConnectionHelper.GetHoroscopeConnectionString(_configuration, _logger);
                using var connection = new SqlConnection(connStr);
                await connection.OpenAsync();

                using var command = new SqlCommand("[HOR].[prc_HOR_GetHoroscopePlanets]", connection);
                command.CommandType = System.Data.CommandType.StoredProcedure;
                command.Parameters.AddWithValue("@iMethod", "PLANETS_CHART_v4");
                command.Parameters.AddWithValue("@URD_ID", urdId);
                command.Parameters.AddWithValue("@LNG", languageNumber);
                command.Parameters.AddWithValue("@iEcho", 0);

                using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    var apn = reader.GetInt32(reader.GetOrdinal("UHP_APN_Number"));
                    var lon = reader.IsDBNull(reader.GetOrdinal("UHP_Longitude_Decimal")) ? 0 :
                              reader.GetDecimal(reader.GetOrdinal("UHP_Longitude_Decimal"));
                    var spd = reader.IsDBNull(reader.GetOrdinal("UHP_Speed_Decimal")) ? 1 :
                              reader.GetDecimal(reader.GetOrdinal("UHP_Speed_Decimal"));
                    _logger.LogWarning(">>> CHART POS: APN={APN}, Lon={Lon}, Spd={Spd}", apn, lon, spd);
                    result.Add((APN: apn, Longitude: lon, Speed: spd));
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading positions for URD_ID: {UrdId}", urdId);
            }
            return result;
        }
    }
}

