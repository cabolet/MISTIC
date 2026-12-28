// =============================================================================
// Version     : 01.01.064
// File        : RadixLocationService.cs
// Location    : /Services/RadixLocationService.cs
// Description : Manages residence/travel locations per Birth Radix (URL),
//               date-based location resolution, and dynamic TimeZone/DST/GMT
//               calculation via [HOR].[prc_CBD_CalcBirthDateTime].
// =============================================================================

using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using MCA_Shared.HELPERS;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace MCA_HOROSCOPE_CS.Services
{
    public class RadixLocationDto
    {
        public int UrlId { get; set; }
        public int BirthUrdId { get; set; }
        public int? WccId { get; set; }
        public string LocationName { get; set; } = string.Empty;
        public string? CountryName { get; set; }
        public string? Region { get; set; }
        public string? LatitudeDms { get; set; }
        public string? LatNs { get; set; }
        public string? LongitudeDms { get; set; }
        public string LongEw { get; set; } = "E";
        public decimal LatitudeDecimal { get; set; }
        public decimal LongitudeDecimal { get; set; }
        public decimal TimeZoneOffset { get; set; }
        public bool UseDst { get; set; } = true;
        public decimal DstOffset { get; set; } = 1.00m;
        public DateTime? ValidFromDate { get; set; }
        public bool IsBirthLocation { get; set; }
        public bool IsDefault { get; set; }
        public string? Notes { get; set; }
    }

    public class ResolvedTimeZoneDstResult
    {
        public decimal TimeZoneOffset { get; set; }
        public bool IsDst { get; set; }
        public decimal DstOffset { get; set; }
        public TimeSpan GmtTime { get; set; }
        public DateTime EffectiveDate { get; set; }
        public bool DstWarning { get; set; }
    }

    public class RadixLocationService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<RadixLocationService> _logger;

        public RadixLocationService(
            IConfiguration configuration,
            ILogger<RadixLocationService> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public async Task<List<RadixLocationDto>> GetLocationsByRadixAsync(int birthUrdId)
        {
            var list = new List<RadixLocationDto>();
            var connStr = ConnectionHelper.GetConnectionString(_configuration, "HOROSCOPE", _logger);
            await using var conn = new SqlConnection(connStr);
            await conn.OpenAsync();

            await using var cmd = new SqlCommand("[HOR].[prc_HOR_URL_UserRadixLocations]", conn)
            {
                CommandType = CommandType.StoredProcedure
            };
            cmd.Parameters.AddWithValue("@iMethod", "GET_BY_RADIX");
            cmd.Parameters.AddWithValue("@URL_Birth_URD_ID", birthUrdId);

            await using var rdr = await cmd.ExecuteReaderAsync();
            while (await rdr.ReadAsync())
            {
                list.Add(MapLocation(rdr));
            }
            return list;
        }

        public async Task<RadixLocationDto?> ResolveLocationForDateAsync(int birthUrdId, DateTime targetDateTime)
        {
            var connStr = ConnectionHelper.GetConnectionString(_configuration, "HOROSCOPE", _logger);
            await using var conn = new SqlConnection(connStr);
            await conn.OpenAsync();

            await using var cmd = new SqlCommand("[HOR].[prc_HOR_URL_UserRadixLocations]", conn)
            {
                CommandType = CommandType.StoredProcedure
            };
            cmd.Parameters.AddWithValue("@iMethod", "RESOLVE_FOR_DATE");
            cmd.Parameters.AddWithValue("@URL_Birth_URD_ID", birthUrdId);
            cmd.Parameters.AddWithValue("@TargetDateTime", targetDateTime);

            await using var rdr = await cmd.ExecuteReaderAsync();
            if (await rdr.ReadAsync())
            {
                return MapLocation(rdr);
            }
            return null;
        }

        public async Task<int> SaveLocationAsync(RadixLocationDto dto, bool isUpdate)
        {
            var connStr = ConnectionHelper.GetConnectionString(_configuration, "HOROSCOPE", _logger);
            await using var conn = new SqlConnection(connStr);
            await conn.OpenAsync();

            await using var cmd = new SqlCommand("[HOR].[prc_HOR_URL_UserRadixLocations]", conn)
            {
                CommandType = CommandType.StoredProcedure
            };
            cmd.Parameters.AddWithValue("@iMethod", isUpdate ? "UPDATE" : "INSERT");
            cmd.Parameters.AddWithValue("@URL_ID", isUpdate ? dto.UrlId : (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@URL_Birth_URD_ID", dto.BirthUrdId);
            cmd.Parameters.AddWithValue("@URL_WCC_ID", (object?)dto.WccId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@URL_LocationName", dto.LocationName);
            cmd.Parameters.AddWithValue("@URL_CountryName", (object?)dto.CountryName ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@URL_Region", (object?)dto.Region ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@URL_Latitude_DMS", (object?)dto.LatitudeDms ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@URL_Lat_NS", (object?)dto.LatNs ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@URL_Longitude_DMS", (object?)dto.LongitudeDms ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@URL_Long_EW", dto.LongEw);
            cmd.Parameters.AddWithValue("@URL_Latitude_Decimal", dto.LatitudeDecimal);
            cmd.Parameters.AddWithValue("@URL_Longitude_Decimal", dto.LongitudeDecimal);
            cmd.Parameters.AddWithValue("@URL_TimeZoneOffset", dto.TimeZoneOffset);
            cmd.Parameters.AddWithValue("@URL_UseDST", dto.UseDst ? 1 : 0);
            cmd.Parameters.AddWithValue("@URL_DSTOffset", dto.DstOffset);
            cmd.Parameters.AddWithValue("@URL_ValidFromDate", (object?)dto.ValidFromDate ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@URL_IsDefault", dto.IsDefault ? 1 : 0);
            cmd.Parameters.AddWithValue("@URL_Notes", (object?)dto.Notes ?? DBNull.Value);

            var result = await cmd.ExecuteScalarAsync();
            return (result != null && result != DBNull.Value) ? Convert.ToInt32(result) : dto.UrlId;
        }

        public async Task DeleteLocationAsync(int birthUrdId, int urlId)
        {
            var connStr = ConnectionHelper.GetConnectionString(_configuration, "HOROSCOPE", _logger);
            await using var conn = new SqlConnection(connStr);
            await conn.OpenAsync();

            await using var cmd = new SqlCommand("[HOR].[prc_HOR_URL_UserRadixLocations]", conn)
            {
                CommandType = CommandType.StoredProcedure
            };
            cmd.Parameters.AddWithValue("@iMethod", "DELETE");
            cmd.Parameters.AddWithValue("@URL_ID", urlId);
            cmd.Parameters.AddWithValue("@URL_Birth_URD_ID", birthUrdId);
            await cmd.ExecuteNonQueryAsync();
        }

        public async Task SetDefaultLocationAsync(int birthUrdId, int urlId)
        {
            var connStr = ConnectionHelper.GetConnectionString(_configuration, "HOROSCOPE", _logger);
            await using var conn = new SqlConnection(connStr);
            await conn.OpenAsync();

            await using var cmd = new SqlCommand("[HOR].[prc_HOR_URL_UserRadixLocations]", conn)
            {
                CommandType = CommandType.StoredProcedure
            };
            cmd.Parameters.AddWithValue("@iMethod", "SET_DEFAULT");
            cmd.Parameters.AddWithValue("@URL_ID", urlId);
            cmd.Parameters.AddWithValue("@URL_Birth_URD_ID", birthUrdId);
            await cmd.ExecuteNonQueryAsync();
        }

        /// <summary>
        /// Resolves the TimeZone offset, DST flag/offset, GMT time and EffectiveDate for a specific
        /// local date/time and residence location. Falls back to GMT-only (DST = 0) with DstWarning = true
        /// if no WCC_ID / DST history is available.
        /// </summary>
        public async Task<ResolvedTimeZoneDstResult> ResolveTimeZoneAndDstAsync(
            DateTime localDateTime,
            RadixLocationDto location)
        {
            decimal tzOffset = location.TimeZoneOffset;
            bool isDst = false;
            decimal dstOffset = 0.00m;
            bool dstWarning = false;

            var connStr = ConnectionHelper.GetConnectionString(_configuration, "HOROSCOPE", _logger);
            await using var conn = new SqlConnection(connStr);
            await conn.OpenAsync();

            if (!location.UseDst)
            {
                // User explicitly disabled DST for this location
                isDst = false;
                dstOffset = 0.00m;
            }
            else if (location.WccId.HasValue && location.WccId.Value > 0)
            {
                try
                {
                    await using var tzCmd = new SqlCommand("[HOR].[prc_CBD_CalcBirthDateTime]", conn)
                    {
                        CommandType = CommandType.StoredProcedure
                    };
                    tzCmd.Parameters.AddWithValue("@iMethod", "GET_TIMEZONE");
                    tzCmd.Parameters.AddWithValue("@BirthDate", localDateTime.Date);
                    tzCmd.Parameters.AddWithValue("@BirthTime", localDateTime.TimeOfDay);
                    tzCmd.Parameters.AddWithValue("@TimeZoneOffset", location.TimeZoneOffset);
                    tzCmd.Parameters.AddWithValue("@IsDST", 0);
                    tzCmd.Parameters.AddWithValue("@DSTOffset", location.DstOffset);
                    tzCmd.Parameters.AddWithValue("@Long_EW", location.LongEw);
                    tzCmd.Parameters.AddWithValue("@WCC_ID", location.WccId.Value);
                    tzCmd.Parameters.AddWithValue("@DateFormat", "YYYY-MM-DD");
                    tzCmd.Parameters.AddWithValue("@iEcho", 0);

                    await using var rdr = await tzCmd.ExecuteReaderAsync();
                    if (await rdr.ReadAsync())
                    {
                        tzOffset = rdr.IsDBNull(rdr.GetOrdinal("TimeZoneOffset"))
                            ? location.TimeZoneOffset
                            : rdr.GetDecimal(rdr.GetOrdinal("TimeZoneOffset"));
                        isDst = !rdr.IsDBNull(rdr.GetOrdinal("IsDST")) && rdr.GetBoolean(rdr.GetOrdinal("IsDST"));
                        dstOffset = rdr.IsDBNull(rdr.GetOrdinal("DSTOffset"))
                            ? (isDst ? location.DstOffset : 0.00m)
                            : rdr.GetDecimal(rdr.GetOrdinal("DSTOffset"));
                    }
                    else
                    {
                        dstWarning = true;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "GET_TIMEZONE failed for WCC_ID {WccId} on {Date}; using GMT only.", location.WccId, localDateTime);
                    dstWarning = true;
                    isDst = false;
                    dstOffset = 0.00m;
                }
            }
            else
            {
                // Manual location without WCC_ID: no DST lookup available -> use GMT only + warning
                dstWarning = true;
                isDst = false;
                dstOffset = 0.00m;
            }

            // Calculate exact GMT time and EffectiveDate via prc_CBD_CalcBirthDateTime (GET_GMT)
            TimeSpan gmtTime = localDateTime.TimeOfDay;
            DateTime effectiveDate = localDateTime.Date;
            try
            {
                await using var gmtCmd = new SqlCommand("[HOR].[prc_CBD_CalcBirthDateTime]", conn)
                {
                    CommandType = CommandType.StoredProcedure
                };
                gmtCmd.Parameters.AddWithValue("@iMethod", "GET_GMT");
                gmtCmd.Parameters.AddWithValue("@BirthDate", localDateTime.Date);
                gmtCmd.Parameters.AddWithValue("@BirthTime", localDateTime.TimeOfDay);
                gmtCmd.Parameters.AddWithValue("@TimeZoneOffset", tzOffset);
                gmtCmd.Parameters.AddWithValue("@IsDST", isDst ? 1 : 0);
                gmtCmd.Parameters.AddWithValue("@DSTOffset", isDst ? dstOffset : 0.00m);
                gmtCmd.Parameters.AddWithValue("@Long_EW", location.LongEw);
                gmtCmd.Parameters.AddWithValue("@WCC_ID", (object?)location.WccId ?? DBNull.Value);
                gmtCmd.Parameters.AddWithValue("@DateFormat", "YYYY-MM-DD");
                gmtCmd.Parameters.AddWithValue("@iEcho", 0);

                await using var rdr = await gmtCmd.ExecuteReaderAsync();
                if (await rdr.ReadAsync())
                {
                    string gmtStr = rdr.GetString(rdr.GetOrdinal("GMTTime"));
                    if (TimeSpan.TryParse(gmtStr, out var parsedGmt))
                        gmtTime = parsedGmt;
                    effectiveDate = rdr.GetDateTime(rdr.GetOrdinal("EffectiveDate"));
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "GET_GMT failed; falling back to arithmetic UTC conversion.");
                double totalOffsetHours = (double)tzOffset + (isDst ? (double)dstOffset : 0.0);
                DateTime utcDt = localDateTime.AddHours(-totalOffsetHours);
                gmtTime = utcDt.TimeOfDay;
                effectiveDate = utcDt.Date;
            }

            return new ResolvedTimeZoneDstResult
            {
                TimeZoneOffset = tzOffset,
                IsDst = isDst,
                DstOffset = isDst ? dstOffset : 0.00m,
                GmtTime = gmtTime,
                EffectiveDate = effectiveDate,
                DstWarning = dstWarning
            };
        }

        private static RadixLocationDto MapLocation(SqlDataReader rdr)
        {
            return new RadixLocationDto
            {
                UrlId = rdr.GetInt32(rdr.GetOrdinal("URL_ID")),
                BirthUrdId = rdr.GetInt32(rdr.GetOrdinal("URL_Birth_URD_ID")),
                WccId = rdr.IsDBNull(rdr.GetOrdinal("URL_WCC_ID")) ? null : rdr.GetInt32(rdr.GetOrdinal("URL_WCC_ID")),
                LocationName = rdr.GetString(rdr.GetOrdinal("URL_LocationName")),
                CountryName = rdr.IsDBNull(rdr.GetOrdinal("URL_CountryName")) ? null : rdr.GetString(rdr.GetOrdinal("URL_CountryName")),
                Region = rdr.IsDBNull(rdr.GetOrdinal("URL_Region")) ? null : rdr.GetString(rdr.GetOrdinal("URL_Region")),
                LatitudeDms = rdr.IsDBNull(rdr.GetOrdinal("URL_Latitude_DMS")) ? null : rdr.GetString(rdr.GetOrdinal("URL_Latitude_DMS")),
                LatNs = rdr.IsDBNull(rdr.GetOrdinal("URL_Lat_NS")) ? null : rdr.GetString(rdr.GetOrdinal("URL_Lat_NS")),
                LongitudeDms = rdr.IsDBNull(rdr.GetOrdinal("URL_Longitude_DMS")) ? null : rdr.GetString(rdr.GetOrdinal("URL_Longitude_DMS")),
                LongEw = rdr.IsDBNull(rdr.GetOrdinal("URL_Long_EW")) ? "E" : rdr.GetString(rdr.GetOrdinal("URL_Long_EW")),
                LatitudeDecimal = rdr.GetDecimal(rdr.GetOrdinal("URL_Latitude_Decimal")),
                LongitudeDecimal = rdr.GetDecimal(rdr.GetOrdinal("URL_Longitude_Decimal")),
                TimeZoneOffset = rdr.GetDecimal(rdr.GetOrdinal("URL_TimeZoneOffset")),
                UseDst = rdr.GetBoolean(rdr.GetOrdinal("URL_UseDST")),
                DstOffset = rdr.GetDecimal(rdr.GetOrdinal("URL_DSTOffset")),
                ValidFromDate = rdr.IsDBNull(rdr.GetOrdinal("URL_ValidFromDate")) ? null : rdr.GetDateTime(rdr.GetOrdinal("URL_ValidFromDate")),
                IsBirthLocation = rdr.GetBoolean(rdr.GetOrdinal("URL_IsBirthLocation")),
                IsDefault = rdr.GetBoolean(rdr.GetOrdinal("URL_IsDefault")),
                Notes = rdr.IsDBNull(rdr.GetOrdinal("URL_Notes")) ? null : rdr.GetString(rdr.GetOrdinal("URL_Notes"))
            };
        }
    }
}
