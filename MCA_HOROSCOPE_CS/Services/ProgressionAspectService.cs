// =============================================================================
// Version     : 01.01.001
// File        : ProgressionAspectService.cs
// Location    : /Services/ProgressionAspectService.cs
// Description : Calculates, persists (HOR.tbl_HOR_UPA_UserProgressionAspects),
//               and retrieves Progression Birth aspects (Categories 1, 2, 3)
//               using secondary progression speed interpolation (365/366 days).
// =============================================================================

using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using MCA_Shared.HELPERS;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace MCA_HOROSCOPE_CS.Services
{
    public class ProgressionAspectService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<ProgressionAspectService> _logger;
        private readonly PlanetService _planetService;

        public sealed class ProgressionAspectRow
        {
            public byte Category { get; init; }
            public int ProgUrdId { get; init; }
            public bool GielesMethod { get; init; }
            public int BaseApn { get; init; }
            public string BaseName { get; init; } = string.Empty;
            public int BaseSignNumber { get; init; }
            public string BaseSignName { get; init; } = string.Empty;
            public string BaseCoordinate { get; init; } = string.Empty;
            public int BaseHouseNumber { get; init; }
            public int BaseBirthHouseNumber { get; init; }
            public int TargetApn { get; init; }
            public string TargetName { get; init; } = string.Empty;
            public int TargetSignNumber { get; init; }
            public string TargetSignName { get; init; } = string.Empty;
            public string TargetCoordinate { get; init; } = string.Empty;
            public int? TargetHouseNumber { get; init; }
            public int? TargetBirthHouseNumber { get; init; }
            public int UatNumber { get; init; }
            public string AspectSymbol { get; init; } = string.Empty;
            public string AspectName { get; init; } = string.Empty;
            public decimal BaseLongitude { get; init; }
            public decimal TargetLongitude { get; init; }
            public decimal OrbDistance { get; init; }
            public decimal DailySpeed { get; init; }
            public string Direction { get; init; } = "D";
            public DateTime? ExactFullDate { get; init; }
        }

        public sealed class PairExactDateInfo
        {
            public int BaseApn { get; init; }
            public int TargetApn { get; init; }
            public int UatNumber { get; init; }
            public DateTime ExactFullDate { get; init; }
            public bool GielesMethod { get; init; }
        }

        public sealed class ProgressionPopupData
        {
            public int ProgUrdId { get; init; }
            public int BirthUrdId { get; init; }
            public int CalculateYear { get; init; }
            public int Age { get; init; }
            public DateTime CalculatedDate { get; init; }
            public string CalculatedTimeGmt { get; init; } = string.Empty;
            public bool GielesMethod { get; init; }
            public bool HasCombinedGielesAndStandard { get; init; }
            public string PersonName { get; init; } = string.Empty;
            public List<ProgressionAspectRow> Cat1FullThisYear { get; init; } = new();
            public List<ProgressionAspectRow> Cat2Emerging3To5Years { get; init; } = new();
            public List<ProgressionAspectRow> Cat3SlowPlanets { get; init; } = new();
            public List<PairExactDateInfo> AllPairExactDates { get; init; } = new();
        }

        private sealed record UhpPosition(
            int Apn,
            string Name,
            decimal Longitude,
            decimal Speed,
            string Direction,
            int SignNumber,
            string SignName,
            string Coordinate,
            int? HouseNumber);
        private sealed record AspectDef(int Number, string Symbol, string Name, double Angle);

        // Slow planets: Jupiter(6), Saturn(7), Uranus(8), Neptune(9), Pluto(10), NNode(11), Chiron(12), SNode(14)
        private static readonly HashSet<int> SlowPlanetApns = new() { 6, 7, 8, 9, 10, 11, 12, 14 };

        public ProgressionAspectService(
            IConfiguration configuration,
            ILogger<ProgressionAspectService> logger,
            PlanetService planetService)
        {
            _configuration = configuration;
            _logger = logger;
            _planetService = planetService;
        }

        public async Task<ProgressionPopupData?> CalculateAndSaveProgressionBirthAsync(
            int progUrdId,
            int birthUrdId,
            int languageId,
            string windowMode = "year")
        {
            var connStr = ConnectionHelper.GetConnectionString(_configuration, "HOROSCOPE", _logger);
            await using var conn = new SqlConnection(connStr);
            await conn.OpenAsync();

            // 1. Load progression header + birth radix header
            int calcYear = DateTime.Now.Year;
            DateTime progDate = DateTime.Today;
            TimeSpan progGmt = new TimeSpan(12, 0, 0);
            bool gieles = false;
            DateTime birthDay = DateTime.Today;
            string personName = string.Empty;

            const string hdrSql = @"
                SELECT
                    p.URD_CalculateYear, p.URD_BirthDay, p.URD_GMT, ISNULL(p.URD_GielesMethod, 0),
                    b.URD_BirthDay AS ParentBirthDay,
                    LTRIM(RTRIM(CONCAT(ISNULL(b.URD_Name, ''), ' ', ISNULL(b.URD_MiddleName, ''), ' ', ISNULL(b.URD_LastName, '')))) AS PersonName
                FROM [HOR].[tbl_HOR_URD_UserRadixData] p
                INNER JOIN [HOR].[tbl_HOR_URD_UserRadixData] b ON b.URD_ID = @BirthUrdId
                WHERE p.URD_ID = @ProgUrdId;";

            await using (var hdrCmd = new SqlCommand(hdrSql, conn))
            {
                hdrCmd.Parameters.AddWithValue("@ProgUrdId", progUrdId);
                hdrCmd.Parameters.AddWithValue("@BirthUrdId", birthUrdId);
                await using var rdr = await hdrCmd.ExecuteReaderAsync();
                if (!await rdr.ReadAsync()) return null;

                calcYear = rdr.IsDBNull(0) ? DateTime.Now.Year : rdr.GetInt32(0);
                progDate = rdr.GetDateTime(1);
                progGmt = rdr.IsDBNull(2) ? new TimeSpan(12, 0, 0) : rdr.GetTimeSpan(2);
                gieles = !rdr.IsDBNull(3) && rdr.GetBoolean(3);
                birthDay = rdr.GetDateTime(4);
                personName = rdr.IsDBNull(5) ? string.Empty : rdr.GetString(5);
            }

            // Birthday reference point for the ephemeris snapshot + calendar/birthday windows
            int safeDay = Math.Min(birthDay.Day, DateTime.DaysInMonth(calcYear, birthDay.Month));
            DateTime birthdayStart = new DateTime(calcYear, birthDay.Month, safeDay);
            double daysInYear = DateTime.IsLeapYear(calcYear) ? 366.0 : 365.0;

            bool isBirthdayMode = string.Equals(windowMode, "birthday", StringComparison.OrdinalIgnoreCase);
            DateTime windowStart = isBirthdayMode ? birthdayStart : new DateTime(calcYear, 1, 1);
            DateTime windowEnd = isBirthdayMode ? birthdayStart.AddYears(1) : new DateTime(calcYear, 12, 31);
            DateTime emergingEnd = isBirthdayMode ? birthdayStart.AddYears(5) : windowEnd.AddYears(4);

            // 2. Load progression positions (HTY = 2) and birth positions (HTY = 1)
            var progCusps = await LoadCuspsAsync(conn, progUrdId);
            var birthCusps = await LoadCuspsAsync(conn, birthUrdId);
            var signNames = await LoadSignNamesAsync(conn, languageId);
            var progPositions = await LoadPositionsAsync(conn, progUrdId, 2, languageId, includeHouses: false, progCusps);
            var birthPositions = await LoadPositionsAsync(conn, birthUrdId, 1, languageId, includeHouses: true, birthCusps);

            // 3. Load all active aspect types (major + minor)
            var aspectDefs = await LoadAspectDefsAsync(conn, birthUrdId, languageId);

            // 4. Interpolate and classify into Categories 1, 2, 3
            var computed = new List<ProgressionAspectRow>();

            // 4b. Preload 2 Swiss Ephemeris anchor points (+0.5 day and +1.0 day) for fast quadratic interpolation
            Dictionary<int, double>? midEphem = null;
            Dictionary<int, double>? endEphem = null;
            try
            {
                DateTime baseEphemUtc = progDate.Date.Add(progGmt);
                var midList = await _planetService.GetPlanetsFullAsync(baseEphemUtc.AddDays(0.5).Date, baseEphemUtc.AddDays(0.5).TimeOfDay, languageId);
                midEphem = midList.ToDictionary(x => x.APN_Number, x => (double)x.Longitude_Decimal);

                var endList = await _planetService.GetPlanetsFullAsync(baseEphemUtc.AddDays(1.0).Date, baseEphemUtc.AddDays(1.0).TimeOfDay, languageId);
                endEphem = endList.ToDictionary(x => x.APN_Number, x => (double)x.Longitude_Decimal);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not preload quadratic ephemeris anchors; falling back to linear speed.");
            }

            static double SignedAspectDelta(double currLon, double targetLon, double angle)
            {
                double t1 = Normalize360(targetLon + angle);
                double t2 = Normalize360(targetLon - angle);
                double d1 = NormalizeSigned180(t1 - currLon);
                double d2 = NormalizeSigned180(t2 - currLon);
                return Math.Abs(d1) <= Math.Abs(d2) ? d1 : d2;
            }

            foreach (var pObj in progPositions)
            {
                double dailySpeed = (double)pObj.Speed;
                if (Math.Abs(dailySpeed) < 1e-7) continue;

                foreach (var bObj in birthPositions)
                {
                    foreach (var asp in aspectDefs)
                    {
                        // Check both +Angle and -Angle (or single 0 / 180)
                        var candidateAngles = (asp.Angle == 0 || asp.Angle == 180)
                            ? new[] { (Normalize360((double)bObj.Longitude + asp.Angle)) }
                            : new[]
                            {
                                Normalize360((double)bObj.Longitude + asp.Angle),
                                Normalize360((double)bObj.Longitude - asp.Angle)
                            };

                        // Pick closest exact target longitude
                        double bestSignedDelta = double.MaxValue;
                        foreach (double targetLon in candidateAngles)
                        {
                            double signedDelta = NormalizeSigned180(targetLon - (double)pObj.Longitude);
                            if (Math.Abs(signedDelta) < Math.Abs(bestSignedDelta))
                                bestSignedDelta = signedDelta;
                        }

                        double orbDeg = Math.Abs(bestSignedDelta);
                        double yearsToExact = bestSignedDelta / dailySpeed; // + forward in time, - already passed
                        double daysOffset = yearsToExact * daysInYear;

                        // Refine in-memory using 3-point quadratic Swiss Ephemeris curve (0 DB calls per aspect)
                        double u = yearsToExact;
                        double exactLon = Normalize360((double)pObj.Longitude + bestSignedDelta);
                        if (pObj.Apn <= 15 && daysOffset >= -400 && daysOffset <= 400 &&
                            midEphem != null && endEphem != null &&
                            midEphem.TryGetValue(pObj.Apn, out double lonMid) &&
                            endEphem.TryGetValue(pObj.Apn, out double lonEnd))
                        {
                            double l0 = (double)pObj.Longitude;
                            double dMid = NormalizeSigned180(lonMid - l0);
                            double dEnd = NormalizeSigned180(lonEnd - l0);
                            double qa = 4.0 * dMid - dEnd;
                            double qb = 2.0 * dEnd - 4.0 * dMid;

                            for (int step = 0; step < 4; step++)
                            {
                                double currLon = Normalize360(l0 + qa * u + qb * u * u);
                                double remDelta = SignedAspectDelta(currLon, (double)bObj.Longitude, asp.Angle);
                                if (Math.Abs(remDelta) < 0.0001)
                                {
                                    exactLon = currLon;
                                    break;
                                }

                                double deriv = qa + 2.0 * qb * u;
                                if (Math.Abs(deriv) < 1e-6) break;
                                double du = remDelta / deriv;
                                if (Math.Abs(du) > 0.25) break;
                                u += du;
                                exactLon = Normalize360(l0 + qa * u + qb * u * u);
                            }
                            daysOffset = u * daysInYear;
                        }

                        DateTime? exactDate = null;
                        if (Math.Abs(daysOffset) <= 36500) // guard against DateTime overflow
                        {
                            exactDate = birthdayStart.AddDays(daysOffset);
                        }

                        byte category = 0;
                        if (exactDate.HasValue && exactDate.Value.Date >= windowStart && exactDate.Value.Date <= windowEnd)
                        {
                            category = 1; // Full in selected window (Jan 1 - Dec 31 or Birthday - Birthday)
                        }
                        else if (exactDate.HasValue && exactDate.Value.Date > windowEnd && exactDate.Value.Date <= emergingEnd)
                        {
                            category = 2; // Emerging within 3-5 years after windowEnd
                        }

                        if (category > 0)
                        {
                            var shiftedProgCusps = progCusps
                                .Select(c => (c.HouseNumber, Normalize360(c.Longitude + u * 0.985647)))
                                .ToList();
                            int exactSignNum = Math.Clamp((int)Math.Floor(exactLon / 30.0) + 1, 1, 12);
                            string exactSignName = signNames.TryGetValue(exactSignNum, out var sn) ? sn : pObj.SignName;
                            string exactCoord = FormatCoordinate(exactLon);
                            int exactProgHouse = ResolveHouseNumber(exactLon, shiftedProgCusps) ?? (pObj.HouseNumber ?? 0);
                            int exactBirthHouse = ResolveHouseNumber(exactLon, birthCusps) ?? 0;

                            computed.Add(new ProgressionAspectRow
                            {
                                Category = category,
                                ProgUrdId = progUrdId,
                                GielesMethod = gieles,
                                BaseApn = pObj.Apn,
                                BaseName = pObj.Name,
                                BaseSignNumber = exactSignNum,
                                BaseSignName = exactSignName,
                                BaseCoordinate = exactCoord,
                                BaseHouseNumber = exactProgHouse,
                                BaseBirthHouseNumber = exactBirthHouse,
                                TargetApn = bObj.Apn,
                                TargetName = bObj.Name,
                                TargetSignNumber = bObj.SignNumber,
                                TargetSignName = bObj.SignName,
                                TargetCoordinate = bObj.Coordinate,
                                TargetHouseNumber = bObj.HouseNumber,
                                UatNumber = asp.Number,
                                AspectSymbol = asp.Symbol,
                                AspectName = asp.Name,
                                BaseLongitude = (decimal)Math.Round(exactLon, 6),
                                TargetLongitude = bObj.Longitude,
                                OrbDistance = 0m,
                                DailySpeed = pObj.Speed,
                                Direction = pObj.Direction,
                                ExactFullDate = exactDate
                            });
                        }

                        // Category 3: Slow planets (Jupiter..Chiron) within 1.5 deg orb
                        if (SlowPlanetApns.Contains(pObj.Apn) && orbDeg <= 1.5)
                        {
                            int slowBirthHouse = ResolveHouseNumber((double)pObj.Longitude, birthCusps) ?? 0;
                            computed.Add(new ProgressionAspectRow
                            {
                                Category = 3,
                                ProgUrdId = progUrdId,
                                GielesMethod = gieles,
                                BaseApn = pObj.Apn,
                                BaseName = pObj.Name,
                                BaseSignNumber = pObj.SignNumber,
                                BaseSignName = pObj.SignName,
                                BaseCoordinate = pObj.Coordinate,
                                BaseHouseNumber = pObj.HouseNumber ?? 0,
                                BaseBirthHouseNumber = slowBirthHouse,
                                TargetApn = bObj.Apn,
                                TargetName = bObj.Name,
                                TargetSignNumber = bObj.SignNumber,
                                TargetSignName = bObj.SignName,
                                TargetCoordinate = bObj.Coordinate,
                                TargetHouseNumber = bObj.HouseNumber,
                                UatNumber = asp.Number,
                                AspectSymbol = asp.Symbol,
                                AspectName = asp.Name,
                                BaseLongitude = pObj.Longitude,
                                TargetLongitude = bObj.Longitude,
                                OrbDistance = (decimal)Math.Round(orbDeg, 4),
                                DailySpeed = pObj.Speed,
                                Direction = pObj.Direction,
                                ExactFullDate = exactDate
                            });
                        }
                    }
                }
            }

            // 5. Persist in HOR.tbl_HOR_UPA_UserProgressionAspects (CompareMode = 1)
            await SaveProgressionAspectsAsync(conn, progUrdId, birthUrdId, 1, computed);

            return new ProgressionPopupData
            {
                ProgUrdId = progUrdId,
                BirthUrdId = birthUrdId,
                CalculateYear = calcYear,
                Age = Math.Max(0, calcYear - birthDay.Year),
                CalculatedDate = progDate,
                CalculatedTimeGmt = progGmt.ToString(@"hh\:mm\:ss"),
                GielesMethod = gieles,
                PersonName = personName,
                Cat1FullThisYear = computed.Where(x => x.Category == 1).OrderBy(x => x.ExactFullDate ?? DateTime.MaxValue).ThenBy(x => x.OrbDistance).ToList(),
                Cat2Emerging3To5Years = computed.Where(x => x.Category == 2).OrderBy(x => x.ExactFullDate ?? DateTime.MaxValue).ThenBy(x => x.OrbDistance).ToList(),
                Cat3SlowPlanets = computed.Where(x => x.Category == 3).OrderBy(x => x.OrbDistance).ThenBy(x => x.ExactFullDate ?? DateTime.MaxValue).ToList()
            };
        }

        public async Task<ProgressionPopupData?> GetProgressionYearWithCompanionAsync(
            int progUrdId,
            int languageId,
            string windowMode = "year")
        {
            int birthUrdId = await ResolveParentBirthUrdIdAsync(progUrdId);
            if (birthUrdId <= 0) return null;

            return await GetWithCompanionCoreAsync(progUrdId, birthUrdId, languageId, windowMode, isYearMode: true);
        }

        public async Task<ProgressionPopupData?> GetProgressionBirthWithCompanionAsync(
            int progUrdId,
            int birthUrdId,
            int languageId,
            string windowMode = "year")
        {
            return await GetWithCompanionCoreAsync(progUrdId, birthUrdId, languageId, windowMode, isYearMode: false);
        }

        private async Task<int> ResolveParentBirthUrdIdAsync(int progUrdId)
        {
            var connStr = ConnectionHelper.GetConnectionString(_configuration, "HOROSCOPE", _logger);
            await using var conn = new SqlConnection(connStr);
            await conn.OpenAsync();
            const string sql = "SELECT ISNULL(URD_Parent_URD_ID, 0) FROM [HOR].[tbl_HOR_URD_UserRadixData] WHERE URD_ID = @ProgUrdId;";
            await using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@ProgUrdId", progUrdId);
            var obj = await cmd.ExecuteScalarAsync();
            return (obj != null && obj != DBNull.Value) ? Convert.ToInt32(obj) : 0;
        }

        private async Task<ProgressionPopupData?> GetWithCompanionCoreAsync(
            int progUrdId,
            int birthUrdId,
            int languageId,
            string windowMode,
            bool isYearMode)
        {
            var primary = isYearMode
                ? await CalculateAndSaveProgressionYearAsync(progUrdId, birthUrdId, languageId, windowMode)
                : await CalculateAndSaveProgressionBirthAsync(progUrdId, birthUrdId, languageId, windowMode);
            if (primary == null) return null;

            int? companionId = null;
            var connStr = ConnectionHelper.GetConnectionString(_configuration, "HOROSCOPE", _logger);
            await using (var conn = new SqlConnection(connStr))
            {
                await conn.OpenAsync();
                const string findSql = @"
                    SELECT TOP 1 URD_ID
                    FROM [HOR].[tbl_HOR_URD_UserRadixData]
                    WHERE URD_Parent_URD_ID = @BirthUrdId
                      AND URD_HTY_Number = 2
                      AND URD_CalculateYear = @CalcYear
                      AND ISNULL(URD_GielesMethod, 0) <> @IsGieles
                      AND URD_ID <> @ProgUrdId
                    ORDER BY URD_ID DESC;";
                await using var cmd = new SqlCommand(findSql, conn);
                cmd.Parameters.AddWithValue("@BirthUrdId", birthUrdId);
                cmd.Parameters.AddWithValue("@CalcYear", primary.CalculateYear);
                cmd.Parameters.AddWithValue("@IsGieles", primary.GielesMethod ? 1 : 0);
                cmd.Parameters.AddWithValue("@ProgUrdId", progUrdId);
                var obj = await cmd.ExecuteScalarAsync();
                if (obj != null && obj != DBNull.Value)
                    companionId = Convert.ToInt32(obj);
            }

            if (!companionId.HasValue || companionId.Value <= 0)
                return primary;

            var companion = isYearMode
                ? await CalculateAndSaveProgressionYearAsync(companionId.Value, birthUrdId, languageId, windowMode)
                : await CalculateAndSaveProgressionBirthAsync(companionId.Value, birthUrdId, languageId, windowMode);
            if (companion == null)
                return primary;

            return new ProgressionPopupData
            {
                ProgUrdId = primary.ProgUrdId,
                BirthUrdId = primary.BirthUrdId,
                CalculateYear = primary.CalculateYear,
                Age = primary.Age,
                CalculatedDate = primary.CalculatedDate,
                CalculatedTimeGmt = primary.CalculatedTimeGmt,
                GielesMethod = primary.GielesMethod,
                HasCombinedGielesAndStandard = true,
                PersonName = primary.PersonName,
                Cat1FullThisYear = primary.Cat1FullThisYear
                    .Concat(companion.Cat1FullThisYear)
                    .OrderBy(x => x.ExactFullDate ?? DateTime.MaxValue)
                    .ThenBy(x => x.OrbDistance)
                    .ThenBy(x => x.GielesMethod ? 1 : 0)
                    .ToList(),
                Cat2Emerging3To5Years = primary.Cat2Emerging3To5Years
                    .Concat(companion.Cat2Emerging3To5Years)
                    .OrderBy(x => x.ExactFullDate ?? DateTime.MaxValue)
                    .ThenBy(x => x.OrbDistance)
                    .ThenBy(x => x.GielesMethod ? 1 : 0)
                    .ToList(),
                Cat3SlowPlanets = primary.Cat3SlowPlanets
                    .Concat(companion.Cat3SlowPlanets)
                    .OrderBy(x => x.OrbDistance)
                    .ThenBy(x => x.ExactFullDate ?? DateTime.MaxValue)
                    .ThenBy(x => x.GielesMethod ? 1 : 0)
                    .ToList(),
                AllPairExactDates = primary.AllPairExactDates
                    .Concat(companion.AllPairExactDates)
                    .ToList()
            };
        }

        public async Task<ProgressionPopupData?> CalculateAndSaveProgressionYearAsync(
            int progUrdId,
            int birthUrdId,
            int languageId,
            string windowMode = "year")
        {
            var connStr = ConnectionHelper.GetConnectionString(_configuration, "HOROSCOPE", _logger);
            await using var conn = new SqlConnection(connStr);
            await conn.OpenAsync();

            int calcYear = DateTime.Now.Year;
            DateTime progDate = DateTime.Today;
            TimeSpan progGmt = new(12, 0, 0);
            bool gieles = false;
            DateTime birthDay = DateTime.Today;
            string personName = string.Empty;

            const string hdrSql = @"
                SELECT
                    p.URD_CalculateYear, p.URD_BirthDay, p.URD_GMT, ISNULL(p.URD_GielesMethod, 0),
                    b.URD_BirthDay AS ParentBirthDay,
                    LTRIM(RTRIM(CONCAT(ISNULL(b.URD_Name, ''), ' ', ISNULL(b.URD_MiddleName, ''), ' ', ISNULL(b.URD_LastName, '')))) AS PersonName
                FROM [HOR].[tbl_HOR_URD_UserRadixData] p
                INNER JOIN [HOR].[tbl_HOR_URD_UserRadixData] b ON b.URD_ID = @BirthUrdId
                WHERE p.URD_ID = @ProgUrdId;";

            await using (var hdrCmd = new SqlCommand(hdrSql, conn))
            {
                hdrCmd.Parameters.AddWithValue("@ProgUrdId", progUrdId);
                hdrCmd.Parameters.AddWithValue("@BirthUrdId", birthUrdId);
                await using var rdr = await hdrCmd.ExecuteReaderAsync();
                if (!await rdr.ReadAsync()) return null;

                calcYear = rdr.IsDBNull(0) ? DateTime.Now.Year : rdr.GetInt32(0);
                progDate = rdr.GetDateTime(1);
                progGmt = rdr.IsDBNull(2) ? new TimeSpan(12, 0, 0) : rdr.GetTimeSpan(2);
                gieles = !rdr.IsDBNull(3) && rdr.GetBoolean(3);
                birthDay = rdr.GetDateTime(4);
                personName = rdr.IsDBNull(5) ? string.Empty : rdr.GetString(5);
            }

            int safeDay = Math.Min(birthDay.Day, DateTime.DaysInMonth(calcYear, birthDay.Month));
            DateTime birthdayStart = new(calcYear, birthDay.Month, safeDay);
            double daysInYear = DateTime.IsLeapYear(calcYear) ? 366.0 : 365.0;

            bool isBirthdayMode = string.Equals(windowMode, "birthday", StringComparison.OrdinalIgnoreCase);
            DateTime windowStart = isBirthdayMode ? birthdayStart : new DateTime(calcYear, 1, 1);
            DateTime windowEnd = isBirthdayMode ? birthdayStart.AddYears(1) : new DateTime(calcYear, 12, 31);
            DateTime emergingEnd = isBirthdayMode ? birthdayStart.AddYears(5) : windowEnd.AddYears(4);

            var progCusps = await LoadCuspsAsync(conn, progUrdId);
            var birthCusps = await LoadCuspsAsync(conn, birthUrdId);
            var signNames = await LoadSignNamesAsync(conn, languageId);
            var progObjects = await LoadPositionsAsync(conn, progUrdId, 2, languageId, includeHouses: true, progCusps);
            var aspectDefs = await LoadAspectDefsAsync(conn, birthUrdId, languageId);

            Dictionary<int, double>? midEphem = null;
            Dictionary<int, double>? endEphem = null;
            try
            {
                DateTime baseEphemUtc = progDate.Date.Add(progGmt);
                var midList = await _planetService.GetPlanetsFullAsync(baseEphemUtc.AddDays(0.5).Date, baseEphemUtc.AddDays(0.5).TimeOfDay, languageId);
                midEphem = midList.ToDictionary(x => x.APN_Number, x => (double)x.Longitude_Decimal);

                var endList = await _planetService.GetPlanetsFullAsync(baseEphemUtc.AddDays(1.0).Date, baseEphemUtc.AddDays(1.0).TimeOfDay, languageId);
                endEphem = endList.ToDictionary(x => x.APN_Number, x => (double)x.Longitude_Decimal);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not preload quadratic ephemeris anchors for progression year.");
            }

            (double Qa, double Qb) GetQuadCoeffs(UhpPosition pos)
            {
                if (pos.Apn <= 15 && midEphem != null && endEphem != null &&
                    midEphem.TryGetValue(pos.Apn, out double lm) &&
                    endEphem.TryGetValue(pos.Apn, out double le))
                {
                    double l0 = (double)pos.Longitude;
                    double dm = NormalizeSigned180(lm - l0);
                    double de = NormalizeSigned180(le - l0);
                    return (4.0 * dm - de, 2.0 * de - 4.0 * dm);
                }
                if (pos.Apn >= 101 && pos.Apn <= 112)
                    return (0.985647, 0.0);
                return ((double)pos.Speed, 0.0);
            }

            static double EvalQuad(double l0, double qa, double qb, double u)
                => Normalize360(l0 + qa * u + qb * u * u);

            var computed = new List<ProgressionAspectRow>();
            var allExactDates = new List<PairExactDateInfo>();
            for (int i = 0; i < progObjects.Count; i++)
            {
                var p1 = progObjects[i];
                if (p1.Apn > 15) continue; // base object is always a planet/point
                var (qa1, qb1) = GetQuadCoeffs(p1);

                for (int j = i + 1; j < progObjects.Count; j++)
                {
                    var p2 = progObjects[j];
                    var (qa2, qb2) = GetQuadCoeffs(p2);

                    double relSpeed = qa1 - qa2;
                    if (Math.Abs(relSpeed) < 1e-7) continue;

                    foreach (var asp in aspectDefs)
                    {
                        var candidateAngles = (asp.Angle == 0 || asp.Angle == 180)
                            ? new[] { Normalize360((double)p2.Longitude + asp.Angle) }
                            : new[] { Normalize360((double)p2.Longitude + asp.Angle), Normalize360((double)p2.Longitude - asp.Angle) };

                        double bestSignedDelta = double.MaxValue;
                        foreach (double targetLon in candidateAngles)
                        {
                            double sd = NormalizeSigned180(targetLon - (double)p1.Longitude);
                            if (Math.Abs(sd) < Math.Abs(bestSignedDelta))
                                bestSignedDelta = sd;
                        }

                        double orbDeg = Math.Abs(bestSignedDelta);
                        double u = bestSignedDelta / relSpeed;
                        double daysOffset = u * daysInYear;

                        double exactLon1 = EvalQuad((double)p1.Longitude, qa1, qb1, u);
                        double exactLon2 = EvalQuad((double)p2.Longitude, qa2, qb2, u);

                        if (daysOffset >= -400 && daysOffset <= 400)
                        {
                            for (int step = 0; step < 4; step++)
                            {
                                double c1 = EvalQuad((double)p1.Longitude, qa1, qb1, u);
                                double c2 = EvalQuad((double)p2.Longitude, qa2, qb2, u);
                                double t1 = Normalize360(c2 + asp.Angle);
                                double t2 = Normalize360(c2 - asp.Angle);
                                double d1 = NormalizeSigned180(t1 - c1);
                                double d2 = NormalizeSigned180(t2 - c1);
                                double remDelta = Math.Abs(d1) <= Math.Abs(d2) ? d1 : d2;

                                exactLon1 = c1;
                                exactLon2 = c2;
                                if (Math.Abs(remDelta) < 0.0001) break;

                                double deriv = (qa1 + 2.0 * qb1 * u) - (qa2 + 2.0 * qb2 * u);
                                if (Math.Abs(deriv) < 1e-6) break;
                                double du = remDelta / deriv;
                                if (Math.Abs(du) > 0.25) break;
                                u += du;
                            }
                            daysOffset = u * daysInYear;
                        }

                        DateTime? exactDate = null;
                        if (Math.Abs(daysOffset) <= 36500)
                        {
                            exactDate = birthdayStart.AddDays(daysOffset);
                            if (orbDeg <= 12.0)
                            {
                                allExactDates.Add(new PairExactDateInfo
                                {
                                    BaseApn = p1.Apn,
                                    TargetApn = p2.Apn,
                                    UatNumber = asp.Number,
                                    ExactFullDate = exactDate.Value,
                                    GielesMethod = gieles
                                });
                            }
                        }

                        byte category = 0;
                        if (exactDate.HasValue && exactDate.Value.Date >= windowStart && exactDate.Value.Date <= windowEnd)
                            category = 1;
                        else if (exactDate.HasValue && exactDate.Value.Date > windowEnd && exactDate.Value.Date <= emergingEnd)
                            category = 2;

                        if (category > 0)
                        {
                            var shiftedProgCusps = progCusps
                                .Select(c => (c.HouseNumber, Normalize360(c.Longitude + u * 0.985647)))
                                .ToList();

                            int s1 = Math.Clamp((int)Math.Floor(exactLon1 / 30.0) + 1, 1, 12);
                            int s2 = Math.Clamp((int)Math.Floor(exactLon2 / 30.0) + 1, 1, 12);
                            int h1Prog = ResolveHouseNumber(exactLon1, shiftedProgCusps) ?? (p1.HouseNumber ?? 0);
                            int h1Birth = ResolveHouseNumber(exactLon1, birthCusps) ?? 0;
                            int? h2Prog = (p2.Apn >= 101 && p2.Apn <= 112) ? null : (ResolveHouseNumber(exactLon2, shiftedProgCusps) ?? p2.HouseNumber);
                            int? h2Birth = (p2.Apn >= 101 && p2.Apn <= 112) ? null : ResolveHouseNumber(exactLon2, birthCusps);

                            computed.Add(new ProgressionAspectRow
                            {
                                Category = category,
                                ProgUrdId = progUrdId,
                                GielesMethod = gieles,
                                BaseApn = p1.Apn,
                                BaseName = p1.Name,
                                BaseSignNumber = s1,
                                BaseSignName = signNames.TryGetValue(s1, out var sn1) ? sn1 : p1.SignName,
                                BaseCoordinate = FormatCoordinate(exactLon1),
                                BaseHouseNumber = h1Prog,
                                BaseBirthHouseNumber = h1Birth,
                                TargetApn = p2.Apn,
                                TargetName = p2.Name,
                                TargetSignNumber = s2,
                                TargetSignName = signNames.TryGetValue(s2, out var sn2) ? sn2 : p2.SignName,
                                TargetCoordinate = FormatCoordinate(exactLon2),
                                TargetHouseNumber = h2Prog,
                                TargetBirthHouseNumber = h2Birth,
                                UatNumber = asp.Number,
                                AspectSymbol = asp.Symbol,
                                AspectName = asp.Name,
                                BaseLongitude = (decimal)Math.Round(exactLon1, 6),
                                TargetLongitude = (decimal)Math.Round(exactLon2, 6),
                                OrbDistance = 0m,
                                DailySpeed = p1.Speed,
                                Direction = p1.Direction,
                                ExactFullDate = exactDate
                            });
                        }

                        if (SlowPlanetApns.Contains(p1.Apn) && SlowPlanetApns.Contains(p2.Apn) && orbDeg <= 1.5)
                        {
                            int h1Birth = ResolveHouseNumber((double)p1.Longitude, birthCusps) ?? 0;
                            int? h2Birth = (p2.Apn >= 101 && p2.Apn <= 112) ? null : ResolveHouseNumber((double)p2.Longitude, birthCusps);
                            computed.Add(new ProgressionAspectRow
                            {
                                Category = 3,
                                ProgUrdId = progUrdId,
                                GielesMethod = gieles,
                                BaseApn = p1.Apn,
                                BaseName = p1.Name,
                                BaseSignNumber = p1.SignNumber,
                                BaseSignName = p1.SignName,
                                BaseCoordinate = p1.Coordinate,
                                BaseHouseNumber = p1.HouseNumber ?? 0,
                                BaseBirthHouseNumber = h1Birth,
                                TargetApn = p2.Apn,
                                TargetName = p2.Name,
                                TargetSignNumber = p2.SignNumber,
                                TargetSignName = p2.SignName,
                                TargetCoordinate = p2.Coordinate,
                                TargetHouseNumber = p2.HouseNumber,
                                TargetBirthHouseNumber = h2Birth,
                                UatNumber = asp.Number,
                                AspectSymbol = asp.Symbol,
                                AspectName = asp.Name,
                                BaseLongitude = p1.Longitude,
                                TargetLongitude = p2.Longitude,
                                OrbDistance = (decimal)Math.Round(orbDeg, 4),
                                DailySpeed = p1.Speed,
                                Direction = p1.Direction,
                                ExactFullDate = exactDate
                            });
                        }
                    }
                }
            }

            await SaveProgressionAspectsAsync(conn, progUrdId, birthUrdId, 2, computed);

            return new ProgressionPopupData
            {
                ProgUrdId = progUrdId,
                BirthUrdId = birthUrdId,
                CalculateYear = calcYear,
                Age = Math.Max(0, calcYear - birthDay.Year),
                CalculatedDate = progDate,
                CalculatedTimeGmt = progGmt.ToString(@"hh\:mm\:ss"),
                GielesMethod = gieles,
                PersonName = personName,
                Cat1FullThisYear = computed.Where(x => x.Category == 1).OrderBy(x => x.ExactFullDate ?? DateTime.MaxValue).ThenBy(x => x.OrbDistance).ToList(),
                Cat2Emerging3To5Years = computed.Where(x => x.Category == 2).OrderBy(x => x.ExactFullDate ?? DateTime.MaxValue).ThenBy(x => x.OrbDistance).ToList(),
                Cat3SlowPlanets = computed.Where(x => x.Category == 3).OrderBy(x => x.OrbDistance).ThenBy(x => x.ExactFullDate ?? DateTime.MaxValue).ToList(),
                AllPairExactDates = allExactDates
            };
        }

        private static async Task<List<(int HouseNumber, double Longitude)>> LoadCuspsAsync(SqlConnection conn, int urdId)
        {
            var cusps = new List<(int HouseNumber, double Longitude)>();
            const string cuspSql = @"
                SELECT UHR_House_Number, UHR_Longitude_Decimal
                FROM [HOR].[tbl_HOR_UHR_UserHoroscopeRadix]
                WHERE UHR_URD_ID = @UrdId
                ORDER BY UHR_House_Number;";
            await using var cuspCmd = new SqlCommand(cuspSql, conn);
            cuspCmd.Parameters.AddWithValue("@UrdId", urdId);
            await using var cuspRdr = await cuspCmd.ExecuteReaderAsync();
            while (await cuspRdr.ReadAsync())
            {
                cusps.Add((cuspRdr.GetInt32(0), Convert.ToDouble(cuspRdr.GetDecimal(1))));
            }
            return cusps;
        }

        private static async Task<Dictionary<int, string>> LoadSignNamesAsync(SqlConnection conn, int languageId)
        {
            var map = new Dictionary<int, string>();
            const string sql = @"
                SELECT ASI_Number, ASI_Name
                FROM [HOR].[tbl_HOR_ASI_Astro_Sign]
                WHERE ASI_LNG_Number = @Lng;";
            await using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@Lng", languageId);
            await using var rdr = await cmd.ExecuteReaderAsync();
            while (await rdr.ReadAsync())
            {
                map[rdr.GetInt32(0)] = rdr.IsDBNull(1) ? string.Empty : rdr.GetString(1).Trim();
            }
            return map;
        }

        private static string FormatCoordinate(double lon)
        {
            double d = Normalize360(lon);
            double inSign = d % 30.0;
            int deg = (int)Math.Floor(inSign);
            double minFloat = (inSign - deg) * 60.0;
            int min = (int)Math.Floor(minFloat);
            int sec = (int)Math.Round((minFloat - min) * 60.0);
            if (sec >= 60) { sec -= 60; min++; }
            if (min >= 60) { min -= 60; deg++; }
            return $"{deg:00}°{min:00}'{sec:00}\"";
        }

        private static async Task<List<UhpPosition>> LoadPositionsAsync(
            SqlConnection conn, int urdId, int htyNumber, int languageId, bool includeHouses,
            List<(int HouseNumber, double Longitude)> cusps)
        {

            var list = new List<UhpPosition>();
            string sql = includeHouses
                ? @"
                    SELECT uhp.UHP_APN_Number, ISNULL(apn.APN_Name, CONCAT('Obj ', uhp.UHP_APN_Number)),
                           uhp.UHP_Longitude_Decimal, ISNULL(uhp.UHP_Speed_Decimal, 0), ISNULL(uhp.UHP_Direction, 'D'),
                           ISNULL(uhp.UHP_ASI_Number, 1), ISNULL(asi.ASI_Name, ''), ISNULL(uhp.UHP_str_PlanetCoordinate, '')
                    FROM [HOR].[tbl_HOR_UHP_UserHoroscopePlanets] uhp
                    LEFT JOIN [HOR].[tbl_APN_PlanetNames] apn ON apn.APN_Number = uhp.UHP_APN_Number AND apn.APN_LNG_ID = @Lng
                    LEFT JOIN [HOR].[tbl_HOR_ASI_Astro_Sign] asi ON asi.ASI_Number = uhp.UHP_ASI_Number AND asi.ASI_LNG_Number = @Lng
                    WHERE uhp.UHP_URD_ID = @UrdId AND uhp.UHP_HTY_Number = @Hty
                      AND (uhp.UHP_APN_Number <= 15 OR (uhp.UHP_APN_Number BETWEEN 101 AND 112))
                    ORDER BY uhp.UHP_APN_Number;"
                : @"
                    SELECT uhp.UHP_APN_Number, ISNULL(apn.APN_Name, CONCAT('Obj ', uhp.UHP_APN_Number)),
                           uhp.UHP_Longitude_Decimal, ISNULL(uhp.UHP_Speed_Decimal, 0), ISNULL(uhp.UHP_Direction, 'D'),
                           ISNULL(uhp.UHP_ASI_Number, 1), ISNULL(asi.ASI_Name, ''), ISNULL(uhp.UHP_str_PlanetCoordinate, '')
                    FROM [HOR].[tbl_HOR_UHP_UserHoroscopePlanets] uhp
                    LEFT JOIN [HOR].[tbl_APN_PlanetNames] apn ON apn.APN_Number = uhp.UHP_APN_Number AND apn.APN_LNG_ID = @Lng
                    LEFT JOIN [HOR].[tbl_HOR_ASI_Astro_Sign] asi ON asi.ASI_Number = uhp.UHP_ASI_Number AND asi.ASI_LNG_Number = @Lng
                    WHERE uhp.UHP_URD_ID = @UrdId AND uhp.UHP_HTY_Number = @Hty
                      AND uhp.UHP_APN_Number <= 15
                    ORDER BY uhp.UHP_APN_Number;";

            await using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@UrdId", urdId);
            cmd.Parameters.AddWithValue("@Hty", htyNumber);
            cmd.Parameters.AddWithValue("@Lng", languageId);

            await using var rdr = await cmd.ExecuteReaderAsync();
            while (await rdr.ReadAsync())
            {
                int apn = rdr.GetInt32(0);
                decimal lon = rdr.IsDBNull(2) ? 0m : rdr.GetDecimal(2);
                int? houseNr = (apn >= 101 && apn <= 112) ? null : ResolveHouseNumber((double)lon, cusps);

                list.Add(new UhpPosition(
                    apn,
                    rdr.GetString(1).Trim(),
                    lon,
                    rdr.IsDBNull(3) ? 0m : rdr.GetDecimal(3),
                    rdr.GetString(4).Trim(),
                    rdr.GetInt32(5),
                    rdr.GetString(6).Trim(),
                    rdr.GetString(7).Trim(),
                    houseNr));
            }
            return list;
        }

        private static int? ResolveHouseNumber(double lon, List<(int HouseNumber, double Longitude)> cusps)
        {
            if (cusps.Count != 12) return null;
            for (int i = 0; i < 12; i++)
            {
                double start = cusps[i].Longitude;
                double end = cusps[(i + 1) % 12].Longitude;
                if (start <= end)
                {
                    if (lon >= start && lon < end) return cusps[i].HouseNumber;
                }
                else
                {
                    if (lon >= start || lon < end) return cusps[i].HouseNumber;
                }
            }
            return 1;
        }

        private static async Task<List<AspectDef>> LoadAspectDefsAsync(SqlConnection conn, int birthUrdId, int languageId)
        {
            var list = new List<AspectDef>();
            const string uatSql = @"
                SELECT UAT_Number, ISNULL(UAT_Symbol, ''), ISNULL(UAT_Name, ''), UAT_Angle
                FROM [HOR].[tbl_HOR_UAT_UserAspectType]
                WHERE UTA_URD_ID = @UrdId AND ISNULL(UAT_Active, 1) = 1 AND UAT_LNG_Number = @Lng
                ORDER BY UAT_Number;";

            await using (var cmd = new SqlCommand(uatSql, conn))
            {
                cmd.Parameters.AddWithValue("@UrdId", birthUrdId);
                cmd.Parameters.AddWithValue("@Lng", languageId);
                await using var rdr = await cmd.ExecuteReaderAsync();
                while (await rdr.ReadAsync())
                {
                    list.Add(new AspectDef(
                        rdr.GetInt32(0),
                        rdr.GetString(1).Trim(),
                        rdr.GetString(2).Trim(),
                        Convert.ToDouble(rdr.GetValue(3))));
                }
            }

            if (list.Count == 0)
            {
                const string atdSql = @"
                    SELECT ATD_Number, ISNULL(ATD_Symbol, ''), ISNULL(ATD_Name, ''), ATD_Angle
                    FROM [HOR].[tbl_HOR_ATD_AspectTypeDefault]
                    WHERE ISNULL(ATD_Active, 1) = 1 AND ATD_LNG_Number = @Lng
                    ORDER BY ATD_Number;";

                await using var cmd2 = new SqlCommand(atdSql, conn);
                cmd2.Parameters.AddWithValue("@Lng", languageId);
                await using var rdr2 = await cmd2.ExecuteReaderAsync();
                while (await rdr2.ReadAsync())
                {
                    list.Add(new AspectDef(
                        rdr2.GetInt32(0),
                        rdr2.GetString(1).Trim(),
                        rdr2.GetString(2).Trim(),
                        Convert.ToDouble(rdr2.GetValue(3))));
                }
            }

            return list;
        }

        private static async Task SaveProgressionAspectsAsync(
            SqlConnection conn,
            int baseUrdId,
            int targetUrdId,
            byte compareMode,
            List<ProgressionAspectRow> rows)
        {
            const string delSql = @"
                DELETE FROM [HOR].[tbl_HOR_UPA_UserProgressionAspects]
                WHERE UPA_Base_URD_ID = @BaseId AND UPA_Target_URD_ID = @TargetId AND UPA_CompareMode = @Mode;";

            await using (var delCmd = new SqlCommand(delSql, conn))
            {
                delCmd.Parameters.AddWithValue("@BaseId", baseUrdId);
                delCmd.Parameters.AddWithValue("@TargetId", targetUrdId);
                delCmd.Parameters.AddWithValue("@Mode", compareMode);
                await delCmd.ExecuteNonQueryAsync();
            }

            if (rows.Count == 0) return;

            const string insSql = @"
                INSERT INTO [HOR].[tbl_HOR_UPA_UserProgressionAspects]
                (
                    UPA_Base_URD_ID, UPA_Target_URD_ID, UPA_CompareMode, UPA_Category,
                    UPA_Base_APN_Number, UPA_Target_APN_Number, UPA_UAT_Number,
                    UPA_AspectSymbol, UPA_AspectName, UPA_BaseLongitude, UPA_TargetLongitude,
                    UPA_OrbDistance, UPA_DailySpeed, UPA_Direction, UPA_ExactFullDate
                )
                VALUES
                (
                    @BaseId, @TargetId, @Mode, @Cat,
                    @BaseApn, @TargetApn, @UatNum,
                    @Sym, @Name, @BaseLon, @TargetLon,
                    @Orb, @Spd, @Dir, @ExactDate
                );";

            foreach (var r in rows)
            {
                await using var insCmd = new SqlCommand(insSql, conn);
                insCmd.Parameters.AddWithValue("@BaseId", baseUrdId);
                insCmd.Parameters.AddWithValue("@TargetId", targetUrdId);
                insCmd.Parameters.AddWithValue("@Mode", compareMode);
                insCmd.Parameters.AddWithValue("@Cat", r.Category);
                insCmd.Parameters.AddWithValue("@BaseApn", r.BaseApn);
                insCmd.Parameters.AddWithValue("@TargetApn", r.TargetApn);
                insCmd.Parameters.AddWithValue("@UatNum", r.UatNumber);
                insCmd.Parameters.AddWithValue("@Sym", (object?)r.AspectSymbol ?? DBNull.Value);
                insCmd.Parameters.AddWithValue("@Name", (object?)r.AspectName ?? DBNull.Value);
                insCmd.Parameters.AddWithValue("@BaseLon", r.BaseLongitude);
                insCmd.Parameters.AddWithValue("@TargetLon", r.TargetLongitude);
                insCmd.Parameters.AddWithValue("@Orb", r.OrbDistance);
                insCmd.Parameters.AddWithValue("@Spd", r.DailySpeed);
                insCmd.Parameters.AddWithValue("@Dir", (object?)r.Direction ?? DBNull.Value);
                insCmd.Parameters.AddWithValue("@ExactDate", (object?)r.ExactFullDate ?? DBNull.Value);
                await insCmd.ExecuteNonQueryAsync();
            }
        }

        private static double Normalize360(double deg)
        {
            double d = deg % 360.0;
            return d < 0 ? d + 360.0 : d;
        }

        private static double NormalizeSigned180(double deg)
        {
            double d = (deg + 180.0) % 360.0;
            if (d < 0) d += 360.0;
            return d - 180.0;
        }
    }
}
