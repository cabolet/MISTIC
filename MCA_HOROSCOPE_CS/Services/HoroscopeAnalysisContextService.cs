using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;
using MCA_HOROSCOPE_CS.Models;
using MCA_Shared.HELPERS;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace MCA_HOROSCOPE_CS.Services
{
    public sealed class HoroscopePlanetFact
    {
        public int PlanetNumber { get; init; }
        public string PlanetName { get; init; } = string.Empty;
        public int SignNumber { get; init; }
        public string SignName { get; init; } = string.Empty;
        public string Coordinate { get; init; } = string.Empty;
        public string Direction { get; init; } = "D";
        public int HouseNumber { get; init; }
        public string DignityName { get; init; } = string.Empty;
        public int? StrengthScore { get; init; }
        public string Keywords { get; init; } = string.Empty;
        public string InterpretationSummary { get; init; } = string.Empty;
    }

    public sealed class HoroscopeHouseFact
    {
        public int HouseNumber { get; init; }
        public string HouseLabel { get; init; } = string.Empty;
        public int SignNumber { get; init; }
        public string SignName { get; init; } = string.Empty;
        public string Coordinate { get; init; } = string.Empty;
        public int? RulerPlanetNumber { get; init; }
        public string RulerPlanetName { get; init; } = string.Empty;
        public int? RulerPlacedInHouse { get; init; }
    }

    public sealed class HoroscopeAspectFact
    {
        public int BasePlanetNumber { get; init; }
        public string BasePlanetName { get; init; } = string.Empty;
        public int TargetPlanetNumber { get; init; }
        public string TargetPlanetName { get; init; } = string.Empty;
        public string AspectSymbol { get; init; } = string.Empty;
        public string AspectName { get; init; } = string.Empty;
        public double OrbDistance { get; init; }
    }

    public sealed class ChartAnalyseVersionItem
    {
        public int CarId { get; init; }
        public int Version { get; init; }
        public int LngNumber { get; init; }
        public int HsyNumber { get; init; }
        public int HtyNumber { get; init; }
        public string Model { get; init; } = string.Empty;
        public string CustomQuestion { get; init; } = string.Empty;
        public long DurationMs { get; init; }
        public DateTime Created { get; init; }
    }

    public sealed class ChartAnalyseResultItem
    {
        public int CarId { get; init; }
        public int Version { get; init; }
        public int LngNumber { get; init; }
        public int HsyNumber { get; init; }
        public int HtyNumber { get; init; }
        public string Model { get; init; } = string.Empty;
        public string CustomQuestion { get; init; } = string.Empty;
        public long DurationMs { get; init; }
        public string AnalysisText { get; init; } = string.Empty;
        public DateTime Created { get; init; }
    }

    public sealed class HoroscopeFactSheet
    {
        public int UrdId { get; init; }
        public int LanguageId { get; init; }
        public string PersonName { get; init; } = string.Empty;
        public string BirthDateText { get; init; } = string.Empty;
        public string BirthTimeText { get; init; } = string.Empty;
        public string BirthCity { get; init; } = string.Empty;
        public string HouseSystemName { get; init; } = string.Empty;
        public bool IsDayChart { get; init; }
        public string AscendantSign { get; init; } = string.Empty;
        public string ChartRulerName { get; init; } = string.Empty;
        public string ChartRulerPlacement { get; init; } = string.Empty;
        public List<string> InterceptedSigns { get; init; } = new();
        public List<HoroscopePlanetFact> Planets { get; init; } = new();
        public List<HoroscopeHouseFact> Houses { get; init; } = new();
        public List<HoroscopeAspectFact> KeyAspects { get; init; } = new();
        public string PromptText { get; set; } = string.Empty;
    }

    /// <summary>
    /// Deterministically gathers all astrological facts (sect, houses, rulers, dignities,
    /// intercepted signs, key aspects and AST table interpretations) from MCA_HOROSCOPE_CS
    /// so the LLM synthesizes strictly from verified calculations without guessing.
    /// </summary>
    public class HoroscopeAnalysisContextService
    {
        private readonly UserRadixDataService _userRadixDataService;
        private readonly IConfiguration _configuration;
        private readonly ILogger<HoroscopeAnalysisContextService> _logger;

        public HoroscopeAnalysisContextService(
            UserRadixDataService userRadixDataService,
            IConfiguration configuration,
            ILogger<HoroscopeAnalysisContextService> logger)
        {
            _userRadixDataService = userRadixDataService;
            _configuration = configuration;
            _logger = logger;
        }

        public async Task<HoroscopeFactSheet?> BuildFactSheetAsync(int urdId, int languageId, int htyNumber = 1)
        {
            var radix = await _userRadixDataService.GetRadixDataByIdAsync(urdId);
            if (radix == null)
                return null;

            var connStr = ConnectionHelper.GetHoroscopeConnectionString(_configuration, _logger);
            await using var conn = new SqlConnection(connStr);
            await conn.OpenAsync();

            var rulersBySign = await LoadSignRulersAsync(conn);
            var signNamesByNum = await LoadSignNamesAsync(conn, languageId);
            var planetSignInfo = await LoadPlanetSignInterpretationsAsync(conn, languageId);
            var (rawPlanets, rawHouses) = await LoadPlanetsAndHousesAsync(conn, urdId, languageId, htyNumber);
            var validAspects = await LoadValidAspectsAsync(conn, urdId, languageId);

            // 1. Build enriched planet list
            var planetFacts = new List<HoroscopePlanetFact>();
            foreach (var p in rawPlanets)
            {
                planetSignInfo.TryGetValue((p.PlanetNumber, p.SignNumber), out var astInfo);
                planetFacts.Add(new HoroscopePlanetFact
                {
                    PlanetNumber = p.PlanetNumber,
                    PlanetName = p.PlanetName,
                    SignNumber = p.SignNumber,
                    SignName = p.SignName,
                    Coordinate = p.Coordinate,
                    Direction = p.Direction,
                    HouseNumber = p.HouseNumber,
                    DignityName = astInfo?.DignityName ?? string.Empty,
                    StrengthScore = astInfo?.StrengthScore,
                    Keywords = astInfo?.Keywords ?? string.Empty,
                    InterpretationSummary = astInfo?.Description ?? string.Empty
                });
            }

            // 2. Build enriched house list with traditional rulers (Morin / Gieles)
            var planetByNumber = planetFacts.ToDictionary(x => x.PlanetNumber);
            var houseFacts = new List<HoroscopeHouseFact>();
            foreach (var h in rawHouses)
            {
                int houseNr = h.PlanetNumber - 100;
                int? rulerNum = rulersBySign.TryGetValue(h.SignNumber, out var rNum) ? rNum : null;
                HoroscopePlanetFact? rulerFact = rulerNum.HasValue && planetByNumber.TryGetValue(rulerNum.Value, out var rf) ? rf : null;

                houseFacts.Add(new HoroscopeHouseFact
                {
                    HouseNumber = houseNr,
                    HouseLabel = h.PlanetName,
                    SignNumber = h.SignNumber,
                    SignName = h.SignName,
                    Coordinate = h.Coordinate,
                    RulerPlanetNumber = rulerNum,
                    RulerPlanetName = rulerFact?.PlanetName ?? string.Empty,
                    RulerPlacedInHouse = rulerFact?.HouseNumber
                });
            }

            // 3. Determine Sect (Day vs Night chart): Sun in houses 7..12 = Day, 1..6 = Night
            var sun = planetFacts.FirstOrDefault(p => p.PlanetNumber == 1);
            bool isDayChart = sun != null && sun.HouseNumber >= 7 && sun.HouseNumber <= 12;

            // 4. Ascendant & Chart Ruler (Heer van Huis 1)
            var house1 = houseFacts.FirstOrDefault(h => h.HouseNumber == 1);
            string ascSign = house1?.SignName ?? string.Empty;
            string chartRulerName = house1?.RulerPlanetName ?? string.Empty;
            string chartRulerPlacement = string.Empty;
            if (house1?.RulerPlanetNumber is int crNum && planetByNumber.TryGetValue(crNum, out var crFact))
            {
                var dig = string.IsNullOrEmpty(crFact.DignityName) ? string.Empty : $" [{crFact.DignityName}]";
                chartRulerPlacement = $"{crFact.PlanetName} in {crFact.SignName} ({crFact.Coordinate}), Huis {crFact.HouseNumber}{dig}";
            }

            // 5. Intercepted signs (signs 1..12 with no house cusp falling inside them)
            var cuspSigns = houseFacts.Select(h => h.SignNumber).ToHashSet();
            var intercepted = new List<string>();
            for (int s = 1; s <= 12; s++)
            {
                if (!cuspSigns.Contains(s) && signNamesByNum.TryGetValue(s, out var sName))
                {
                    intercepted.Add(sName);
                }
            }

            var personName = string.Join(" ",
                new[] { radix.URD_Name, radix.URD_MiddleName, radix.URD_LastName }
                    .Where(x => !string.IsNullOrWhiteSpace(x)));

            var factSheet = new HoroscopeFactSheet
            {
                UrdId = urdId,
                LanguageId = languageId,
                PersonName = string.IsNullOrWhiteSpace(personName) ? $"Radix #{urdId}" : personName,
                BirthDateText = radix.URD_BirthDay.ToString("dd-MM-yyyy", CultureInfo.InvariantCulture),
                BirthTimeText = radix.URD_BirthTime?.ToString(@"hh\:mm") ?? "-",
                BirthCity = radix.URD_BirthCity ?? "-",
                HouseSystemName = radix.URD_HouseSystem == 1 ? "Koch" : "Placidus",
                IsDayChart = isDayChart,
                AscendantSign = ascSign,
                ChartRulerName = chartRulerName,
                ChartRulerPlacement = chartRulerPlacement,
                InterceptedSigns = intercepted,
                Planets = planetFacts,
                Houses = houseFacts,
                KeyAspects = validAspects
            };

            factSheet.PromptText = FormatFactSheetPrompt(factSheet);
            return factSheet;
        }

        private static string FormatFactSheetPrompt(HoroscopeFactSheet f)
        {
            var sb = new StringBuilder();
            string outputLang = f.LanguageId switch
            {
                2 => "Nederlands (Dutch)",
                3 => "Français (French)",
                4 => "Deutsch (German)",
                _ => "English"
            };

            sb.AppendLine($"OUTPUT_LANGUAGE: {outputLang}");
            sb.AppendLine(f.LanguageId == 2
                ? "Maak een diepgaande klassieke horoscoopduiding (Ptolemaeus, Morin de Villefranche, Ram, Gieles) uitsluitend op basis van onderstaande geverifieerde feiten in het Nederlands. Verander GEEN enkel teken, huis, waardigheid of heerser."
                : $"Write an in-depth classical horoscope analysis (Ptolemy, Morin de Villefranche, Ram, Gieles) strictly based on the verified facts below, written entirely in {outputLang}. Do NOT alter any sign, house, dignity, or ruler.");
            sb.AppendLine();

            sb.AppendLine("=== BASISFEITEN (HARD VERIFIED) ===");
            sb.AppendLine($"Naam: {f.PersonName} | Geboren: {f.BirthDateText} {f.BirthTimeText} | Plaats: {f.BirthCity} | Huizensysteem: {f.HouseSystemName}");
            sb.AppendLine($"Secte / Horoscooptype: {(f.IsDayChart ? "Daghoroscoop (Zon boven horizon, Huis 7-12)" : "Nachthoroscoop (Zon onder horizon, Huis 1-6)")}");
            sb.AppendLine($"Ascendant: {f.AscendantSign}");
            if (!string.IsNullOrEmpty(f.ChartRulerPlacement))
                sb.AppendLine($"Horoscoopheerser (Heer van 1): {f.ChartRulerPlacement}");
            sb.AppendLine($"Ingesloten / onderschepte tekens: {(f.InterceptedSigns.Count > 0 ? string.Join(", ", f.InterceptedSigns) : "Geen")}");
            sb.AppendLine();

            sb.AppendLine("=== HUIZEN & HUISHEERSERS (MORIN / GIELES) ===");
            foreach (var h in f.Houses)
            {
                var rulerInfo = !string.IsNullOrEmpty(h.RulerPlanetName) && h.RulerPlacedInHouse.HasValue
                    ? $" -> Heer: {h.RulerPlanetName} in Huis {h.RulerPlacedInHouse}"
                    : string.Empty;
                sb.AppendLine($"Huis {h.HouseNumber} ({h.HouseLabel}): {h.Coordinate} {h.SignName}{rulerInfo}");
            }
            sb.AppendLine();

            sb.AppendLine("=== PLANETEN, WAARDIGHEDEN & INTERPRETATIE-ANKERS ===");
            foreach (var p in f.Planets)
            {
                var dig = string.IsNullOrEmpty(p.DignityName) ? string.Empty : $" | Waardigheid: {p.DignityName}";
                var retro = p.Direction == "R" ? " (Retrograde)" : string.Empty;
                sb.AppendLine($"- {p.PlanetName}: {p.Coordinate} {p.SignName}{retro}, Huis {p.HouseNumber}{dig}");
                if (!string.IsNullOrEmpty(p.Keywords))
                    sb.AppendLine($"  Sleutelwoorden (AST): {p.Keywords}");
                if (!string.IsNullOrEmpty(p.InterpretationSummary))
                {
                    var shortDesc = p.InterpretationSummary.Length > 260
                        ? p.InterpretationSummary[..260] + "..."
                        : p.InterpretationSummary;
                    sb.AppendLine($"  Kernbetekenis (AST): {shortDesc}");
                }
            }
            sb.AppendLine();

            sb.AppendLine("=== GELDIGE ASPECTEN (GESORTEERD OP NAUWSTE ORB) ===");
            foreach (var a in f.KeyAspects.Take(25))
            {
                sb.AppendLine($"- {a.BasePlanetName} {a.AspectName} ({a.AspectSymbol}) {a.TargetPlanetName} | Orb: {a.OrbDistance.ToString("0.00", CultureInfo.InvariantCulture)}°");
            }

            return sb.ToString();
        }

        private static async Task<Dictionary<int, int>> LoadSignRulersAsync(SqlConnection conn)
        {
            var dict = new Dictionary<int, int>();
            const string sql = @"
                SELECT PSR_SGN_Number, PSR_PLN_Number
                FROM [AST].[tbl_AST_PSR_PlanetSignRuler]
                WHERE PSR_Active = 1 AND PSR_DeleteStatus = 0
                ORDER BY PSR_RulershipType ASC;";

            await using var cmd = new SqlCommand(sql, conn);
            await using var rdr = await cmd.ExecuteReaderAsync();
            while (await rdr.ReadAsync())
            {
                int sign = rdr.GetInt32(0);
                int planet = rdr.GetInt32(1);
                if (!dict.ContainsKey(sign))
                    dict[sign] = planet;
            }
            return dict;
        }

        private static async Task<Dictionary<int, string>> LoadSignNamesAsync(SqlConnection conn, int languageId)
        {
            var dict = new Dictionary<int, string>();
            const string sql = @"
                SELECT ASI_Number, ASI_Name
                FROM [HOR].[tbl_HOR_ASI_Astro_Sign]
                WHERE ASI_LNG_ID = @LNG;";

            await using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@LNG", languageId);
            try
            {
                await using var rdr = await cmd.ExecuteReaderAsync();
                while (await rdr.ReadAsync())
                {
                    dict[rdr.GetInt32(0)] = rdr.GetString(1).Trim();
                }
            }
            catch
            {
                // Fallback if table name differs; sign names are already resolved from GET_SAVED_PLANETS
            }
            return dict;
        }

        private sealed record AstPlanetSignInfo(string DignityName, int? StrengthScore, string Keywords, string Description);

        private static async Task<Dictionary<(int Planet, int Sign), AstPlanetSignInfo>> LoadPlanetSignInterpretationsAsync(SqlConnection conn, int languageId)
        {
            var dict = new Dictionary<(int, int), AstPlanetSignInfo>();
            const string sql = @"
                SELECT
                    isc.ISC_PLN_Number,
                    isc.ISC_SGN_Number,
                    ISNULL(dig.DIG_Name, N'') AS DignityName,
                    isc.ISC_StrengthScore,
                    ISNULL(ipl.IPL_Keywords, N'') AS Keywords,
                    ISNULL(ipl.IPL_Description, N'') AS DescriptionText
                FROM [AST].[tbl_AST_ISC_InterpretationPlanetSign_Core] isc
                LEFT JOIN [AST].[tbl_AST_DIG_Dignity] dig
                    ON dig.DIG_Number = isc.ISC_DIG_Number
                   AND dig.DIG_LNG_Number = @LNG
                LEFT JOIN [AST].[tbl_AST_IPL_InterpretationPlanetSign_Language] ipl
                    ON ipl.IPL_Number = isc.ISC_Number
                   AND ipl.IPL_LNG_Number = @LNG
                WHERE isc.ISC_Active = 1 AND isc.ISC_DeleteStatus = 0
                  AND isc.ISC_LNG_Number = @LNG;";

            await using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@LNG", languageId);
            await using var rdr = await cmd.ExecuteReaderAsync();
            while (await rdr.ReadAsync())
            {
                int pln = rdr.GetInt32(0);
                int sgn = rdr.GetInt32(1);
                string dig = rdr.GetString(2).Trim();
                int? score = rdr.IsDBNull(3) ? null : rdr.GetInt32(3);
                string kw = rdr.GetString(4).Trim();
                string desc = rdr.GetString(5).Trim();
                dict[(pln, sgn)] = new AstPlanetSignInfo(dig, score, kw, desc);
            }
            return dict;
        }

        private sealed record RawPlanetHouseRow(int PlanetNumber, int SignNumber, string PlanetName, string SignName, string Coordinate, string Direction, int HouseNumber);

        private static async Task<(List<RawPlanetHouseRow> Planets, List<RawPlanetHouseRow> Houses)> LoadPlanetsAndHousesAsync(SqlConnection conn, int urdId, int languageId, int htyNumber = 1)
        {
            var planets = new List<RawPlanetHouseRow>();
            var houses = new List<RawPlanetHouseRow>();

            await using var cmd = new SqlCommand("[HOR].[prc_HOR_GetHoroscopePlanets]", conn)
            {
                CommandType = CommandType.StoredProcedure
            };
            cmd.Parameters.AddWithValue("@iMethod", "GET_SAVED_PLANETS");
            cmd.Parameters.AddWithValue("@URD_ID", urdId);
            cmd.Parameters.AddWithValue("@HTY_Number", htyNumber);
            cmd.Parameters.AddWithValue("@LNG", languageId);
            cmd.Parameters.AddWithValue("@iECHO", 0);

            await using var rdr = await cmd.ExecuteReaderAsync();
            int apnOrd = rdr.GetOrdinal("UHP_APN_Number");
            int asiOrd = rdr.GetOrdinal("UHP_ASI_Number");
            int pNameOrd = rdr.GetOrdinal("APN_Name");
            int sNameOrd = rdr.GetOrdinal("ASI_Name");
            int coordOrd = rdr.GetOrdinal("UHP_str_PlanetCoordinate");
            int dirOrd = rdr.GetOrdinal("UHP_Direction");
            int houseOrd = rdr.GetOrdinal("House_Number");

            while (await rdr.ReadAsync())
            {
                int apn = rdr.GetInt32(apnOrd);
                var row = new RawPlanetHouseRow(
                    apn,
                    rdr.GetInt32(asiOrd),
                    rdr.IsDBNull(pNameOrd) ? "" : rdr.GetString(pNameOrd).Trim(),
                    rdr.IsDBNull(sNameOrd) ? "" : rdr.GetString(sNameOrd).Trim(),
                    rdr.IsDBNull(coordOrd) ? "" : rdr.GetString(coordOrd).Trim(),
                    rdr.IsDBNull(dirOrd) ? "D" : rdr.GetString(dirOrd).Trim(),
                    rdr.IsDBNull(houseOrd) ? 0 : rdr.GetInt32(houseOrd));

                if (apn >= 101 && apn <= 112)
                    houses.Add(row);
                else if (apn >= 1 && apn <= 15)
                    planets.Add(row);
            }

            return (planets.OrderBy(p => p.PlanetNumber).ToList(), houses.OrderBy(h => h.PlanetNumber).ToList());
        }

        private static async Task<List<HoroscopeAspectFact>> LoadValidAspectsAsync(SqlConnection conn, int urdId, int languageId)
        {
            var list = new List<HoroscopeAspectFact>();

            await using var cmd = new SqlCommand("[HOR].[prc_HOR_GAD_GetAspectData]", conn)
            {
                CommandType = CommandType.StoredProcedure
            };
            cmd.Parameters.AddWithValue("@iMethod", "PLANET_ASPECTS");
            cmd.Parameters.AddWithValue("@Full", 2);
            cmd.Parameters.AddWithValue("@URD_ID", urdId);
            cmd.Parameters.AddWithValue("@LNG", languageId);

            await using var rdr = await cmd.ExecuteReaderAsync();
            int baseOrd = rdr.GetOrdinal("UHA_Base_APN_Number");
            int baseNameOrd = rdr.GetOrdinal("BasePlanetName");
            int targetOrd = rdr.GetOrdinal("UHA_Target_APN_Number");
            int targetNameOrd = rdr.GetOrdinal("TargetPlanetName");
            int symOrd = rdr.GetOrdinal("UHA_AspectSymbol");
            int nameOrd = rdr.GetOrdinal("UHA_AspectName");
            int orbOrd = rdr.GetOrdinal("UHA_OrbDistance");

            while (await rdr.ReadAsync())
            {
                int bApn = rdr.GetInt32(baseOrd);
                int tApn = rdr.GetInt32(targetOrd);
                // Filter out house-to-house noise and keep planet-to-planet / planet-to-angle aspects
                if (bApn > 15 && tApn > 15) continue;

                list.Add(new HoroscopeAspectFact
                {
                    BasePlanetNumber = bApn,
                    BasePlanetName = rdr.IsDBNull(baseNameOrd) ? "" : rdr.GetString(baseNameOrd).Trim(),
                    TargetPlanetNumber = tApn,
                    TargetPlanetName = rdr.IsDBNull(targetNameOrd) ? "" : rdr.GetString(targetNameOrd).Trim(),
                    AspectSymbol = rdr.IsDBNull(symOrd) ? "" : rdr.GetString(symOrd).Trim(),
                    AspectName = rdr.IsDBNull(nameOrd) ? "" : rdr.GetString(nameOrd).Trim(),
                    OrbDistance = rdr.IsDBNull(orbOrd) ? 0.0 : Convert.ToDouble(rdr.GetDecimal(orbOrd))
                });
            }

            return list.OrderBy(a => a.OrbDistance).ToList();
        }

        public async Task<int> ResolveGudIdAsync(string userName, string? accountIdClaim)
        {
            if (int.TryParse(accountIdClaim, out int parsedId) && parsedId > 0)
                return parsedId;

            try
            {
                var sharedConnStr = ConnectionHelper.GetConnectionString(_configuration, "SHARED", _logger);
                await using var conn = new SqlConnection(sharedConnStr);
                await conn.OpenAsync();
                const string sql = "SELECT TOP 1 GUD_ID FROM [SHA].[tbl_SHA_GUD_GlobalUserDB] WHERE GUD_UserID = @UserName;";
                await using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@UserName", userName);
                var obj = await cmd.ExecuteScalarAsync();
                if (obj != null && obj != DBNull.Value)
                    return Convert.ToInt32(obj);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not resolve GUD_ID for {User}", userName);
            }

            return 0;
        }

        public async Task<(int CarId, int Version)> SaveAnalysisResultAsync(
            int gudId,
            int urdId,
            int lngNumber,
            int hsyNumber,
            int htyNumber,
            string model,
            string? customQuestion,
            long durationMs,
            string analysisText)
        {
            var xmlDoc = new XDocument(
                new XElement("ChartAnalysis",
                    new XAttribute("urdId", urdId),
                    new XAttribute("lng", lngNumber),
                    new XAttribute("hsy", hsyNumber),
                    new XAttribute("hty", htyNumber),
                    new XAttribute("model", model ?? string.Empty),
                    new XAttribute("durationMs", durationMs),
                    new XAttribute("createdUtc", DateTime.UtcNow.ToString("O")),
                    new XElement("Question", customQuestion ?? string.Empty),
                    new XElement("Content", analysisText ?? string.Empty)
                )
            );

            var connStr = ConnectionHelper.GetHoroscopeConnectionString(_configuration, _logger);
            await using var conn = new SqlConnection(connStr);
            await conn.OpenAsync();

            await using var cmd = new SqlCommand("[HOR].[prc_HOR_CAR_ChartAnalyseResults]", conn)
            {
                CommandType = CommandType.StoredProcedure
            };
            cmd.Parameters.AddWithValue("@iMethod", "SAVE_ANALYSIS");
            cmd.Parameters.AddWithValue("@CAR_GUD_ID", gudId);
            cmd.Parameters.AddWithValue("@CAR_URD_ID", urdId);
            cmd.Parameters.AddWithValue("@CAR_LNG_Number", lngNumber);
            cmd.Parameters.AddWithValue("@CAR_HSY_Number", hsyNumber);
            cmd.Parameters.AddWithValue("@CAR_HTY_Number", htyNumber);
            cmd.Parameters.AddWithValue("@CAR_Model", model ?? string.Empty);
            cmd.Parameters.AddWithValue("@CAR_CustomQuestion", (object?)customQuestion ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@CAR_DurationMs", durationMs);
            cmd.Parameters.Add("@CAR_Analysis_XML", SqlDbType.Xml).Value = xmlDoc.ToString(SaveOptions.DisableFormatting);

            await using var rdr = await cmd.ExecuteReaderAsync();
            if (await rdr.ReadAsync())
            {
                return (rdr.GetInt32(0), rdr.GetInt32(1));
            }
            return (0, 0);
        }

        public async Task<List<ChartAnalyseVersionItem>> GetSavedVersionsAsync(int gudId, int urdId)
        {
            var list = new List<ChartAnalyseVersionItem>();
            if (gudId <= 0 || urdId <= 0) return list;

            var connStr = ConnectionHelper.GetHoroscopeConnectionString(_configuration, _logger);
            await using var conn = new SqlConnection(connStr);
            await conn.OpenAsync();

            await using var cmd = new SqlCommand("[HOR].[prc_HOR_CAR_ChartAnalyseResults]", conn)
            {
                CommandType = CommandType.StoredProcedure
            };
            cmd.Parameters.AddWithValue("@iMethod", "GET_VERSIONS");
            cmd.Parameters.AddWithValue("@CAR_GUD_ID", gudId);
            cmd.Parameters.AddWithValue("@CAR_URD_ID", urdId);

            await using var rdr = await cmd.ExecuteReaderAsync();
            while (await rdr.ReadAsync())
            {
                list.Add(new ChartAnalyseVersionItem
                {
                    CarId = rdr.GetInt32(0),
                    LngNumber = rdr.GetInt32(3),
                    HsyNumber = rdr.GetInt32(4),
                    HtyNumber = rdr.GetInt32(5),
                    Version = rdr.GetInt32(6),
                    Model = rdr.GetString(7),
                    CustomQuestion = rdr.GetString(8),
                    DurationMs = rdr.GetInt64(9),
                    Created = rdr.GetDateTime(10)
                });
            }
            return list;
        }

        public async Task<ChartAnalyseResultItem?> GetLatestAnalysisAsync(int gudId, int urdId, int lngNumber, int? hsyNumber = null, int? htyNumber = null)
        {
            if (gudId <= 0 || urdId <= 0) return null;

            var connStr = ConnectionHelper.GetHoroscopeConnectionString(_configuration, _logger);
            await using var conn = new SqlConnection(connStr);
            await conn.OpenAsync();

            await using var cmd = new SqlCommand("[HOR].[prc_HOR_CAR_ChartAnalyseResults]", conn)
            {
                CommandType = CommandType.StoredProcedure
            };
            cmd.Parameters.AddWithValue("@iMethod", "GET_LATEST");
            cmd.Parameters.AddWithValue("@CAR_GUD_ID", gudId);
            cmd.Parameters.AddWithValue("@CAR_URD_ID", urdId);
            cmd.Parameters.AddWithValue("@CAR_LNG_Number", lngNumber);
            cmd.Parameters.AddWithValue("@CAR_HSY_Number", (object?)hsyNumber ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@CAR_HTY_Number", (object?)htyNumber ?? DBNull.Value);

            return await ReadSingleAnalysisAsync(cmd);
        }

        public async Task<ChartAnalyseResultItem?> GetAnalysisByIdAsync(int carId, int gudId)
        {
            if (carId <= 0 || gudId <= 0) return null;

            var connStr = ConnectionHelper.GetHoroscopeConnectionString(_configuration, _logger);
            await using var conn = new SqlConnection(connStr);
            await conn.OpenAsync();

            await using var cmd = new SqlCommand("[HOR].[prc_HOR_CAR_ChartAnalyseResults]", conn)
            {
                CommandType = CommandType.StoredProcedure
            };
            cmd.Parameters.AddWithValue("@iMethod", "GET_BY_ID");
            cmd.Parameters.AddWithValue("@CAR_ID", carId);
            cmd.Parameters.AddWithValue("@CAR_GUD_ID", gudId);

            return await ReadSingleAnalysisAsync(cmd);
        }

        private static async Task<ChartAnalyseResultItem?> ReadSingleAnalysisAsync(SqlCommand cmd)
        {
            await using var rdr = await cmd.ExecuteReaderAsync();
            if (!await rdr.ReadAsync()) return null;

            string rawXml = rdr.IsDBNull(10) ? string.Empty : rdr.GetString(10);
            string text = rawXml;
            try
            {
                if (!string.IsNullOrWhiteSpace(rawXml))
                {
                    var doc = XDocument.Parse(rawXml);
                    text = doc.Root?.Element("Content")?.Value ?? rawXml;
                }
            }
            catch
            {
                // Keep rawXml if parsing fails
            }

            return new ChartAnalyseResultItem
            {
                CarId = rdr.GetInt32(0),
                LngNumber = rdr.GetInt32(3),
                HsyNumber = rdr.GetInt32(4),
                HtyNumber = rdr.GetInt32(5),
                Version = rdr.GetInt32(6),
                Model = rdr.GetString(7),
                CustomQuestion = rdr.GetString(8),
                DurationMs = rdr.GetInt64(9),
                AnalysisText = text,
                Created = rdr.GetDateTime(11)
            };
        }
    }
}
