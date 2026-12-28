// =============================================================================
// Version     : 01.01.064
// File        : ProgressionCalculator.cshtml.cs
// Location    : /Pages/CALENDAR/ProgressionCalculator.cshtml.cs
// Summary     : Razor Pages PageModel for the progression date calculator.
//               Loads birth data from the active radix horoscope, defaults
//               Gieles Method to true, calculates the progression date, and
//               persists progression radices (URD_HTY_Number = 2) with houses,
//               planets, and aspects in MCA_HOROSCOPE_CS.
// =============================================================================

using System.Data;
using MCA_HOROSCOPE_CS.Models;
using MCA_HOROSCOPE_CS.Services;
using MCA_HOROSCOPE_SC.Models;
using MCA_Shared.HELPERS;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace MCA_HOROSCOPE_CS.Pages.CALENDAR
{
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public class ProgressionCalculatorModel(
        IProgressionService progressionService,
        UserRadixDataService userRadixDataService,
        RadixService radixService,
        HoroscopeService horoscopeService,
        RadixLocationService radixLocationService,
        AdminHelper adminHelper,
        MCA_Shared.Services.LcmService lcmService,
        IConfiguration configuration,
        ILogger<ProgressionCalculatorModel> logger) : PageModel
    {
        public Dictionary<(int CardId, int LabelNumber), string> LcmLabels { get; set; } = new();

        public string GetLabel(int cardId, int labelNumber)
            => MCA_Shared.Services.LcmService.GetLabel(LcmLabels, cardId, labelNumber);

        private async Task LoadLcmLabelsAsync()
        {
            int lngId = MCA_Shared.Services.LcmService.ResolveLanguageId(HttpContext);
            LcmLabels = await lcmService.GetLabelsForFormAsync(1, 7, lngId);
            Input.Header = GetLabel(21, 2);
        }

        [BindProperty]
        public ProgressionDateViewModel Input { get; set; } = new();

        public List<CreatedProgressEntry> CreatedProgressEntries { get; set; } = new();

        public List<YearMonthDay> Years { get; set; } = new();
        public List<YearMonthDay> CalculateYears { get; set; } = new();
        public List<YearMonthDay> Months { get; set; } = new();
        public List<YearMonthDay> Days { get; set; } = new();

        public class CreatedProgressEntry
        {
            public int UrdId { get; set; }
            public int CalculateForYear { get; set; }
            public int Age { get; set; }
            public bool GielesMethod { get; set; }
            public DateTime CalculatedDate { get; set; }
            public string CalculatedTimeGmt { get; set; } = "12:00:00";
        }

        public async Task<IActionResult> OnGetAsync(int? urdId = null)
        {
            await LoadLcmLabelsAsync();
            Input.GielesCheck = true;

            await LoadActiveRadixBirthDataAsync(urdId);
            if (string.IsNullOrWhiteSpace(Input.CalculatedTimeGmt))
                Input.CalculatedTimeGmt = Input.BirthTime;

            await LoadSavedProgressEntriesAsync();
            await PopulateDropdownsAsync();

            if (IsValidDate(Input.BirthYearInt, Input.BirthMonthInt, Input.BirthDayInt))
            {
                try
                {
                    var birthDate = new DateTime(Input.BirthYearInt, Input.BirthMonthInt, Input.BirthDayInt);
                    Input.CalculatedDate = await progressionService.CalculateProgressionDateAsync(
                        birthDate,
                        Input.CalculateForYearInt,
                        Input.GielesCheck);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Error calculating initial progression date");
                }
            }

            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            await LoadLcmLabelsAsync();
            await LoadSavedProgressEntriesAsync();

            if (!ModelState.IsValid)
            {
                await PopulateDropdownsAsync();
                return Page();
            }

            try
            {
                if (!IsValidDate(Input.BirthYearInt, Input.BirthMonthInt, Input.BirthDayInt))
                {
                    ModelState.AddModelError("", GetLabel(21, 10));
                    await PopulateDropdownsAsync();
                    return Page();
                }

                var birthDate = new DateTime(Input.BirthYearInt, Input.BirthMonthInt, Input.BirthDayInt);
                Input.CalculatedDate = await progressionService.CalculateProgressionDateAsync(
                    birthDate,
                    Input.CalculateForYearInt,
                    Input.GielesCheck);

                await PopulateDropdownsAsync();
                return Page();
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error calculating progression date");
                ModelState.AddModelError("", $"{GetLabel(21, 11)} ({ex.Message})");
                await PopulateDropdownsAsync();
                return Page();
            }
        }

        public async Task<IActionResult> OnPostCreateProgressAsync()
        {
            await LoadLcmLabelsAsync();

            if (!IsValidDate(Input.BirthYearInt, Input.BirthMonthInt, Input.BirthDayInt))
            {
                ModelState.AddModelError("", GetLabel(21, 10));
                await LoadSavedProgressEntriesAsync();
                await PopulateDropdownsAsync();
                return Page();
            }

            try
            {
                var birthDate = new DateTime(Input.BirthYearInt, Input.BirthMonthInt, Input.BirthDayInt);
                Input.CalculatedDate = await progressionService.CalculateProgressionDateAsync(
                    birthDate,
                    Input.CalculateForYearInt,
                    Input.GielesCheck);

                if (Input.CalculatedDate.HasValue && Input.ActiveUrdId.HasValue && Input.ActiveUrdId.Value > 0)
                {
                    await SaveProgressHoroscopeAsync(
                        Input.ActiveUrdId.Value,
                        Input.CalculateForYearInt,
                        Input.GielesCheck,
                        Input.CalculatedDate.Value,
                        Input.CalculatedTimeGmt);
                }

                await LoadSavedProgressEntriesAsync();
                await PopulateDropdownsAsync();
                return Page();
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error creating progress horoscope entry");
                ModelState.AddModelError("", $"{GetLabel(21, 11)} ({ex.Message})");
                await LoadSavedProgressEntriesAsync();
                await PopulateDropdownsAsync();
                return Page();
            }
        }

        public async Task<IActionResult> OnPostDeleteProgressAsync(int deleteUrdId)
        {
            await LoadLcmLabelsAsync();

            try
            {
                var userName = User.Identity?.Name;
                if (deleteUrdId > 0 && !string.IsNullOrEmpty(userName))
                {
                    var connStr = ConnectionHelper.GetConnectionString(configuration, "HOROSCOPE", logger);
                    using var connection = new SqlConnection(connStr);
                    await connection.OpenAsync();

                    const string delSql = @"
                        DELETE FROM [HOR].[tbl_HOR_URD_UserRadixData]
                        WHERE URD_ID = @UrdId
                          AND URD_User = @User
                          AND URD_HTY_Number = 2;";

                    using var delCmd = new SqlCommand(delSql, connection);
                    delCmd.Parameters.AddWithValue("@UrdId", deleteUrdId);
                    delCmd.Parameters.AddWithValue("@User", userName);
                    await delCmd.ExecuteNonQueryAsync();
                }

                if (IsValidDate(Input.BirthYearInt, Input.BirthMonthInt, Input.BirthDayInt))
                {
                    var birthDate = new DateTime(Input.BirthYearInt, Input.BirthMonthInt, Input.BirthDayInt);
                    Input.CalculatedDate = await progressionService.CalculateProgressionDateAsync(
                        birthDate,
                        Input.CalculateForYearInt,
                        Input.GielesCheck);
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error deleting progression horoscope URD_ID={UrdId}", deleteUrdId);
                ModelState.AddModelError("", GetLabel(21, 11));
            }

            await LoadSavedProgressEntriesAsync();
            await PopulateDropdownsAsync();
            return Page();
        }

        private async Task SaveProgressHoroscopeAsync(
            int parentUrdId,
            int calculateYear,
            bool gielesMethod,
            DateTime calculatedDate,
            string? gmtTimeInput)
        {
            var parentRadix = await userRadixDataService.GetRadixDataByIdAsync(parentUrdId);
            if (parentRadix == null) return;

            TimeSpan calcGmt = TimeSpan.TryParse(gmtTimeInput, out var parsedTs)
                ? parsedTs
                : (parentRadix.URD_GMT ?? parentRadix.URD_BirthTime ?? new TimeSpan(12, 0, 0));

            // Resolve residence location and dynamic GMT/DST for this progression date
            string? effCity = parentRadix.URD_BirthCity;
            string? effCountry = parentRadix.URD_Country;
            string? effRegion = parentRadix.URD_Region;
            string? effLatDms = parentRadix.URD_Latitude_DMS;
            string? effLatNs = parentRadix.URD_Lat_NS;
            string? effLonDms = parentRadix.URD_Longitude_DMS;
            string? effLonEw = parentRadix.URD_Long_EW;
            decimal? effLatDec = parentRadix.URD_Latitude_Decimal;
            decimal? effLonDec = parentRadix.URD_Longitude_Decimal;
            decimal? effTz = parentRadix.URD_TimeZone;
            bool effIsDst = parentRadix.URD_IsDST;
            decimal? effDstOffset = parentRadix.URD_DSTOffset;
            int? effWccId = parentRadix.URD_WCC_ID;
            bool effManualCoord = parentRadix.URD_ManualCoordinate;

            TimeSpan localProgTime = parentRadix.URD_BirthTime ?? calcGmt;
            DateTime localProgDateTime = calculatedDate.Date.Add(localProgTime);
            var resolvedLoc = await radixLocationService.ResolveLocationForDateAsync(parentUrdId, localProgDateTime);
            if (resolvedLoc != null)
            {
                effCity = resolvedLoc.LocationName;
                effCountry = resolvedLoc.CountryName ?? effCountry;
                effRegion = resolvedLoc.Region ?? effRegion;
                effLatDms = resolvedLoc.LatitudeDms ?? effLatDms;
                effLatNs = resolvedLoc.LatNs ?? effLatNs;
                effLonDms = resolvedLoc.LongitudeDms ?? effLonDms;
                effLonEw = resolvedLoc.LongEw;
                effLatDec = resolvedLoc.LatitudeDecimal;
                effLonDec = resolvedLoc.LongitudeDecimal;
                effWccId = resolvedLoc.WccId;
                effManualCoord = !resolvedLoc.WccId.HasValue;

                var tzResolved = await radixLocationService.ResolveTimeZoneAndDstAsync(localProgDateTime, resolvedLoc);
                effTz = tzResolved.TimeZoneOffset;
                effIsDst = tzResolved.IsDst;
                effDstOffset = tzResolved.DstOffset;
                calcGmt = tzResolved.GmtTime;
            }

            int languageId = MCA_Shared.Services.LcmService.ResolveLanguageId(HttpContext);
            var connStr = ConnectionHelper.GetConnectionString(configuration, "HOROSCOPE", logger);

            using var connection = new SqlConnection(connStr);
            await connection.OpenAsync();

            // Prevent duplicate identical progression rows for the same parent radix
            const string dupSql = @"
                SELECT TOP 1 URD_ID
                FROM [HOR].[tbl_HOR_URD_UserRadixData]
                WHERE URD_Parent_URD_ID = @ParentId
                  AND URD_HTY_Number = 2
                  AND URD_CalculateYear = @CalcYear
                  AND ISNULL(URD_GielesMethod, 0) = @Gieles
                  AND URD_BirthDay = @CalcDate
                  AND URD_GMT = @CalcGmt;";

            using (var dupCmd = new SqlCommand(dupSql, connection))
            {
                dupCmd.Parameters.AddWithValue("@ParentId", parentUrdId);
                dupCmd.Parameters.AddWithValue("@CalcYear", calculateYear);
                dupCmd.Parameters.AddWithValue("@Gieles", gielesMethod ? 1 : 0);
                dupCmd.Parameters.AddWithValue("@CalcDate", calculatedDate.Date);
                dupCmd.Parameters.AddWithValue("@CalcGmt", calcGmt);
                var existing = await dupCmd.ExecuteScalarAsync();
                if (existing != null && existing != DBNull.Value)
                {
                    return;
                }
            }

            const string insertSql = @"
                INSERT INTO [HOR].[tbl_HOR_URD_UserRadixData]
                (
                    URD_HTY_Number, URD_Parent_URD_ID, URD_CalculateYear, URD_GielesMethod,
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
                    2, @ParentId, @CalcYear, @Gieles,
                    @User, @Name, @MiddleName, @LastName,
                    @CalcDate, @CalcGmt, @CalcGmt,
                    @BirthCity, @Country, @Region,
                    @LatDms, @LatNs, @LonDms, @LonEw,
                    @LatDec, @LonDec,
                    @Tz, @IsDst, @DstOffset,
                    @HouseSys, @LngId, @WccId, @ManualCoord,
                    @EffectiveDate, @WheelMode, GETDATE(), GETDATE()
                );
                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            int newUrdId;
            using (var insCmd = new SqlCommand(insertSql, connection))
            {
                insCmd.Parameters.AddWithValue("@ParentId", parentUrdId);
                insCmd.Parameters.AddWithValue("@CalcYear", calculateYear);
                insCmd.Parameters.AddWithValue("@Gieles", gielesMethod ? 1 : 0);
                insCmd.Parameters.AddWithValue("@User", parentRadix.URD_User);
                insCmd.Parameters.AddWithValue("@Name", (object?)parentRadix.URD_Name ?? DBNull.Value);
                insCmd.Parameters.AddWithValue("@MiddleName", (object?)parentRadix.URD_MiddleName ?? DBNull.Value);
                insCmd.Parameters.AddWithValue("@LastName", (object?)parentRadix.URD_LastName ?? DBNull.Value);
                insCmd.Parameters.AddWithValue("@CalcDate", calculatedDate.Date);
                insCmd.Parameters.AddWithValue("@CalcGmt", calcGmt);
                insCmd.Parameters.AddWithValue("@BirthCity", (object?)effCity ?? DBNull.Value);
                insCmd.Parameters.AddWithValue("@Country", (object?)effCountry ?? DBNull.Value);
                insCmd.Parameters.AddWithValue("@Region", (object?)effRegion ?? DBNull.Value);
                insCmd.Parameters.AddWithValue("@LatDms", (object?)effLatDms ?? DBNull.Value);
                insCmd.Parameters.AddWithValue("@LatNs", (object?)effLatNs ?? DBNull.Value);
                insCmd.Parameters.AddWithValue("@LonDms", (object?)effLonDms ?? DBNull.Value);
                insCmd.Parameters.AddWithValue("@LonEw", (object?)effLonEw ?? DBNull.Value);
                insCmd.Parameters.AddWithValue("@LatDec", (object?)effLatDec ?? DBNull.Value);
                insCmd.Parameters.AddWithValue("@LonDec", (object?)effLonDec ?? DBNull.Value);
                insCmd.Parameters.AddWithValue("@Tz", (object?)effTz ?? DBNull.Value);
                insCmd.Parameters.AddWithValue("@IsDst", effIsDst);
                insCmd.Parameters.AddWithValue("@DstOffset", (object?)effDstOffset ?? DBNull.Value);
                insCmd.Parameters.AddWithValue("@HouseSys", (object?)parentRadix.URD_HouseSystem ?? 1);
                insCmd.Parameters.AddWithValue("@LngId", (object?)parentRadix.URD_LNG_ID ?? languageId);
                insCmd.Parameters.AddWithValue("@WccId", (object?)effWccId ?? DBNull.Value);
                insCmd.Parameters.AddWithValue("@ManualCoord", effManualCoord ? 1 : 0);
                int effDay = Math.Min(parentRadix.URD_BirthDay.Day, DateTime.DaysInMonth(calculateYear, parentRadix.URD_BirthDay.Month));
                insCmd.Parameters.AddWithValue("@EffectiveDate", new DateTime(calculateYear, parentRadix.URD_BirthDay.Month, effDay));
                insCmd.Parameters.AddWithValue("@WheelMode", parentRadix.URD_WheelMode > 0 ? parentRadix.URD_WheelMode : 1);

                newUrdId = Convert.ToInt32(await insCmd.ExecuteScalarAsync());
            }

            DateTime calcGmtDateTime = calculatedDate.Date.Add(calcGmt);

            // 1. Calculate & save houses
            if (effLatDec.HasValue && effLonDec.HasValue)
            {
                var freshRadix = await radixService.CalculateRadixAsync(new RadixRequest
                {
                    BirthDateTime = calcGmtDateTime,
                    CityName = effCity ?? string.Empty,
                    HouseSystemType = parentRadix.URD_HouseSystem ?? 1,
                    LanguageId = languageId,
                    IsDST = false,
                    LatitudeDecimal = effLatDec,
                    LongitudeDecimal = effLonDec
                });
                if (freshRadix?.Houses != null && freshRadix.Houses.Count > 0)
                {
                    await horoscopeService.SaveHousesAsync(newUrdId, freshRadix.Houses, languageId);
                }
            }

            // 2. Calculate & save planets (HTY_Number = 2)
            using (var pCmd = new SqlCommand("[HOR].[prc_HOR_GetHoroscopePlanets]", connection))
            {
                pCmd.CommandType = CommandType.StoredProcedure;
                pCmd.CommandTimeout = 60;
                pCmd.Parameters.AddWithValue("@iMethod", "PLANETS_FULL");
                pCmd.Parameters.AddWithValue("@URD_ID", newUrdId);
                pCmd.Parameters.AddWithValue("@HTY_Number", 2);
                pCmd.Parameters.AddWithValue("@B_Date", calcGmtDateTime.Date.ToString("yyyy-MM-dd"));
                pCmd.Parameters.AddWithValue("@B_Time", calcGmtDateTime.TimeOfDay.ToString(@"hh\:mm"));
                pCmd.Parameters.AddWithValue("@LNG", languageId);
                pCmd.Parameters.AddWithValue("@iECHO", 0);

                using var reader = await pCmd.ExecuteReaderAsync();
                while (await reader.ReadAsync()) { }
            }

            // 3. Calculate & save aspects
            using (var aCmd = new SqlCommand("[HOR].[prc_HOR_GAD_GetAspectData]", connection))
            {
                aCmd.CommandType = CommandType.StoredProcedure;
                aCmd.CommandTimeout = 60;
                aCmd.Parameters.AddWithValue("@iMethod", "PLANET_ASPECTS");
                aCmd.Parameters.AddWithValue("@URD_ID", newUrdId);
                aCmd.Parameters.AddWithValue("@Full", 1);
                aCmd.Parameters.AddWithValue("@LNG", languageId);
                await aCmd.ExecuteNonQueryAsync();
            }
        }

        private async Task LoadSavedProgressEntriesAsync()
        {
            CreatedProgressEntries = new();
            if (!Input.ActiveUrdId.HasValue || Input.ActiveUrdId.Value <= 0)
                return;

            try
            {
                var connStr = ConnectionHelper.GetConnectionString(configuration, "HOROSCOPE", logger);
                using var connection = new SqlConnection(connStr);
                await connection.OpenAsync();

                const string sql = @"
                    SELECT URD_ID, URD_CalculateYear, URD_GielesMethod, URD_BirthDay, URD_GMT
                    FROM [HOR].[tbl_HOR_URD_UserRadixData]
                    WHERE URD_Parent_URD_ID = @ParentId
                      AND URD_HTY_Number = 2
                    ORDER BY URD_CalculateYear DESC, URD_ID DESC;";

                using var cmd = new SqlCommand(sql, connection);
                cmd.Parameters.AddWithValue("@ParentId", Input.ActiveUrdId.Value);

                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    int calcYear = reader.IsDBNull(1) ? DateTime.Now.Year : reader.GetInt32(1);
                    bool gieles = !reader.IsDBNull(2) && reader.GetBoolean(2);
                    DateTime calcDate = reader.GetDateTime(3);
                    TimeSpan gmt = reader.IsDBNull(4) ? new TimeSpan(12, 0, 0) : reader.GetTimeSpan(4);

                    CreatedProgressEntries.Add(new CreatedProgressEntry
                    {
                        UrdId = reader.GetInt32(0),
                        CalculateForYear = calcYear,
                        Age = Math.Max(0, calcYear - Input.BirthYearInt),
                        GielesMethod = gieles,
                        CalculatedDate = calcDate,
                        CalculatedTimeGmt = gmt.ToString(@"hh\:mm\:ss")
                    });
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error loading saved progression entries");
            }
        }

        private async Task LoadActiveRadixBirthDataAsync(int? urdId)
        {
            try
            {
                var userName = User.Identity?.Name;
                if (!string.IsNullOrEmpty(userName))
                {
                    var radixList = await userRadixDataService.GetAllUserRadixDataAsync(userName);
                    if (radixList.Any())
                    {
                        int? effectiveUrdId = urdId;
                        if (!effectiveUrdId.HasValue && int.TryParse(Request.Cookies["MCA_ActiveUrdId"], out int cookieUrdId))
                        {
                            effectiveUrdId = cookieUrdId;
                        }

                        var activeRadix = effectiveUrdId.HasValue
                            ? radixList.FirstOrDefault(r => r.URD_ID == effectiveUrdId.Value)
                            : radixList.FirstOrDefault();

                        activeRadix ??= radixList.First();

                        Input.ActiveUrdId = activeRadix.URD_ID;
                        Input.ActiveLat = activeRadix.URD_Latitude_Decimal;
                        Input.ActiveLon = activeRadix.URD_Longitude_Decimal;
                        string fullName = string.Join(" ", new[] { activeRadix.URD_Name, activeRadix.URD_MiddleName, activeRadix.URD_LastName }
                            .Where(s => !string.IsNullOrWhiteSpace(s)));
                        string gmtText = (activeRadix.URD_GMT ?? activeRadix.URD_BirthTime)?.ToString(@"hh\:mm\:ss") ?? "12:00:00";
                        string timeText = activeRadix.URD_BirthTime?.ToString(@"hh\:mm\:ss") ?? "12:00:00";
                        Input.ActiveRadixLabel = $"{fullName} ({activeRadix.URD_BirthDay:dd-MM-yyyy} {timeText})";

                        Input.BirthYear = activeRadix.URD_BirthDay.Year.ToString();
                        Input.BirthMonth = activeRadix.URD_BirthDay.Month.ToString();
                        Input.BirthDay = activeRadix.URD_BirthDay.Day.ToString();
                        Input.BirthTime = gmtText;
                        Input.CalculateForYear = DateTime.Now.Year.ToString();
                        return;
                    }
                }

                await LoadUserBirthDateAsync();
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error loading active radix birth date");
                await LoadUserBirthDateAsync();
            }
        }

        private async Task LoadUserBirthDateAsync()
        {
            try
            {
                var userIdClaim = User.FindFirst("AccountID")?.Value;
                if (int.TryParse(userIdClaim, out int userId))
                {
                    var profile = await adminHelper.GetProfileItemAsync(userId);
                    if (profile?.KBP_Birthday != null && profile.KBP_Birthday is DateTime birthDate)
                    {
                        Input.BirthYear = birthDate.Year.ToString();
                        Input.BirthMonth = birthDate.Month.ToString();
                        Input.BirthDay = birthDate.Day.ToString();
                        Input.BirthTime = "12:00:00";
                        Input.CalculateForYear = DateTime.Now.Year.ToString();
                        return;
                    }
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error loading user birth date from profile");
            }

            Input.BirthYear = DateTime.Now.Year.ToString();
            Input.BirthMonth = DateTime.Now.Month.ToString();
            Input.BirthDay = "1";
            Input.BirthTime = "12:00:00";
            Input.CalculateForYear = DateTime.Now.Year.ToString();
        }

        private async Task PopulateDropdownsAsync()
        {
            int birthYear = Input.BirthYearInt;
            Years = await progressionService.GetYearsAsync(birthYear, null);
            CalculateYears = await progressionService.GetYearsAsync(DateTime.Now.Year, birthYear);
            Months = await progressionService.GetMonthsAsync(Input.BirthYearInt, Input.BirthMonthInt);
            Days = await progressionService.GetDaysAsync(Input.BirthYearInt, Input.BirthMonthInt);
        }

        private bool IsValidDate(int year, int month, int day)
        {
            try
            {
                _ = new DateTime(year, month, day);
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
