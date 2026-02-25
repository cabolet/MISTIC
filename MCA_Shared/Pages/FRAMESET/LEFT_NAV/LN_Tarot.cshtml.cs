using MCA_Shared.HELPERS;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace MCA_Kaballa_CS.Pages.FRAMESET.LEFT_NAV
{
    public class LN_TAROTModel : PageModel
    {
        private readonly IConfiguration _config;
        private readonly ILogger<LN_TAROTModel> _logger;

        public LN_TAROTModel(IConfiguration config, ILogger<LN_TAROTModel> logger)
        {
            _config = config;
            _logger = logger;
        }

        // This is what LN_TAROT.cshtml binds to: Model.LeftNavTarot
        public TarotSign? LeftNavTarot { get; private set; }

        public class TarotSign
        {
            public string Name { get; set; } = string.Empty;
            public string Image { get; set; } = string.Empty;
            public string Description { get; set; } = string.Empty;
        }

        public async Task OnGetAsync()
        {
            // Values are set in Kaballa Calc PageModel via Session
            var sum = HttpContext.Session.GetInt32("LastKaballaSum");
            var lng = HttpContext.Session.GetInt32("LastLanguageId") ?? 1;

            if (sum.HasValue)
            {
                await LoadTarotSignAsync(sum.Value, lng);
                ViewData["SwitchLeftNavToTarot"] = true;
            }
            else
            {
                ViewData["SwitchLeftNavToTarot"] = false;
            }
        }

        private async Task LoadTarotSignAsync(int kabNumber, int languageId)
        {
            string connStr = ConnectionHelper.GetConnectionString(_config, "KABALLA");
            string sql = $@"
                SELECT TAS_Name, TAS_TarotImage, TAS_Description
                FROM MCA_KABALLA.KAB.tbl_KAB_TAS_TarotSign
                WHERE TAS_KAB_Number = {kabNumber}
                  AND TAS_LNG_ID = {languageId}";

            using var conn = new SqlConnection(connStr);
            using var cmd = new SqlCommand(sql, conn);
            await conn.OpenAsync();

            using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                LeftNavTarot = new TarotSign
                {
                    Name = reader["TAS_Name"]?.ToString() ?? string.Empty,
                    Image = reader["TAS_TarotImage"]?.ToString() ?? string.Empty,
                    Description = reader["TAS_Description"]?.ToString() ?? string.Empty
                };

                // Push values into ViewData so LN_TAROT.cshtml can also use them
                ViewData["TarotSignName"] = LeftNavTarot.Name;
                ViewData["TarotSignImage"] = LeftNavTarot.Image;
                ViewData["TarotSignDescription"] = LeftNavTarot.Description;
            }
        }
    }
}

