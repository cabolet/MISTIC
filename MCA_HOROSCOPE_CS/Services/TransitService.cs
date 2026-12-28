// =============================================================================
// Version     : 01.01.064
// File        : TransitService.cs
// Location    : /Services/TransitService.cs
// Description : Calculates, lists, edits, deletes and persists Transit radices
//               (URD_HTY_Number = 3), [HOR].[tbl_HOR_UTD_UserTransitData], and
//               the 3 aspect sets in [HOR].[tbl_HOR_UTA_UserTransitAspects]
//               across a +/- 7 day window around the chosen transit date/time:
//               T_TRANSIT (Transit-Transit), T_PROG (Transit-ProgressYear),
//               and T_BIRTH (Transit-BirthRadix).
// =============================================================================

using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using MCA_HOROSCOPE_CS.Models;
using MCA_HOROSCOPE_SC.Models;
using MCA_Shared.HELPERS;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace MCA_HOROSCOPE_CS.Services
{
    public class SavedTransitRow
    {
        public int UtdId { get; set; }
        public int TransitUrdId { get; set; }
        public int BirthUrdId { get; set; }
        public int? ProgressUrdId { get; set; }
        public int? ProgressYear { get; set; }
        public bool? ProgressGieles { get; set; }
        public int? UrlId { get; set; }
        public string LocationName { get; set; } = string.Empty;
        public string? CountryName { get; set; }
        public DateTime TransitDateTime { get; set; }
        public TimeSpan? GmtTime { get; set; }
        public decimal TimeZoneOffset { get; set; }
        public bool IsDst { get; set; }
        public bool DstWarning { get; set; }
    }

    public class TransitAspectDto
    {
        public string CompareMode { get; set; } = string.Empty; // T_TRANSIT, T_PROG, T_BIRTH
        public string Category { get; set; } = "P_P";
        public int TransitApn { get; set; }
        public string TransitName { get; set; } = string.Empty;
        public string TransitGlyph { get; set; } = string.Empty;
        public decimal TransitLongitude { get; set; }
        public int TransitHouse { get; set; }
        public string AspectSymbol { get; set; } = string.Empty;
        public string AspectName { get; set; } = string.Empty;
        public int UatNumber { get; set; }
        public double SignedAngle { get; set; }
        internal DateTime WindowStartUtc { get; set; }
        internal DateTime WindowEndUtc { get; set; }
        internal int SampleIndex { get; set; }
        internal double DeltaStart { get; set; }
        internal double DeltaEnd { get; set; }
        public int TargetApn { get; set; }
        public string TargetName { get; set; } = string.Empty;
        public string TargetGlyph { get; set; } = string.Empty;
        public decimal TargetLongitude { get; set; }
        public int TargetHouse { get; set; }
        public decimal OrbDistance { get; set; }
        public DateTime? ExactDateTime { get; set; }
    }

    public class TransitCalculationResult
    {
        public int UtdId { get; set; }
        public int TransitUrdId { get; set; }
        public int BirthUrdId { get; set; }
        public int? ProgressUrdId { get; set; }
        public RadixLocationDto Location { get; set; } = new();
        public DateTime TransitDateTime { get; set; }
        public DateTime EffectiveDate { get; set; }
        public TimeSpan GmtTime { get; set; }
        public decimal TimeZoneOffset { get; set; }
        public bool IsDst { get; set; }
        public decimal DstOffset { get; set; }
        public bool DstWarning { get; set; }
        public List<TransitAspectDto> TransitTransitAspects { get; set; } = new();
        public List<TransitAspectDto> TransitProgressAspects { get; set; } = new();
        public List<TransitAspectDto> TransitBirthAspects { get; set; } = new();
    }

    public class TransitService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<TransitService> _logger;
        private readonly RadixLocationService _locationService;
        private readonly RadixService _radixService;
        private readonly HoroscopeService _horoscopeService;
        private readonly UserRadixDataService _userRadixDataService;
        private readonly PlanetService _planetService;

        public TransitService(
            IConfiguration configuration,
            ILogger<TransitService> logger,
            RadixLocationService locationService,
            RadixService radixService,
            HoroscopeService horoscopeService,
            UserRadixDataService userRadixDataService,
            PlanetService planetService)
        {
            _configuration = configuration;
            _logger = logger;
            _locationService = locationService;
            _radixService = radixService;
            _horoscopeService = horoscopeService;
            _userRadixDataService = userRadixDataService;
            _planetService = planetService;
        }

        public async Task<List<SavedTransitRow>> GetSavedTransitsAsync(int birthUrdId)
        {
            var list = new List<SavedTransitRow>();
            var connStr = ConnectionHelper.GetConnectionString(_configuration, "HOROSCOPE", _logger);
            await using var conn = new SqlConnection(connStr);
            await conn.OpenAsync();

            const string sql = @"
                SELECT
                    u.UTD_ID,
                    u.UTD_Transit_URD_ID,
                    u.UTD_Birth_URD_ID,
                    u.UTD_Progress_URD_ID,
                    p.URD_CalculateYear,
                    p.URD_GielesMethod,
                    u.UTD_URL_ID,
                    ISNULL(l.URL_LocationName, ISNULL(t.URD_BirthCity, N'')) AS LocName,
                    ISNULL(l.URL_CountryName, t.URD_Country) AS CountryName,
                    u.UTD_TransitDateTime,
                    u.UTD_GMTTime,
                    u.UTD_TimeZoneOffset,
                    u.UTD_IsDST,
                    u.UTD_DstWarning
                FROM [HOR].[tbl_HOR_UTD_UserTransitData] u
                INNER JOIN [HOR].[tbl_HOR_URD_UserRadixData] t ON t.URD_ID = u.UTD_Transit_URD_ID
                LEFT JOIN [HOR].[tbl_HOR_URD_UserRadixData] p ON p.URD_ID = u.UTD_Progress_URD_ID
                LEFT JOIN [HOR].[tbl_HOR_URL_UserRadixLocations] l ON l.URL_ID = u.UTD_URL_ID
                WHERE u.UTD_Birth_URD_ID = @BirthId
                ORDER BY u.UTD_TransitDateTime DESC, u.UTD_ID DESC;";

            await using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@BirthId", birthUrdId);
            await using var rdr = await cmd.ExecuteReaderAsync();
            while (await rdr.ReadAsync())
            {
                list.Add(new SavedTransitRow
                {
                    UtdId = rdr.GetInt32(0),
                    TransitUrdId = rdr.GetInt32(1),
                    BirthUrdId = rdr.GetInt32(2),
                    ProgressUrdId = rdr.IsDBNull(3) ? null : rdr.GetInt32(3),
                    ProgressYear = rdr.IsDBNull(4) ? null : rdr.GetInt32(4),
                    ProgressGieles = rdr.IsDBNull(5) ? null : rdr.GetBoolean(5),
                    UrlId = rdr.IsDBNull(6) ? null : rdr.GetInt32(6),
                    LocationName = rdr.GetString(7),
                    CountryName = rdr.IsDBNull(8) ? null : rdr.GetString(8),
                    TransitDateTime = rdr.GetDateTime(9),
                    GmtTime = rdr.IsDBNull(10) ? null : rdr.GetTimeSpan(10),
                    TimeZoneOffset = rdr.GetDecimal(11),
                    IsDst = rdr.GetBoolean(12),
                    DstWarning = rdr.GetBoolean(13)
                });
            }
            return list;
        }

        public async Task DeleteTransitAsync(int utdId)
        {
            var connStr = ConnectionHelper.GetConnectionString(_configuration, "HOROSCOPE", _logger);
            await using var conn = new SqlConnection(connStr);
            await conn.OpenAsync();

            const string sql = @"
                DECLARE @TransitUrdId INT;
                SELECT @TransitUrdId = UTD_Transit_URD_ID FROM [HOR].[tbl_HOR_UTD_UserTransitData] WHERE UTD_ID = @UtdId;
                IF @TransitUrdId IS NOT NULL
                    DELETE FROM [HOR].[tbl_HOR_URD_UserRadixData] WHERE URD_ID = @TransitUrdId AND URD_HTY_Number = 3;";

            await using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@UtdId", utdId);
            await cmd.ExecuteNonQueryAsync();
        }

        public async Task<TransitCalculationResult?> GetTransitDetailsByUrdOrUtdAsync(
            int? transitUrdId,
            int? utdId,
            int languageId)
        {
            var connStr = ConnectionHelper.GetConnectionString(_configuration, "HOROSCOPE", _logger);
            await using var conn = new SqlConnection(connStr);
            await conn.OpenAsync();

            const string hdrSql = @"
                SELECT TOP 1
                    u.UTD_ID, u.UTD_Transit_URD_ID, u.UTD_Birth_URD_ID, u.UTD_Progress_URD_ID, u.UTD_URL_ID,
                    u.UTD_TransitDateTime, u.UTD_EffectiveDate, u.UTD_GMTTime,
                    u.UTD_TimeZoneOffset, u.UTD_IsDST, u.UTD_DSTOffset, u.UTD_DstWarning,
                    ISNULL(l.URL_LocationName, ISNULL(t.URD_BirthCity, N'')) AS LocName,
                    ISNULL(l.URL_CountryName, t.URD_Country) AS CountryName
                FROM [HOR].[tbl_HOR_UTD_UserTransitData] u
                INNER JOIN [HOR].[tbl_HOR_URD_UserRadixData] t ON t.URD_ID = u.UTD_Transit_URD_ID
                LEFT JOIN [HOR].[tbl_HOR_URL_UserRadixLocations] l ON l.URL_ID = u.UTD_URL_ID
                WHERE (@UtdId IS NOT NULL AND u.UTD_ID = @UtdId)
                   OR (@UtdId IS NULL AND u.UTD_Transit_URD_ID = @TransitUrdId)
                ORDER BY u.UTD_ID DESC;";

            TransitCalculationResult? res = null;
            await using (var cmd = new SqlCommand(hdrSql, conn))
            {
                cmd.Parameters.AddWithValue("@UtdId", (object?)utdId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@TransitUrdId", (object?)transitUrdId ?? DBNull.Value);
                await using var rdr = await cmd.ExecuteReaderAsync();
                if (!await rdr.ReadAsync()) return null;
                res = new TransitCalculationResult
                {
                    UtdId = rdr.GetInt32(0),
                    TransitUrdId = rdr.GetInt32(1),
                    BirthUrdId = rdr.GetInt32(2),
                    ProgressUrdId = rdr.IsDBNull(3) ? null : rdr.GetInt32(3),
                    TransitDateTime = rdr.GetDateTime(5),
                    EffectiveDate = rdr.GetDateTime(6),
                    GmtTime = rdr.IsDBNull(7) ? TimeSpan.Zero : rdr.GetTimeSpan(7),
                    TimeZoneOffset = rdr.GetDecimal(8),
                    IsDst = rdr.GetBoolean(9),
                    DstOffset = rdr.GetDecimal(10),
                    DstWarning = rdr.GetBoolean(11),
                    Location = new RadixLocationDto
                    {
                        UrlId = rdr.IsDBNull(4) ? 0 : rdr.GetInt32(4),
                        LocationName = rdr.GetString(12),
                        CountryName = rdr.IsDBNull(13) ? null : rdr.GetString(13)
                    }
                };
            }

            var transitCusps = await LoadCuspsAsync(conn, res.TransitUrdId);
            var birthCusps = await LoadCuspsAsync(conn, res.BirthUrdId);
            var progCusps = (res.ProgressUrdId.HasValue && res.ProgressUrdId.Value > 0)
                ? await LoadCuspsAsync(conn, res.ProgressUrdId.Value)
                : new List<double>();

            const string aspSql = @"
                SELECT
                    a.UTA_CompareMode, a.UTA_Category,
                    a.UTA_Transit_APN, ISNULL(nt.APN_Name, CAST(a.UTA_Transit_APN AS NVARCHAR(20))), ISNULL(nt.APN_Symbol, ''), a.UTA_TransitLongitude,
                    ISNULL(a.UTA_AspectSymbol, ''), ISNULL(a.UTA_AspectName, ''), a.UTA_UAT_Number,
                    a.UTA_Target_APN, ISNULL(ng.APN_Name, CAST(a.UTA_Target_APN AS NVARCHAR(20))), ISNULL(ng.APN_Symbol, ''), a.UTA_TargetLongitude,
                    a.UTA_OrbDistance, a.UTA_ExactDateTime,
                    a.UTA_TransitHouse, a.UTA_TargetHouse
                FROM [HOR].[tbl_HOR_UTA_UserTransitAspects] a
                LEFT JOIN [HOR].[tbl_APN_PlanetNames] nt ON nt.APN_Number = a.UTA_Transit_APN AND nt.APN_LNG_ID = @Lng
                LEFT JOIN [HOR].[tbl_APN_PlanetNames] ng ON ng.APN_Number = a.UTA_Target_APN AND ng.APN_LNG_ID = @Lng
                WHERE a.UTA_UTD_ID = @UtdId
                ORDER BY ISNULL(a.UTA_ExactDateTime, '9999-12-31') ASC, a.UTA_OrbDistance ASC;";

            await using (var aCmd = new SqlCommand(aspSql, conn))
            {
                aCmd.Parameters.AddWithValue("@UtdId", res.UtdId);
                aCmd.Parameters.AddWithValue("@Lng", languageId);
                await using var rdr = await aCmd.ExecuteReaderAsync();
                while (await rdr.ReadAsync())
                {
                    var dto = new TransitAspectDto
                    {
                        CompareMode = rdr.GetString(0),
                        Category = rdr.GetString(1),
                        TransitApn = rdr.GetInt32(2),
                        TransitName = rdr.GetString(3),
                        TransitGlyph = rdr.GetString(4),
                        TransitLongitude = rdr.GetDecimal(5),
                        AspectSymbol = rdr.GetString(6),
                        AspectName = rdr.GetString(7),
                        UatNumber = rdr.GetInt32(8),
                        TargetApn = rdr.GetInt32(9),
                        TargetName = rdr.GetString(10),
                        TargetGlyph = rdr.GetString(11),
                        TargetLongitude = rdr.GetDecimal(12),
                        OrbDistance = rdr.GetDecimal(13),
                        ExactDateTime = rdr.IsDBNull(14) ? null : rdr.GetDateTime(14)
                    };
                    int? dbTrHouse = rdr.IsDBNull(15) ? null : rdr.GetByte(15);
                    int? dbTgHouse = rdr.IsDBNull(16) ? null : rdr.GetByte(16);
                    dto.TransitHouse = dbTrHouse ?? GetHouseNumber(dto.TransitLongitude, transitCusps);
                    if (dto.TargetApn >= 101 && dto.TargetApn <= 112)
                    {
                        dto.TargetHouse = 0;
                    }
                    else if (dbTgHouse.HasValue)
                    {
                        dto.TargetHouse = dbTgHouse.Value;
                    }
                    else if (dto.CompareMode == "T_TRANSIT")
                    {
                        dto.TargetHouse = GetHouseNumber(dto.TargetLongitude, transitCusps);
                    }
                    else if (dto.CompareMode == "T_PROG")
                    {
                        dto.TargetHouse = GetHouseNumber(dto.TargetLongitude, progCusps);
                    }
                    else
                    {
                        dto.TargetHouse = GetHouseNumber(dto.TargetLongitude, birthCusps);
                    }
                    if (dto.CompareMode == "T_TRANSIT") res.TransitTransitAspects.Add(dto);
                    else if (dto.CompareMode == "T_PROG") res.TransitProgressAspects.Add(dto);
                    else if (dto.CompareMode == "T_BIRTH") res.TransitBirthAspects.Add(dto);
                }
            }

            return res;
        }

        public async Task<TransitCalculationResult?> CalculateAndSaveTransitAsync(
            int birthUrdId,
            int? progressUrdId,
            int? urlId,
            DateTime transitLocalDateTime,
            int languageId,
            int? editUtdId = null)
        {
            if (editUtdId.HasValue && editUtdId.Value > 0)
            {
                await DeleteTransitAsync(editUtdId.Value);
            }

            var birthRadix = await _userRadixDataService.GetRadixDataByIdAsync(birthUrdId);
            if (birthRadix == null) return null;

            // 1. Resolve residence location (explicitly selected URL_ID or date-resolved fallback)
            var locations = await _locationService.GetLocationsByRadixAsync(birthUrdId);
            RadixLocationDto? location = null;
            if (urlId.HasValue && urlId.Value > 0)
            {
                location = locations.FirstOrDefault(l => l.UrlId == urlId.Value);
            }
            location ??= await _locationService.ResolveLocationForDateAsync(birthUrdId, transitLocalDateTime);
            if (location == null)
            {
                location = new RadixLocationDto
                {
                    BirthUrdId = birthUrdId,
                    WccId = birthRadix.URD_WCC_ID,
                    LocationName = birthRadix.URD_BirthCity ?? "Birth Location",
                    CountryName = birthRadix.URD_Country,
                    Region = birthRadix.URD_Region,
                    LatitudeDecimal = birthRadix.URD_Latitude_Decimal ?? 0m,
                    LongitudeDecimal = birthRadix.URD_Longitude_Decimal ?? 0m,
                    LongEw = birthRadix.URD_Long_EW ?? "E",
                    TimeZoneOffset = birthRadix.URD_TimeZone ?? 0m,
                    UseDst = true,
                    DstOffset = birthRadix.URD_DSTOffset ?? 1.00m
                };
            }

            // 2. Resolve TimeZone, DST & GMT for the exact transit date & residence location
            var tzResult = await _locationService.ResolveTimeZoneAndDstAsync(transitLocalDateTime, location);
            DateTime transitUtc = tzResult.EffectiveDate.Date.Add(tzResult.GmtTime);

            var connStr = ConnectionHelper.GetConnectionString(_configuration, "HOROSCOPE", _logger);
            await using var conn = new SqlConnection(connStr);
            await conn.OpenAsync();

            // 3. Create Transit URD row (URD_HTY_Number = 3)
            const string insertUrdSql = @"
                INSERT INTO [HOR].[tbl_HOR_URD_UserRadixData]
                (
                    URD_HTY_Number, URD_Parent_URD_ID,
                    URD_User, URD_Name, URD_MiddleName, URD_LastName,
                    URD_BirthDay, URD_BirthTime, URD_GMT,
                    URD_BirthCity, URD_Country, URD_Region,
                    URD_Latitude_DMS, URD_Lat_NS, URD_Longitude_DMS, URD_Long_EW,
                    URD_Latitude_Decimal, URD_Longitude_Decimal,
                    URD_TimeZone, URD_IsDST, URD_DSTOffset,
                    URD_HouseSystem, URD_LNG_ID, URD_WCC_ID, URD_ManualCoordinate,
                    URD_EffectiveDate, URD_WheelMode, URD_Created_Date, URD_Modified_Date
                )
                VALUES
                (
                    3, @ParentId,
                    @User, @Name, @MiddleName, @LastName,
                    @TransitDate, @TransitTime, @GmtTime,
                    @City, @Country, @Region,
                    @LatDms, @LatNs, @LonDms, @LonEw,
                    @LatDec, @LonDec,
                    @Tz, @IsDst, @DstOffset,
                    @HouseSys, @LngId, @WccId, @ManualCoord,
                    @EffectiveDate, @WheelMode, GETDATE(), GETDATE()
                );
                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            int transitUrdId;
            await using (var cmd = new SqlCommand(insertUrdSql, conn))
            {
                cmd.Parameters.AddWithValue("@ParentId", birthUrdId);
                cmd.Parameters.AddWithValue("@User", birthRadix.URD_User);
                cmd.Parameters.AddWithValue("@Name", (object?)birthRadix.URD_Name ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@MiddleName", (object?)birthRadix.URD_MiddleName ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@LastName", (object?)birthRadix.URD_LastName ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@TransitDate", transitLocalDateTime.Date);
                cmd.Parameters.AddWithValue("@TransitTime", transitLocalDateTime.TimeOfDay);
                cmd.Parameters.AddWithValue("@GmtTime", tzResult.GmtTime);
                cmd.Parameters.AddWithValue("@City", location.LocationName);
                cmd.Parameters.AddWithValue("@Country", (object?)location.CountryName ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@Region", (object?)location.Region ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@LatDms", (object?)location.LatitudeDms ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@LatNs", (object?)location.LatNs ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@LonDms", (object?)location.LongitudeDms ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@LonEw", location.LongEw);
                cmd.Parameters.AddWithValue("@LatDec", location.LatitudeDecimal);
                cmd.Parameters.AddWithValue("@LonDec", location.LongitudeDecimal);
                cmd.Parameters.AddWithValue("@Tz", tzResult.TimeZoneOffset);
                cmd.Parameters.AddWithValue("@IsDst", tzResult.IsDst ? 1 : 0);
                cmd.Parameters.AddWithValue("@DstOffset", tzResult.DstOffset);
                cmd.Parameters.AddWithValue("@HouseSys", birthRadix.URD_HouseSystem ?? 1);
                cmd.Parameters.AddWithValue("@LngId", languageId);
                cmd.Parameters.AddWithValue("@WccId", (object?)location.WccId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@ManualCoord", location.WccId.HasValue ? 0 : 1);
                cmd.Parameters.AddWithValue("@EffectiveDate", tzResult.EffectiveDate.Date);
                cmd.Parameters.AddWithValue("@WheelMode", birthRadix.URD_WheelMode > 0 ? birthRadix.URD_WheelMode : 1);

                transitUrdId = Convert.ToInt32(await cmd.ExecuteScalarAsync());
            }

            // 4. Copy user aspect type configuration from Birth Radix
            const string copyUatSql = @"
                INSERT INTO [HOR].[TBL_HOR_UAT_USERASPECTTYPE]
                (
                    UTA_URD_ID, UAT_Number, UAT_Name, UAT_Symbol, UAT_Angle,
                    UAT_Orbdefault, UAT_Active, UAT_Lng_Number, UAT_AspectType,
                    UAT_OrbRadixMajor, UAT_OrbRadixMinor
                )
                SELECT
                    @TransitUrdId, UAT_Number, UAT_Name, UAT_Symbol, UAT_Angle,
                    UAT_Orbdefault, UAT_Active, UAT_Lng_Number, UAT_AspectType,
                    UAT_OrbRadixMajor, UAT_OrbRadixMinor
                FROM [HOR].[TBL_HOR_UAT_USERASPECTTYPE]
                WHERE UTA_URD_ID = @BirthUrdId;";
            await using (var copyCmd = new SqlCommand(copyUatSql, conn))
            {
                copyCmd.Parameters.AddWithValue("@TransitUrdId", transitUrdId);
                copyCmd.Parameters.AddWithValue("@BirthUrdId", birthUrdId);
                await copyCmd.ExecuteNonQueryAsync();
            }

            // 5. Calculate & save houses for the transit location + UTC time
            var freshRadix = await _radixService.CalculateRadixAsync(new RadixRequest
            {
                BirthDateTime = transitUtc,
                CityName = location.LocationName,
                HouseSystemType = birthRadix.URD_HouseSystem ?? 1,
                LanguageId = languageId,
                IsDST = false,
                LatitudeDecimal = location.LatitudeDecimal,
                LongitudeDecimal = location.LongitudeDecimal
            });
            if (freshRadix?.Houses != null && freshRadix.Houses.Count > 0)
            {
                await _horoscopeService.SaveHousesAsync(transitUrdId, freshRadix.Houses, languageId);
            }

            // 6. Calculate & save transit planets (HTY_Number = 3)
            await using (var pCmd = new SqlCommand("[HOR].[prc_HOR_GetHoroscopePlanets]", conn))
            {
                pCmd.CommandType = CommandType.StoredProcedure;
                pCmd.CommandTimeout = 60;
                pCmd.Parameters.AddWithValue("@iMethod", "PLANETS_FULL");
                pCmd.Parameters.AddWithValue("@URD_ID", transitUrdId);
                pCmd.Parameters.AddWithValue("@HTY_Number", 3);
                pCmd.Parameters.AddWithValue("@B_Date", transitUtc.Date.ToString("yyyy-MM-dd"));
                pCmd.Parameters.AddWithValue("@B_Time", transitUtc.TimeOfDay.ToString(@"hh\:mm"));
                pCmd.Parameters.AddWithValue("@LNG", languageId);
                pCmd.Parameters.AddWithValue("@iECHO", 0);

                await using var pRdr = await pCmd.ExecuteReaderAsync();
                while (await pRdr.ReadAsync()) { }
            }

            // 7. Calculate internal Transit <-> Transit aspects in UHA
            await using (var aCmd = new SqlCommand("[HOR].[prc_HOR_GAD_GetAspectData]", conn))
            {
                aCmd.CommandType = CommandType.StoredProcedure;
                aCmd.CommandTimeout = 60;
                aCmd.Parameters.AddWithValue("@iMethod", "PLANET_ASPECTS");
                aCmd.Parameters.AddWithValue("@URD_ID", transitUrdId);
                aCmd.Parameters.AddWithValue("@Full", 1);
                aCmd.Parameters.AddWithValue("@LNG", languageId);
                await aCmd.ExecuteNonQueryAsync();
            }

            // 8. Insert linked [HOR].[tbl_HOR_UTD_UserTransitData] row
            const string insertUtdSql = @"
                INSERT INTO [HOR].[tbl_HOR_UTD_UserTransitData]
                (
                    UTD_Transit_URD_ID, UTD_Birth_URD_ID, UTD_Progress_URD_ID, UTD_URL_ID,
                    UTD_TransitDateTime, UTD_EffectiveDate, UTD_GMTTime,
                    UTD_TimeZoneOffset, UTD_IsDST, UTD_DSTOffset, UTD_DstWarning
                )
                VALUES
                (
                    @TransitUrdId, @BirthUrdId, @ProgressUrdId, @UrlId,
                    @TransitDT, @EffDate, @GmtTime,
                    @Tz, @IsDst, @DstOffset, @DstWarning
                );
                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            int utdId;
            await using (var utdCmd = new SqlCommand(insertUtdSql, conn))
            {
                utdCmd.Parameters.AddWithValue("@TransitUrdId", transitUrdId);
                utdCmd.Parameters.AddWithValue("@BirthUrdId", birthUrdId);
                utdCmd.Parameters.AddWithValue("@ProgressUrdId", (object?)progressUrdId ?? DBNull.Value);
                utdCmd.Parameters.AddWithValue("@UrlId", location.UrlId > 0 ? location.UrlId : (object)DBNull.Value);
                utdCmd.Parameters.AddWithValue("@TransitDT", transitLocalDateTime);
                utdCmd.Parameters.AddWithValue("@EffDate", tzResult.EffectiveDate.Date);
                utdCmd.Parameters.AddWithValue("@GmtTime", tzResult.GmtTime);
                utdCmd.Parameters.AddWithValue("@Tz", tzResult.TimeZoneOffset);
                utdCmd.Parameters.AddWithValue("@IsDst", tzResult.IsDst ? 1 : 0);
                utdCmd.Parameters.AddWithValue("@DstOffset", tzResult.DstOffset);
                utdCmd.Parameters.AddWithValue("@DstWarning", tzResult.DstWarning ? 1 : 0);
                utdId = Convert.ToInt32(await utdCmd.ExecuteScalarAsync());
            }

            // 9. Sample daily ephemeris across [-7 .. +7] days around transitUtc
            var dailySamples = new List<(DateTime UtcDt, DateTime LocalDt, Dictionary<int, (double Lon, double Speed)> Planets)>();
            TimeSpan localOffsetFromUtc = transitLocalDateTime - transitUtc;
            for (int d = -7; d <= 7; d++)
            {
                DateTime sampleUtc = transitUtc.AddDays(d);
                DateTime sampleLocal = sampleUtc.Add(localOffsetFromUtc);
                var planets = await _planetService.GetPlanetsFullAsync(sampleUtc.Date, sampleUtc.TimeOfDay, languageId);
                var map = planets.ToDictionary(x => x.APN_Number, x => ((double)x.Longitude_Decimal, (double)x.Speed_Decimal));
                dailySamples.Add((sampleUtc, sampleLocal, map));
            }

            var transitPositions = await LoadPositionsAsync(conn, transitUrdId, languageId, includeHouses: true);
            var birthPositions = await LoadPositionsAsync(conn, birthUrdId, languageId, includeHouses: true);
            var progPositions = (progressUrdId.HasValue && progressUrdId.Value > 0)
                ? await LoadPositionsAsync(conn, progressUrdId.Value, languageId, includeHouses: true)
                : new List<PosItem>();
            var aspectDefs = await LoadAspectDefsAsync(conn, birthUrdId, languageId);

            var ttAspects = ComputeWindowAspects("T_TRANSIT", transitPositions, transitPositions, aspectDefs, dailySamples, symmetricSelf: true);
            var tpAspects = progPositions.Count > 0
                ? ComputeWindowAspects("T_PROG", transitPositions, progPositions, aspectDefs, dailySamples, symmetricSelf: false)
                : new List<TransitAspectDto>();
            var tbAspects = ComputeWindowAspects("T_BIRTH", transitPositions, birthPositions, aspectDefs, dailySamples, symmetricSelf: false);

            var allAspects = ttAspects.Concat(tpAspects).Concat(tbAspects).ToList();
            allAspects = await EnrichExactMomentsAsync(
                conn, connStr, allAspects, dailySamples, location, birthRadix.URD_HouseSystem ?? 1,
                languageId, birthUrdId, progressUrdId, aspectDefs);
            await SaveTransitAspectsAsync(conn, utdId, allAspects);

            return new TransitCalculationResult
            {
                UtdId = utdId,
                TransitUrdId = transitUrdId,
                BirthUrdId = birthUrdId,
                ProgressUrdId = progressUrdId,
                Location = location,
                TransitDateTime = transitLocalDateTime,
                EffectiveDate = tzResult.EffectiveDate,
                GmtTime = tzResult.GmtTime,
                TimeZoneOffset = tzResult.TimeZoneOffset,
                IsDst = tzResult.IsDst,
                DstOffset = tzResult.DstOffset,
                DstWarning = tzResult.DstWarning,
                TransitTransitAspects = allAspects.Where(a => a.CompareMode == "T_TRANSIT").ToList(),
                TransitProgressAspects = allAspects.Where(a => a.CompareMode == "T_PROG").ToList(),
                TransitBirthAspects = allAspects.Where(a => a.CompareMode == "T_BIRTH").ToList()
            };
        }

        private sealed class PosItem
        {
            public int Apn { get; set; }
            public string Name { get; set; } = string.Empty;
            public string Glyph { get; set; } = string.Empty;
            public decimal Longitude { get; set; }
            public bool IsHouse { get; set; }
        }

        private sealed class AspDef
        {
            public int Number { get; set; }
            public string Name { get; set; } = string.Empty;
            public string Symbol { get; set; } = string.Empty;
            public double Angle { get; set; }
            public double Orb { get; set; }
        }

        private static async Task<List<PosItem>> LoadPositionsAsync(SqlConnection conn, int urdId, int languageId, bool includeHouses)
        {
            var items = new List<PosItem>();
            const string sql = @"
                SELECT DISTINCT
                    p.UHP_APN_Number,
                    ISNULL(n.APN_Name, CAST(p.UHP_APN_Number AS NVARCHAR(20))) AS Name,
                    ISNULL(n.APN_Symbol, '') AS Glyph,
                    p.UHP_Longitude_Decimal
                FROM [HOR].[tbl_HOR_UHP_UserHoroscopePlanets] p
                LEFT JOIN [HOR].[tbl_APN_PlanetNames] n
                    ON n.APN_Number = p.UHP_APN_Number AND n.APN_LNG_ID = @Lng
                WHERE p.UHP_URD_ID = @UrdId
                  AND p.UHP_APN_Number < 100
                ORDER BY p.UHP_APN_Number;";
            await using (var cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@UrdId", urdId);
                cmd.Parameters.AddWithValue("@Lng", languageId);
                await using var rdr = await cmd.ExecuteReaderAsync();
                while (await rdr.ReadAsync())
                {
                    items.Add(new PosItem
                    {
                        Apn = rdr.GetInt32(0),
                        Name = rdr.GetString(1),
                        Glyph = rdr.GetString(2),
                        Longitude = rdr.GetDecimal(3),
                        IsHouse = false
                    });
                }
            }

            if (includeHouses)
            {
                const string hSql = @"
                    SELECT
                        100 + h.UHR_House_Number AS Apn,
                        ISNULL(n.APN_Name, CONCAT('H', h.UHR_House_Number)) AS Name,
                        ISNULL(n.APN_Symbol, '') AS Glyph,
                        h.UHR_Longitude_Decimal
                    FROM [HOR].[tbl_HOR_UHR_UserHoroscopeRadix] h
                    LEFT JOIN [HOR].[tbl_APN_PlanetNames] n
                        ON n.APN_Number = (100 + h.UHR_House_Number) AND n.APN_LNG_ID = @Lng
                    WHERE h.UHR_URD_ID = @UrdId
                      AND h.UHR_House_Number IN (1, 10)
                    ORDER BY h.UHR_House_Number;";
                await using var hCmd = new SqlCommand(hSql, conn);
                hCmd.Parameters.AddWithValue("@UrdId", urdId);
                hCmd.Parameters.AddWithValue("@Lng", languageId);
                await using var hRdr = await hCmd.ExecuteReaderAsync();
                while (await hRdr.ReadAsync())
                {
                    items.Add(new PosItem
                    {
                        Apn = hRdr.GetInt32(0),
                        Name = hRdr.GetString(1),
                        Glyph = hRdr.GetString(2),
                        Longitude = hRdr.GetDecimal(3),
                        IsHouse = true
                    });
                }
            }

            return items;
        }

        private static async Task<List<AspDef>> LoadAspectDefsAsync(SqlConnection conn, int birthUrdId, int languageId)
        {
            var list = new List<AspDef>();
            const string sql = @"
                SELECT DISTINCT
                    u.UAT_Number,
                    ISNULL(l.UAT_Name, u.UAT_Name) AS AspName,
                    u.UAT_Symbol,
                    CAST(u.UAT_Angle AS FLOAT) AS Angle,
                    CAST(ISNULL(NULLIF(u.UAT_OrbRadixMajor, 0), u.UAT_Orbdefault) AS FLOAT) AS Orb
                FROM [HOR].[TBL_HOR_UAT_USERASPECTTYPE] u
                LEFT JOIN [HOR].[TBL_HOR_UAT_USERASPECTTYPE] l
                    ON l.UTA_URD_ID = u.UTA_URD_ID AND l.UAT_Number = u.UAT_Number AND l.UAT_Lng_Number = @Lng
                WHERE u.UTA_URD_ID = @BirthUrdId
                  AND u.UAT_Active = 1
                ORDER BY u.UAT_Number;";
            await using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@BirthUrdId", birthUrdId);
            cmd.Parameters.AddWithValue("@Lng", languageId);
            await using var rdr = await cmd.ExecuteReaderAsync();
            while (await rdr.ReadAsync())
            {
                list.Add(new AspDef
                {
                    Number = rdr.GetInt32(0),
                    Name = rdr.IsDBNull(1) ? string.Empty : rdr.GetString(1),
                    Symbol = rdr.IsDBNull(2) ? string.Empty : rdr.GetString(2),
                    Angle = rdr.GetDouble(3),
                    Orb = Math.Min(rdr.GetDouble(4), 3.0)
                });
            }
            return list;
        }

        private static double NormalizeSigned180(double deg)
        {
            double d = ((deg % 360.0) + 360.0) % 360.0;
            return d > 180.0 ? d - 360.0 : d;
        }

        private static double SignedDeltaToAspect(double lonA, double lonB, double angle)
        {
            if (angle == 0.0 || angle == 180.0)
                return NormalizeSigned180(lonA - (lonB + angle));
            double dPlus = NormalizeSigned180(lonA - (lonB + angle));
            double dMinus = NormalizeSigned180(lonA - (lonB - angle));
            return Math.Abs(dPlus) <= Math.Abs(dMinus) ? dPlus : dMinus;
        }

        /// <summary>
        /// Evaluates aspects across the [-7 .. +7] day window around the transit date/time,
        /// testing +angle and -angle separately so branch switches never create false crossings.
        /// </summary>
        private static List<TransitAspectDto> ComputeWindowAspects(
            string compareMode,
            List<PosItem> transitItems,
            List<PosItem> targetItems,
            List<AspDef> aspectDefs,
            List<(DateTime UtcDt, DateTime LocalDt, Dictionary<int, (double Lon, double Speed)> Planets)> dailySamples,
            bool symmetricSelf)
        {
            var result = new List<TransitAspectDto>();

            foreach (var tr in transitItems)
            {
                if (tr.IsHouse) continue;

                foreach (var tg in targetItems)
                {
                    if (symmetricSelf && (tg.IsHouse || tg.Apn <= tr.Apn)) continue;

                    foreach (var def in aspectDefs)
                    {
                        double[] signedAngles = (def.Angle == 0.0 || def.Angle == 180.0)
                            ? new[] { def.Angle }
                            : new[] { def.Angle, -def.Angle };

                        foreach (var sAngle in signedAngles)
                        {
                            for (int i = 0; i < dailySamples.Count - 1; i++)
                            {
                                if (!dailySamples[i].Planets.TryGetValue(tr.Apn, out var p1)) continue;
                                if (!dailySamples[i + 1].Planets.TryGetValue(tr.Apn, out var np1)) continue;
                                double lon1 = p1.Lon;
                                double nextLon1 = np1.Lon;

                                double lon2 = symmetricSelf
                                    ? (dailySamples[i].Planets.TryGetValue(tg.Apn, out var p2) ? p2.Lon : (double)tg.Longitude)
                                    : (double)tg.Longitude;
                                double nextLon2 = symmetricSelf
                                    ? (dailySamples[i + 1].Planets.TryGetValue(tg.Apn, out var np2) ? np2.Lon : (double)tg.Longitude)
                                    : (double)tg.Longitude;

                                double delta = NormalizeSigned180(lon1 - (lon2 + sAngle));
                                double nextDelta = NormalizeSigned180(nextLon1 - (nextLon2 + sAngle));

                                if (((delta <= 0 && nextDelta >= 0) || (delta >= 0 && nextDelta <= 0)) &&
                                    Math.Abs(delta - nextDelta) < 40.0)
                                {
                                    double frac = Math.Abs(delta - nextDelta) > 1e-9
                                        ? Math.Abs(delta) / Math.Abs(delta - nextDelta)
                                        : 0.5;
                                    DateTime exactDt = dailySamples[i].LocalDt.AddDays(frac);

                                    result.Add(new TransitAspectDto
                                    {
                                        CompareMode = compareMode,
                                        Category = tg.IsHouse ? "P_H" : "P_P",
                                        TransitApn = tr.Apn,
                                        TransitName = tr.Name,
                                        TransitGlyph = tr.Glyph,
                                        TransitLongitude = tr.Longitude,
                                        AspectSymbol = def.Symbol,
                                        AspectName = def.Name,
                                        UatNumber = def.Number,
                                        SignedAngle = sAngle,
                                        WindowStartUtc = dailySamples[i].UtcDt,
                                        WindowEndUtc = dailySamples[i + 1].UtcDt,
                                        SampleIndex = i,
                                        DeltaStart = delta,
                                        DeltaEnd = nextDelta,
                                        TargetApn = tg.Apn,
                                        TargetName = tg.Name,
                                        TargetGlyph = tg.Glyph,
                                        TargetLongitude = tg.Longitude,
                                        OrbDistance = 0.0000m,
                                        ExactDateTime = exactDt
                                    });
                                }
                            }
                        }
                    }
                }
            }

            return result
                .OrderBy(a => a.ExactDateTime ?? DateTime.MaxValue)
                .ThenBy(a => a.TransitApn)
                .ToList();
        }

        private static async Task<List<double>> LoadCuspsAsync(SqlConnection conn, int urdId)
        {
            var cusps = new List<double>();
            const string sql = @"
                SELECT UHR_House_Number, UHR_Longitude_Decimal
                FROM [HOR].[tbl_HOR_UHR_UserHoroscopeRadix]
                WHERE UHR_URD_ID = @UrdId AND UHR_House_Number BETWEEN 1 AND 12
                ORDER BY UHR_House_Number;";
            await using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@UrdId", urdId);
            await using var rdr = await cmd.ExecuteReaderAsync();
            while (await rdr.ReadAsync())
            {
                cusps.Add((double)rdr.GetDecimal(1));
            }
            return cusps;
        }

        private static int GetHouseNumber(decimal longitude, List<double> cusps)
        {
            if (cusps == null || cusps.Count < 12) return 0;
            double lon = (((double)longitude % 360.0) + 360.0) % 360.0;
            for (int i = 0; i < 12; i++)
            {
                double c1 = ((cusps[i] % 360.0) + 360.0) % 360.0;
                double c2 = ((cusps[(i + 1) % 12] % 360.0) + 360.0) % 360.0;
                if (c1 <= c2)
                {
                    if (lon >= c1 && lon < c2) return i + 1;
                }
                else
                {
                    if (lon >= c1 || lon < c2) return i + 1;
                }
            }
            return 1;
        }

        private static double HermiteLon(double p0, double v0, double p1, double v1, double u)
        {
            double diff = NormalizeSigned180(p1 - p0);
            double p1Unwrapped = p0 + diff;
            double u2 = u * u;
            double u3 = u2 * u;
            double h00 = 2.0 * u3 - 3.0 * u2 + 1.0;
            double h10 = u3 - 2.0 * u2 + u;
            double h01 = -2.0 * u3 + 3.0 * u2;
            double h11 = u3 - u2;
            double val = h00 * p0 + h10 * v0 + h01 * p1Unwrapped + h11 * v1;
            return ((val % 360.0) + 360.0) % 360.0;
        }

        private async Task<List<TransitAspectDto>> EnrichExactMomentsAsync(
            SqlConnection conn,
            string connStr,
            List<TransitAspectDto> aspects,
            List<(DateTime UtcDt, DateTime LocalDt, Dictionary<int, (double Lon, double Speed)> Planets)> dailySamples,
            RadixLocationDto location,
            int houseSystemType,
            int languageId,
            int birthUrdId,
            int? progressUrdId,
            List<AspDef> aspectDefs)
        {
            var verified = new List<TransitAspectDto>();
            if (aspects.Count == 0) return verified;

            var birthCusps = await LoadCuspsAsync(conn, birthUrdId);
            var progCusps = (progressUrdId.HasValue && progressUrdId.Value > 0)
                ? await LoadCuspsAsync(conn, progressUrdId.Value)
                : new List<double>();
            var angleLookup = aspectDefs.ToDictionary(d => d.Number, d => d.Angle);

            // 1. Resolve exact crossing time in pure C# via 16-step bisection on Hermite cubic ephemeris (< 1ms total)
            var candidates = new List<(TransitAspectDto Aspect, DateTime KeyUtc)>();
            foreach (var a in aspects)
            {
                if (!a.ExactDateTime.HasValue || !angleLookup.ContainsKey(a.UatNumber))
                    continue;

                int idx = a.SampleIndex;
                if (idx < 0 || idx >= dailySamples.Count - 1)
                    continue;

                var s0 = dailySamples[idx].Planets;
                var s1 = dailySamples[idx + 1].Planets;
                if (!s0.TryGetValue(a.TransitApn, out var p1a) || !s1.TryGetValue(a.TransitApn, out var p1b))
                    continue;

                bool isTT = (a.CompareMode == "T_TRANSIT");
                (double Lon, double Speed) p2a = default, p2b = default;
                if (isTT && (!s0.TryGetValue(a.TargetApn, out p2a) || !s1.TryGetValue(a.TargetApn, out p2b)))
                    continue;

                double sAngle = a.SignedAngle;
                double EvalAtU(double u, out double trLonOut, out double tgLonOut)
                {
                    trLonOut = HermiteLon(p1a.Lon, p1a.Speed, p1b.Lon, p1b.Speed, u);
                    tgLonOut = isTT
                        ? HermiteLon(p2a.Lon, p2a.Speed, p2b.Lon, p2b.Speed, u)
                        : (double)a.TargetLongitude;
                    return NormalizeSigned180(trLonOut - (tgLonOut + sAngle));
                }

                double uLo = 0.0, uHi = 1.0;
                double dLo = EvalAtU(uLo, out _, out _);
                double uMid = 0.5;
                for (int step = 0; step < 16; step++)
                {
                    uMid = 0.5 * (uLo + uHi);
                    double dMid = EvalAtU(uMid, out _, out _);
                    if ((dLo <= 0 && dMid >= 0) || (dLo >= 0 && dMid <= 0))
                    {
                        uHi = uMid;
                    }
                    else
                    {
                        uLo = uMid;
                        dLo = dMid;
                    }
                }

                DateTime exactUtc = dailySamples[idx].UtcDt.AddTicks((long)((dailySamples[idx + 1].UtcDt - dailySamples[idx].UtcDt).Ticks * uMid));
                DateTime keyUtc = new DateTime(exactUtc.Year, exactUtc.Month, exactUtc.Day, exactUtc.Hour, exactUtc.Minute, 0);
                double uKey = Math.Clamp((keyUtc - dailySamples[idx].UtcDt).TotalDays, 0.0, 1.0);
                double finalDelta = EvalAtU(uKey, out double trLonVal, out double tgLonVal);
                double finalOrb = Math.Abs(finalDelta);
                if (finalOrb > 0.25)
                    continue;

                a.TransitLongitude = Math.Round((decimal)trLonVal, 8);
                if (isTT)
                    a.TargetLongitude = Math.Round((decimal)tgLonVal, 8);
                a.OrbDistance = Math.Round((decimal)finalOrb, 4);
                candidates.Add((a, keyUtc));
            }

            if (candidates.Count == 0) return verified;

            // 2. Fetch house cusps for unique exact UTC minutes in parallel (up to 8 concurrent SQL calls)
            var uniqueUtcMoments = candidates.Select(c => c.KeyUtc).Distinct().ToList();
            var cuspMap = new System.Collections.Concurrent.ConcurrentDictionary<DateTime, List<double>>();
            using (var sem = new System.Threading.SemaphoreSlim(8))
            {
                var tasks = uniqueUtcMoments.Select(async keyUtc =>
                {
                    await sem.WaitAsync();
                    try
                    {
                        var cList = new List<double>();
                        await using var pConn = new SqlConnection(connStr);
                        await pConn.OpenAsync();
                        await using var hCmd = new SqlCommand("[HOR].[prc_HOR_GHD_GetHoroscopeData]", pConn)
                        {
                            CommandType = CommandType.StoredProcedure
                        };
                        hCmd.Parameters.AddWithValue("@iMethod", "RADIX");
                        hCmd.Parameters.AddWithValue("@B_Day", keyUtc.Date);
                        hCmd.Parameters.AddWithValue("@B_Time", keyUtc.TimeOfDay);
                        hCmd.Parameters.AddWithValue("@Lat", location.LatitudeDecimal);
                        hCmd.Parameters.AddWithValue("@Long", location.LongitudeDecimal);
                        hCmd.Parameters.AddWithValue("@HouseSystemType", houseSystemType);
                        hCmd.Parameters.AddWithValue("@LNG", languageId);
                        await using var hRdr = await hCmd.ExecuteReaderAsync();
                        while (await hRdr.ReadAsync())
                        {
                            cList.Add((double)hRdr.GetDecimal(hRdr.GetOrdinal("Longitude")));
                        }
                        cuspMap[keyUtc] = cList;
                    }
                    finally
                    {
                        sem.Release();
                    }
                });
                await Task.WhenAll(tasks);
            }

            // 3. Resolve timezone/DST offset (cached per local day+hour) & assign houses
            var tzOffsetCache = new Dictionary<(DateTime Date, int Hour), double>();
            TimeSpan defaultUtcOffset = location.TimeZoneOffset != 0m
                ? TimeSpan.FromHours((double)location.TimeZoneOffset)
                : TimeSpan.Zero;

            async Task<double> GetTotalOffsetHoursAsync(DateTime approxLocal)
            {
                if (!location.UseDst)
                    return (double)location.TimeZoneOffset;

                var key = (approxLocal.Date, approxLocal.Hour);
                if (tzOffsetCache.TryGetValue(key, out double cached))
                    return cached;

                var tz = await _locationService.ResolveTimeZoneAndDstAsync(approxLocal, location);
                double hrs = (double)tz.TimeZoneOffset + (tz.IsDst ? (double)tz.DstOffset : 0.0);
                tzOffsetCache[key] = hrs;
                return hrs;
            }

            foreach (var (a, keyUtc) in candidates)
            {
                var cusps = cuspMap.TryGetValue(keyUtc, out var c) ? c : new List<double>();
                DateTime approxLocal = keyUtc.Add(defaultUtcOffset);
                double totalOffsetHours = await GetTotalOffsetHoursAsync(approxLocal);
                DateTime bestLocal = keyUtc.AddHours(totalOffsetHours);
                bestLocal = new DateTime(bestLocal.Year, bestLocal.Month, bestLocal.Day, bestLocal.Hour, bestLocal.Minute, 0);

                a.ExactDateTime = bestLocal;
                a.TransitHouse = GetHouseNumber(a.TransitLongitude, cusps);

                if (a.CompareMode == "T_TRANSIT")
                {
                    if (a.TargetApn >= 101 && a.TargetApn <= 112)
                    {
                        int hIdx = a.TargetApn - 101;
                        if (hIdx >= 0 && hIdx < cusps.Count)
                            a.TargetLongitude = (decimal)cusps[hIdx];
                        a.TargetHouse = 0;
                    }
                    else
                    {
                        a.TargetHouse = GetHouseNumber(a.TargetLongitude, cusps);
                    }
                }
                else if (a.TargetApn >= 101 && a.TargetApn <= 112)
                {
                    a.TargetHouse = 0;
                }
                else if (a.CompareMode == "T_PROG")
                {
                    a.TargetHouse = GetHouseNumber(a.TargetLongitude, progCusps);
                }
                else
                {
                    a.TargetHouse = GetHouseNumber(a.TargetLongitude, birthCusps);
                }

                verified.Add(a);
            }

            return verified;
        }

        private static async Task SaveTransitAspectsAsync(SqlConnection conn, int utdId, List<TransitAspectDto> aspects)
        {
            if (aspects.Count == 0) return;

            using var dt = new DataTable();
            dt.Columns.Add("UTA_UTD_ID", typeof(int));
            dt.Columns.Add("UTA_CompareMode", typeof(string));
            dt.Columns.Add("UTA_Category", typeof(string));
            dt.Columns.Add("UTA_Transit_APN", typeof(int));
            dt.Columns.Add("UTA_Target_APN", typeof(int));
            dt.Columns.Add("UTA_UAT_Number", typeof(int));
            dt.Columns.Add("UTA_AspectSymbol", typeof(string));
            dt.Columns.Add("UTA_AspectName", typeof(string));
            dt.Columns.Add("UTA_TransitLongitude", typeof(decimal));
            dt.Columns.Add("UTA_TargetLongitude", typeof(decimal));
            dt.Columns.Add("UTA_OrbDistance", typeof(decimal));
            dt.Columns.Add("UTA_ExactDateTime", typeof(DateTime));
            dt.Columns.Add("UTA_TransitHouse", typeof(byte));
            dt.Columns.Add("UTA_TargetHouse", typeof(byte));

            foreach (var a in aspects)
            {
                dt.Rows.Add(
                    utdId,
                    a.CompareMode,
                    a.Category,
                    a.TransitApn,
                    a.TargetApn,
                    a.UatNumber,
                    a.AspectSymbol,
                    a.AspectName,
                    a.TransitLongitude,
                    a.TargetLongitude,
                    a.OrbDistance,
                    a.ExactDateTime.HasValue ? (object)a.ExactDateTime.Value : DBNull.Value,
                    (byte)a.TransitHouse,
                    (byte)a.TargetHouse);
            }

            using var bulk = new SqlBulkCopy(conn);
            bulk.DestinationTableName = "[HOR].[tbl_HOR_UTA_UserTransitAspects]";
            foreach (DataColumn col in dt.Columns)
                bulk.ColumnMappings.Add(col.ColumnName, col.ColumnName);
            await bulk.WriteToServerAsync(dt);
        }
    }
}
