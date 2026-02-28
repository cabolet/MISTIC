using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Data;
using System.Text;
using System.Text.Json;
using MCA_Shared.HELPERS;
using Microsoft.AspNetCore.Http;

namespace MCA_HOROSCOPE_CS.Pages.HOROSCOPE
{
    public class Chart_v3Model : PageModel
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<Chart_v3Model> _logger;

        public Chart_v3Model(IConfiguration configuration, ILogger<Chart_v3Model> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public string ChartDataJson { get; set; }

        public async Task OnGetAsync(int urdId = 2)
        {
            try
            {
                int langId = HttpContext.Session.GetInt32("LanguageID") ?? 1;
                string huizenRawJson = "[]";
                string planetenRawJson = "[]";

                var connStr = ConnectionHelper.GetHoroscopeConnectionString(_configuration, _logger);
                using (var conn = new SqlConnection(connStr))
                {
                    await conn.OpenAsync();

                    using (var cmdHouses = new SqlCommand("HOR.prc_HOR_GetChart_D3", conn))
                    {
                        cmdHouses.CommandType = CommandType.StoredProcedure;
                        cmdHouses.Parameters.AddWithValue("@iMethod", "RADIX_CIRCLE_JSON");
                        cmdHouses.Parameters.AddWithValue("@URD_ID", urdId);
                        cmdHouses.Parameters.AddWithValue("@LNG", langId);
                        cmdHouses.Parameters.AddWithValue("@iECHO", 0);

                        var sb = new StringBuilder();
                        using (var reader = await cmdHouses.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                sb.Append(reader.GetValue(0).ToString());
                            }
                        }
                        huizenRawJson = sb.Length > 0 ? sb.ToString() : "[]";
                    }

                    using (var cmdPlanets = new SqlCommand("HOR.prc_HOR_GetChart_D3", conn))
                    {
                        cmdPlanets.CommandType = CommandType.StoredProcedure;
                        cmdPlanets.Parameters.AddWithValue("@iMethod", "PLANETS_JSON");
                        cmdPlanets.Parameters.AddWithValue("@URD_ID", urdId);
                        cmdPlanets.Parameters.AddWithValue("@LNG", langId);
                        cmdPlanets.Parameters.AddWithValue("@iECHO", 0);

                        var result = await cmdPlanets.ExecuteScalarAsync();
                        planetenRawJson = result?.ToString() ?? "[]";
                    }
                }

                var huizenObject = JsonSerializer.Deserialize<List<JsonElement>>(huizenRawJson);
                var planetenObject = JsonSerializer.Deserialize<object>(planetenRawJson);

                double ascVal = 0;
                if (huizenObject != null && huizenObject.Count > 0)
                {
                    if (huizenObject[0].TryGetProperty("long", out JsonElement prop))
                        ascVal = prop.GetDouble();
                }

                var finalData = new { ascendant = ascVal, cusps = huizenObject, planets = planetenObject };
                ChartDataJson = JsonSerializer.Serialize(finalData);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Fout in Astro-Chart data prep");
                ChartDataJson = "{\"error\": \"Data fail\", \"cusps\": [], \"planets\": []}";
            }
        }
    }
}