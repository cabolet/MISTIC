using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System.Data;

namespace MCA_Shared.Pages.Logon
{
    public class Logon_NewAccountModel : PageModel
    {
        private readonly IConfiguration _configuration;

        public Logon_NewAccountModel(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        [BindProperty] public string Email { get; set; } = string.Empty;
        [BindProperty] public string Password { get; set; } = string.Empty;

        public void OnGet()
        {
            // EIS: Velden leegmaken zodra de pagina wordt aangeroepen
            Email = string.Empty;
            Password = string.Empty;
            ModelState.Clear();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            string machineName = Environment.MachineName;
            string? connectionString = _configuration.GetSection($"ConnectionStrings:{machineName}:KABALLA").Value;

            try
            {
                using (SqlConnection conn = new(connectionString))
                {
                    await conn.OpenAsync();
                    using (SqlCommand cmd = new("KAB.prc_KAB_KAP_KaballaProfile", conn))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.Parameters.AddWithValue("@iMethod", "KAB_LOGON_NEWACCOUNT");
                        cmd.Parameters.AddWithValue("@iEmail", Email);
                        cmd.Parameters.AddWithValue("@iPassword", Password);

                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            if (await reader.ReadAsync())
                            {
                                // Let op: De kolomnaam is nu 'Email/Account'
                                string emailAccount = reader["Email/Account"].ToString() ?? "";
                                string dbMessage = reader.GetString(reader.GetOrdinal("Message"));
                                int responseActionID = reader.GetInt32(reader.GetOrdinal("ResponseActionID"));

                                // Logica: Als de actie geslaagd is (bijv. ID 1), redirecten naar logon
                                // Als er een fout is (bijv. ID 3), tonen we de message
                                if (responseActionID == 1)
                                {
                                    return RedirectToPage("/logon/logon");
                                }
                                else
                                {
                                    ViewData["FooterError"] = dbMessage;
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ViewData["FooterError"] = ex.Message;
            }

            // EIS: Velden leegmaken bij fout
            Email = string.Empty;
            Password = string.Empty;

            // Dwing de HTML om de lege variabelen te gebruiken ipv de geposte data
            ModelState.Clear();

            return Page();
        }
    }
}