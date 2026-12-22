// =============================================================================
// Created: 2025-02-01
// File: Chart_v2.cshtml.cs  
// Purpose: NEW D3.js-based horoscope chart with SQL-generated JSON
// =============================================================================

using MCA_HOROSCOPE_CS.Models;
using MCA_HOROSCOPE_CS.Services;
using MCA_Shared.HELPERS;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Data.SqlClient;
using System.Data;

namespace MCA_HOROSCOPE_CS.Pages.HOROSCOPE
{
    public class Chart_v2Model : PageModel
    {
        private readonly UserRadixDataService _userRadixDataService;
        private readonly IConfiguration _configuration;
        private readonly ILogger<Chart_v2Model> _logger;

        public UserRadixData? RadixData { get; set; }
        public List<UserRadixData> SavedRadixList { get; set; } = new();
        public string? ErrorMessage { get; set; }
        public string? SuccessMessage { get; set; }

        // ✅ D3 Chart data as JSON (direct from SQL SP)
        public string ChartDataJson { get; set; } = "{}";

        public Chart_v2Model(
            UserRadixDataService userRadixDataService,
            IConfiguration configuration,
            ILogger<Chart_v2Model> logger)
        {
            _userRadixDataService = userRadixDataService;
            _configuration = configuration;
            _logger = logger;
        }

        public async Task OnGetAsync(int? urdId = null)
        {
            try
            {
                var userName = User.Identity?.Name;
                if (string.IsNullOrEmpty(userName))
                {
                    ErrorMessage = "U moet ingelogd zijn.";
                    return;
                }

                SavedRadixList = await _userRadixDataService.GetAllUserRadixDataAsync(userName);

                UserRadixData? targetRadix = null;
                if (urdId.HasValue)
                {
                    targetRadix = await _userRadixDataService.GetRadixDataByIdAsync(urdId.Value);
                    if (targetRadix == null || !MCA_Shared.HELPERS.SecurityHelper.CanAccessRadix(User, targetRadix.URD_User))
                    {
                        ErrorMessage = "Radix niet gevonden.";
                        return;
                    }
                }
                else
                {
                    targetRadix = await _userRadixDataService.GetLatestUserRadixDataAsync(userName);
                }

                if (targetRadix == null)
                {
                    ErrorMessage = "Geen radix data. Ga naar Calculate.";
                    return;
                }

                RadixData = targetRadix;

                // ✅ Get D3-ready JSON from SQL
                ChartDataJson = await GetChartDataJsonFromSql(targetRadix.URD_ID);

                var displayName = !string.IsNullOrEmpty(targetRadix.URD_Name) 
                    ? targetRadix.URD_Name 
                    : targetRadix.URD_LastName ?? "Onbekend";

                SuccessMessage = $"D3 Chart voor {displayName}";
                _logger.LogInformation("D3 Chart loaded: URD_ID={UrdId}", targetRadix.URD_ID);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading D3 chart");
                ErrorMessage = $"Fout: {ex.Message}";
            }
        }

        private async Task<string> GetChartDataJsonFromSql(int urdId)
        {
            var connStr = ConnectionHelper.GetHoroscopeConnectionString(_configuration, _logger);
            using var conn = new SqlConnection(connStr);
            await conn.OpenAsync();

            using var cmd = new SqlCommand("HOR.prc_HOR_GetChart_D3", conn);
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.AddWithValue("@iMethod", "RADIX_CIRCLE_JSON");
            cmd.Parameters.AddWithValue("@URD_ID", urdId);
            cmd.Parameters.AddWithValue("@LNG", 2);
            cmd.Parameters.AddWithValue("@iECHO", 0);

            var result = await cmd.ExecuteScalarAsync();
            var json = result?.ToString() ?? "[]";

            _logger.LogInformation("Chart JSON loaded: {Length} chars, URD_ID={UrdId}", json.Length, urdId);

            return json;
        }
    }
}
