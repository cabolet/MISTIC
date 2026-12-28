using MCA_HOROSCOPE_CS.Models;        // UserRadixData
using MCA_HOROSCOPE_SC.Models;        // RadixRequest
using MCA_HOROSCOPE_CS.Services;      // UserRadixDataService
using Microsoft.AspNetCore.Http;      // Session
using Microsoft.AspNetCore.Mvc;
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
        private readonly RadixService _radixService;
        private readonly PlanetService _planetService;
        private readonly RadixLocationService _locationService;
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
        public string InitialProgJson { get; set; } = "null";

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
            RadixService radixService,
            PlanetService planetService,
            RadixLocationService locationService,
            MCA_Shared.Services.LcmService lcmService,
            IConfiguration configuration,
            ILogger<Chart_v5Model> logger)
        {
            _userRadixDataService = userRadixDataService;
            _radixService = radixService;
            _planetService = planetService;
            _locationService = locationService;
            _lcmService = lcmService;
            _configuration = configuration;
            _logger = logger;
        }

        public string GetLabel(int cardId, int labelNumber)
            => MCA_Shared.Services.LcmService.GetLabel(LcmLabels, cardId, labelNumber);

        private int ResolveLanguageId(int? lngQuery)
            => MCA_Shared.Services.LcmService.ResolveLanguageId(HttpContext, lngQuery);

        public async Task OnGetAsync(
            int? urdId = null,
            int? lng = null,
            int live = 0,
            decimal? lat = null,
            decimal? lon = null,
            DateTime? progDate = null,
            string? progTime = null,
            int? progUrdId = null,
            string? progTargetDate = null)
        {
            try
            {
                var languageNumber = ResolveLanguageId(lng);
                LcmLabels = await _lcmService.GetLabelsForFormAsync(1, 5001, languageNumber);

                if (live == 1 || progDate.HasValue)
                {
                    await LoadCalculatedChartAsync(languageNumber, lat, lon, progDate, progTime);
                    return;
                }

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
                int? effectiveUrdId = UserRadixDataService.ResolveActiveUrdId(HttpContext, urdId);
                if (effectiveUrdId.HasValue)
                {
                    targetRadix = await _userRadixDataService.GetRadixDataByIdAsync(effectiveUrdId.Value);
                    if (targetRadix == null || !MCA_Shared.HELPERS.SecurityHelper.CanAccessRadix(User, targetRadix.URD_User))
                    {
                        if (urdId.HasValue)
                        {
                            ErrorMessage = GetLabel(19, 3);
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
                    ErrorMessage = GetLabel(19, 4);
                    return;
                }

                RadixData = targetRadix;
                if (RadixData.URD_HTY_Number != 2)
                {
                    UserRadixDataService.SetActiveUrdId(HttpContext, targetRadix.URD_ID, targetRadix.URD_HTY_Number);
                }

                // ✅ Laad alle posities (planeten + huis-cuspen)
                var allPositions = await LoadAllPositionsAsync(RadixData.URD_ID, RadixData.URD_HTY_Number ?? 1);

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

                int? effectiveProgUrdId = RadixData.URD_HTY_Number == 2 ? null : progUrdId;
                if (RadixData.URD_HTY_Number != 2 && (!effectiveProgUrdId.HasValue || effectiveProgUrdId.Value <= 0) && RadixData.URD_ID > 0)
                {
                    var sessProgs = HttpContext.Session.GetString($"MCA_SelectedProgs_{RadixData.URD_ID}");
                    if (!string.IsNullOrWhiteSpace(sessProgs))
                    {
                        var firstId = sessProgs.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                            .Select(s => int.TryParse(s, out int id) ? id : 0)
                            .FirstOrDefault(id => id > 0);
                        if (firstId > 0)
                            effectiveProgUrdId = firstId;
                    }
                }

                if (effectiveProgUrdId.HasValue && effectiveProgUrdId.Value > 0)
                {
                    var snap = await BuildProgressionSnapshotAsync(effectiveProgUrdId.Value, progTargetDate, languageNumber);
                    if (snap != null)
                        InitialProgJson = JsonSerializer.Serialize(snap);
                }

                _logger.LogInformation("Chart data built: {Planets} planeten, {Cusps} cuspen",
                    planetDict.Count, cusps.Count);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading chart data");
                ErrorMessage = $"Fout bij laden chart: {ex.Message}";
            }
        }

        private async Task LoadCalculatedChartAsync(
            int languageNumber,
            decimal? lat,
            decimal? lon,
            DateTime? progDate = null,
            string? progTime = null)
        {
            DateTime utcDateTime;
            DateTime displayDate;
            if (progDate.HasValue)
            {
                TimeSpan parsedTime = TimeSpan.TryParse(progTime, out var ts) ? ts : new TimeSpan(12, 0, 0);
                utcDateTime = progDate.Value.Date.Add(parsedTime);
                displayDate = utcDateTime;
            }
            else
            {
                utcDateTime = DateTime.UtcNow;
                displayDate = DateTime.Now;
            }

            decimal useLat = lat ?? 52.0705m;
            decimal useLon = lon ?? 4.3007m;

            RadixData = new UserRadixData
            {
                URD_ID = 0,
                URD_Name = progDate.HasValue ? "PROGRESSION" : "MCA-HOROSCOPE",
                URD_BirthDay = displayDate,
                URD_BirthTime = displayDate.TimeOfDay,
                URD_BirthCity = "Local"
            };

            var radixData = await _radixService.CalculateRadixAsync(new RadixRequest
            {
                BirthDateTime = utcDateTime,
                CityName = "Local",
                HouseSystemType = 1,
                LanguageId = languageNumber,
                IsDST = false,
                LatitudeDecimal = useLat,
                LongitudeDecimal = useLon
            });

            var planets = await _planetService.GetPlanetsFullAsync(utcDateTime.Date, utcDateTime.TimeOfDay, languageNumber);

            var planetDict = new Dictionary<string, double[]>();
            foreach (var p in planets.Where(p => p.APN_Number <= 15))
            {
                if (AstroChartNames.TryGetValue(p.APN_Number, out var chartName))
                {
                    planetDict[chartName] = new[]
                    {
                        (double)p.Longitude_Decimal,
                        (double)p.Speed_Decimal
                    };
                }
            }

            var cusps = radixData.Houses
                .OrderBy(h => h.HouseNumber)
                .Select(h => h.Longitude)
                .ToList();

            if (cusps.Count == 0)
                cusps = Enumerable.Range(0, 12).Select(i => (double)(i * 30)).ToList();

            ChartDataJson = JsonSerializer.Serialize(new { planets = planetDict, cusps });
            PlanetNamesJson = await LoadPlanetNamesAsync(languageNumber);
            SignNamesJson = await LoadSignNamesAsync(languageNumber);
            PlanetSvgMapJson = await LoadPlanetSvgMapAsync(languageNumber);
            SignSvgMapJson = await LoadSignSvgMapAsync(languageNumber);
            SignIndexMapJson = await LoadSignIndexMapAsync();

            var aspectDefs = new Dictionary<string, object>
            {
                ["conjunction"] = new { degree = 0, orbit = 8, color = "#555555" },
                ["sextile"]     = new { degree = 60, orbit = 6, color = "#2980b9" },
                ["square"]      = new { degree = 90, orbit = 8, color = "#e74c3c" },
                ["trine"]       = new { degree = 120, orbit = 8, color = "#2980b9" },
                ["opposition"]  = new { degree = 180, orbit = 8, color = "#e74c3c" }
            };
            AspectsJson = JsonSerializer.Serialize(aspectDefs);

            var validAspects = new List<object>();
            var keys = planetDict.Keys.ToList();
            var rules = new (string key, double deg, double maxOrb)[]
            {
                ("conjunction", 0, 8),
                ("sextile", 60, 6),
                ("square", 90, 8),
                ("trine", 120, 8),
                ("opposition", 180, 8)
            };

            for (int i = 0; i < keys.Count; i++)
            {
                for (int j = i + 1; j < keys.Count; j++)
                {
                    double lon1 = planetDict[keys[i]][0];
                    double lon2 = planetDict[keys[j]][0];
                    double diff = Math.Abs(lon1 - lon2);
                    if (diff > 180.0) diff = 360.0 - diff;

                    foreach (var r in rules)
                    {
                        double orb = Math.Abs(diff - r.deg);
                        if (orb <= r.maxOrb)
                        {
                            validAspects.Add(new
                            {
                                p1 = keys[i],
                                p2 = keys[j],
                                aspect = r.key,
                                degree = r.deg,
                                orb = Math.Round(orb, 2)
                            });
                            break;
                        }
                    }
                }
            }

            ValidAspectsJson = JsonSerializer.Serialize(validAspects);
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

        private async Task<List<(int APN, decimal Longitude, decimal Speed)>> LoadAllPositionsAsync(int urdId, int htyNumber = 1)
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
                command.Parameters.AddWithValue("@HTY_Number", htyNumber);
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

        public async Task<IActionResult> OnGetTransitSnapshotAsync(
            int transitUrdId,
            string? targetDate = null,
            int? lng = null)
        {
            var languageNumber = ResolveLanguageId(lng);
            var tr = await _userRadixDataService.GetRadixDataByIdAsync(transitUrdId);
            if (tr == null) return NotFound();

            DateTime localDt = (!string.IsNullOrWhiteSpace(targetDate) && DateTime.TryParse(targetDate, out var parsed))
                ? parsed
                : tr.URD_BirthDay.Date.Add(tr.URD_BirthTime ?? new TimeSpan(12, 0, 0));

            var loc = new RadixLocationDto
            {
                BirthUrdId = tr.URD_ID,
                WccId = tr.URD_WCC_ID,
                LocationName = tr.URD_BirthCity ?? string.Empty,
                LatitudeDecimal = tr.URD_Latitude_Decimal ?? 0m,
                LongitudeDecimal = tr.URD_Longitude_Decimal ?? 0m,
                LongEw = tr.URD_Long_EW ?? "E",
                TimeZoneOffset = tr.URD_TimeZone ?? 0m,
                UseDst = true,
                DstOffset = tr.URD_DSTOffset ?? 1.00m
            };

            var tz = await _locationService.ResolveTimeZoneAndDstAsync(localDt, loc);
            DateTime exactUtc = tz.EffectiveDate.Date.Add(tz.GmtTime);

            var pList = await _planetService.GetPlanetsFullAsync(exactUtc.Date, exactUtc.TimeOfDay, languageNumber);
            var planetDict = new Dictionary<string, double[]>();
            foreach (var p in pList)
            {
                if (AstroChartNames.TryGetValue(p.APN_Number, out var key))
                    planetDict[key] = new[] { (double)p.Longitude_Decimal, (double)p.Speed_Decimal };
            }

            var rData = await _radixService.CalculateRadixAsync(new RadixRequest
            {
                BirthDateTime = exactUtc,
                CityName = loc.LocationName,
                HouseSystemType = tr.URD_HouseSystem ?? 1,
                LanguageId = languageNumber,
                IsDST = false,
                LatitudeDecimal = loc.LatitudeDecimal,
                LongitudeDecimal = loc.LongitudeDecimal
            });
            var cusps = (rData?.Houses != null && rData.Houses.Count >= 12)
                ? rData.Houses.OrderBy(h => h.HouseNumber).Select(h => h.Longitude).ToList()
                : new List<double>();

            return new JsonResult(new
            {
                transitUrdId,
                targetDate = localDt.ToString("yyyy-MM-ddTHH:mm:ss"),
                gmtTime = tz.GmtTime.ToString(@"hh\:mm\:ss"),
                timeZone = tz.TimeZoneOffset,
                isDst = tz.IsDst,
                planets = planetDict,
                cusps
            });
        }

        public async Task<IActionResult> OnGetProgressionSnapshotAsync(
            int progUrdId,
            string? targetDate = null,
            int? lng = null)
        {
            var languageNumber = ResolveLanguageId(lng);
            var snap = await BuildProgressionSnapshotAsync(progUrdId, targetDate, languageNumber);
            if (snap == null)
                return NotFound();

            return new JsonResult(snap);
        }

        private async Task<object?> BuildProgressionSnapshotAsync(
            int progUrdId,
            string? targetDate,
            int languageNumber)
        {
            var connStr = MCA_Shared.HELPERS.ConnectionHelper.GetHoroscopeConnectionString(_configuration, _logger);
            using var connection = new SqlConnection(connStr);
            await connection.OpenAsync();

            const string hdrSql = @"
                SELECT
                    p.URD_User,
                    p.URD_CalculateYear,
                    p.URD_BirthDay,
                    p.URD_GMT,
                    ISNULL(p.URD_GielesMethod, 0) AS GielesMethod,
                    ISNULL(p.URD_Latitude_Decimal,  b.URD_Latitude_Decimal)  AS LatDec,
                    ISNULL(p.URD_Longitude_Decimal, b.URD_Longitude_Decimal) AS LonDec,
                    ISNULL(p.URD_HouseSystem, ISNULL(b.URD_HouseSystem, 1)) AS HouseSys,
                    ISNULL(b.URD_BirthDay, p.URD_BirthDay) AS ParentBirthDay,
                    p.URD_Parent_URD_ID,
                    LTRIM(RTRIM(CONCAT(ISNULL(b.URD_Name, p.URD_Name), ' ', ISNULL(b.URD_MiddleName, p.URD_MiddleName), ' ', ISNULL(b.URD_LastName, p.URD_LastName)))) AS PersonName
                FROM [HOR].[tbl_HOR_URD_UserRadixData] p
                LEFT JOIN [HOR].[tbl_HOR_URD_UserRadixData] b ON b.URD_ID = p.URD_Parent_URD_ID
                WHERE p.URD_ID = @ProgUrdId;";

            string ownerUser = string.Empty;
            int calcYear = DateTime.Now.Year;
            DateTime progDate = DateTime.Today;
            TimeSpan progGmt = new(12, 0, 0);
            bool gieles = false;
            decimal latDec = 52.0705m;
            decimal lonDec = 4.3007m;
            int houseSys = 1;
            DateTime parentBirthDay = DateTime.Today;
            int? parentUrdId = null;
            string personName = string.Empty;

            using (var cmd = new SqlCommand(hdrSql, connection))
            {
                cmd.Parameters.AddWithValue("@ProgUrdId", progUrdId);
                using var rdr = await cmd.ExecuteReaderAsync();
                if (!await rdr.ReadAsync())
                    return null;

                ownerUser = rdr.IsDBNull(0) ? string.Empty : rdr.GetString(0);
                calcYear = rdr.IsDBNull(1) ? DateTime.Now.Year : rdr.GetInt32(1);
                progDate = rdr.GetDateTime(2);
                if (!rdr.IsDBNull(3)) progGmt = rdr.GetTimeSpan(3);
                gieles = !rdr.IsDBNull(4) && rdr.GetBoolean(4);
                if (!rdr.IsDBNull(5)) latDec = rdr.GetDecimal(5);
                if (!rdr.IsDBNull(6)) lonDec = rdr.GetDecimal(6);
                if (!rdr.IsDBNull(7)) houseSys = rdr.GetInt32(7);
                parentBirthDay = rdr.GetDateTime(8);
                parentUrdId = rdr.IsDBNull(9) ? null : rdr.GetInt32(9);
                personName = rdr.IsDBNull(10) ? string.Empty : rdr.GetString(10);
            }

            if (!MCA_Shared.HELPERS.SecurityHelper.CanAccessRadix(User, ownerUser))
                return null;

            int safeDay = Math.Min(parentBirthDay.Day, DateTime.DaysInMonth(calcYear, parentBirthDay.Month));
            DateTime birthdayStart = new(calcYear, parentBirthDay.Month, safeDay);

            DateTime? parsedTargetDate = null;
            if (!string.IsNullOrWhiteSpace(targetDate) &&
                DateTime.TryParseExact(
                    targetDate.Trim(),
                    new[] { "yyyy-MM-ddTHH:mm:ss", "yyyy-MM-dd" },
                    System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None,
                    out var parsedTarget))
            {
                parsedTargetDate = parsedTarget;
            }
            DateTime activeTargetDate = parsedTargetDate ?? birthdayStart;

            var (planetDict, cusps) = await LoadSingleProgPositionsAsync(
                progUrdId, progDate, progGmt, birthdayStart, calcYear, latDec, lonDec, houseSys, parsedTargetDate, languageNumber);

            object? companionObj = null;
            if (parentUrdId.HasValue)
            {
                const string compSql = @"
                    SELECT TOP 1 URD_ID, URD_BirthDay, URD_GMT, ISNULL(URD_GielesMethod, 0)
                    FROM [HOR].[tbl_HOR_URD_UserRadixData]
                    WHERE URD_Parent_URD_ID = @ParentId
                      AND URD_HTY_Number = 2
                      AND URD_CalculateYear = @CalcYear
                      AND ISNULL(URD_GielesMethod, 0) <> @IsGieles
                      AND URD_ID <> @ProgUrdId
                    ORDER BY URD_ID DESC;";
                int compId = 0;
                DateTime compDate = progDate;
                TimeSpan compGmt = progGmt;
                bool compGieles = !gieles;
                using (var compCmd = new SqlCommand(compSql, connection))
                {
                    compCmd.Parameters.AddWithValue("@ParentId", parentUrdId.Value);
                    compCmd.Parameters.AddWithValue("@CalcYear", calcYear);
                    compCmd.Parameters.AddWithValue("@IsGieles", gieles ? 1 : 0);
                    compCmd.Parameters.AddWithValue("@ProgUrdId", progUrdId);
                    using var compRdr = await compCmd.ExecuteReaderAsync();
                    if (await compRdr.ReadAsync())
                    {
                        compId = compRdr.GetInt32(0);
                        compDate = compRdr.GetDateTime(1);
                        if (!compRdr.IsDBNull(2)) compGmt = compRdr.GetTimeSpan(2);
                        compGieles = compRdr.GetBoolean(3);
                    }
                }
                if (compId > 0)
                {
                    var (compPlanets, compCusps) = await LoadSingleProgPositionsAsync(
                        compId, compDate, compGmt, birthdayStart, calcYear, latDec, lonDec, houseSys, parsedTargetDate, languageNumber);
                    companionObj = new
                    {
                        progUrdId = compId,
                        gielesMethod = compGieles,
                        planets = compPlanets,
                        cusps = compCusps
                    };
                }
            }

            return new
            {
                progUrdId,
                personName,
                calculateYear = calcYear,
                gielesMethod = gieles,
                defaultDate = birthdayStart.ToString("yyyy-MM-ddTHH:mm:ss"),
                targetDate = activeTargetDate.ToString("yyyy-MM-ddTHH:mm:ss"),
                displayDate = activeTargetDate.TimeOfDay == TimeSpan.Zero
                    ? activeTargetDate.ToString("dd-MM-yyyy")
                    : activeTargetDate.ToString("dd-MM-yyyy HH:mm"),
                planets = planetDict,
                cusps,
                companion = companionObj
            };
        }

        private async Task<(Dictionary<string, double[]> Planets, List<double> Cusps)> LoadSingleProgPositionsAsync(
            int urdId,
            DateTime progDate,
            TimeSpan progGmt,
            DateTime birthdayStart,
            int calcYear,
            decimal latDec,
            decimal lonDec,
            int houseSys,
            DateTime? parsedTargetDate,
            int languageNumber)
        {
            var planetDict = new Dictionary<string, double[]>();
            var cusps = new List<double>();

            if (parsedTargetDate.HasValue)
            {
                double daysInYear = DateTime.IsLeapYear(calcYear) ? 366.0 : 365.0;
                double daysOffset = (parsedTargetDate.Value - birthdayStart).TotalDays;
                DateTime targetEphemerisUtc = progDate.Date.Add(progGmt).AddDays(daysOffset / daysInYear);

                var radixCalc = await _radixService.CalculateRadixAsync(new RadixRequest
                {
                    BirthDateTime = targetEphemerisUtc,
                    CityName = "Progression",
                    HouseSystemType = houseSys,
                    LanguageId = languageNumber,
                    IsDST = false,
                    LatitudeDecimal = latDec,
                    LongitudeDecimal = lonDec
                });

                var planets = await _planetService.GetPlanetsFullAsync(
                    targetEphemerisUtc.Date,
                    targetEphemerisUtc.TimeOfDay,
                    languageNumber);

                foreach (var p in planets.Where(p => p.APN_Number <= 15))
                {
                    if (AstroChartNames.TryGetValue(p.APN_Number, out var chartName))
                    {
                        planetDict[chartName] = new[]
                        {
                            (double)p.Longitude_Decimal,
                            (double)p.Speed_Decimal
                        };
                    }
                }

                cusps = radixCalc.Houses
                    .OrderBy(h => h.HouseNumber)
                    .Select(h => h.Longitude)
                    .ToList();
            }
            else
            {
                var allPositions = await LoadAllPositionsAsync(urdId, 2);
                foreach (var pos in allPositions.Where(p => p.APN <= 15))
                {
                    if (AstroChartNames.TryGetValue(pos.APN, out var chartName))
                    {
                        planetDict[chartName] = new[]
                        {
                            (double)pos.Longitude,
                            (double)pos.Speed
                        };
                    }
                }

                cusps = allPositions
                    .Where(p => p.APN >= 101 && p.APN <= 112)
                    .OrderBy(p => p.APN)
                    .Select(p => (double)p.Longitude)
                    .ToList();
            }

            if (cusps.Count == 0)
                cusps = Enumerable.Range(0, 12).Select(i => (double)(i * 30)).ToList();

            return (planetDict, cusps);
        }
    }
}

