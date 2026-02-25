using MCA_Shared.HELPERS;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace MCA_Shared.Pages
{
    public class DiagnosticsModel : PageModel
    {
        private readonly IConfiguration _config;

        public DiagnosticsModel(IConfiguration config)
        {
            _config = config;
        }

        // We voegen = string.Empty toe om de build-warnings op te lossen
        public string MachineName { get; private set; } = string.Empty;
        public string SelectedKey { get; private set; } = string.Empty;
        public string ConnectionString { get; private set; } = string.Empty;
        public string StatusMessage { get; private set; } = string.Empty;
        public string BackendInfo { get; private set; } = string.Empty;
        public string BackendClass { get; private set; } = string.Empty;

        public void OnGet()
        {
            MachineName = Environment.MachineName;

            try
            {
                // ✅ Geef de _config mee als eerste parameter!
                ConnectionString = ConnectionHelper.GetConnectionString(_config, "KABALLA");

                SelectedKey = $"KABALLA op {MachineName}";

                using (var conn = new SqlConnection(ConnectionString))
                {
                    conn.Open();
                    StatusMessage = $"✅ Succesvol verbonden met: {conn.DataSource}";
                }
            }
            catch (Exception ex)
            {
                // Als de helper een error gooit (bijv. key niet gevonden), vangen we die hier op
                StatusMessage = $"❌ Fout: {ex.Message}";
                ConnectionString = "GEEN VERBINDING";
            }

            // Backend indicator logic (aangepast aan je huidige omgeving)
            if (MachineName == "W11-Mike-10")
            {
                BackendInfo = "🟦 Den Haag Environment Detected";
                BackendClass = "connection-denhaag";
            }
            else
            {
                BackendInfo = $"🟩 Local Environment Detected ({MachineName})";
                BackendClass = "connection-local";
            }
        }
    }
}