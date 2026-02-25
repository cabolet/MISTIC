/*
    Date/Time: 29 November 2025, 23:05 CET
    File: indexprofile.cshtml.cs
    Location: /Pages/KaballaProfile
    Purpose: Profile index page model. Loads account profiles from database.
             Uses SecurityHelper for identity-based admin check.
*/

using MCA_Kaballa_CS.Models;
using MCA_Shared.HELPERS;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace MCA_Kaballa_CS.Pages.KaballaProfile   // ✅ must match folder name
{
    public class IndexProfileModel : PageModel
    {
        private readonly IConfiguration _config;

        public IndexProfileModel(IConfiguration config)
        {
            _config = config;
        }

        public List<AccountProfile> Profiles { get; set; } = new();

        public async Task<IActionResult> OnGetAsync()
        {
            int? kbpId = HttpContext.Session.GetInt32("KBP_ID");
            if (kbpId == null)
            {
                return RedirectToPage("/Login");
            }

            // ✅ use SecurityHelper from MCA_Kaballa_CS.HELPERS
            if (!SecurityHelper.IsAdmin(this))
            {
                return RedirectToPage("/AccessDenied");
            }

            var search = Request.Query["search"].ToString().ToLower();
            var connStr = _config.GetConnectionString("KaballaDb");

            await using var conn = new SqlConnection(connStr);
            await conn.OpenAsync();

            var cmd = new SqlCommand("SELECT KBP_ID, KBP_FirstName, KBP_LastName, KBP_Email FROM KAB.tbl_KAB_KBP_KabbalaProfile", conn);
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                var profile = new AccountProfile
                {
                    KBP_ID = reader.GetInt32(0),
                    KBP_FirstName = reader.GetString(1),
                    KBP_LastName = reader.GetString(2),
                    KBP_Email = reader.GetString(3)
                };

                var fullName = (profile.KBP_FirstName + " " + profile.KBP_LastName).ToLower();
                var email = profile.KBP_Email.ToLower();

                if (string.IsNullOrEmpty(search) || fullName.Contains(search) || email.Contains(search))
                {
                    Profiles.Add(profile);
                }
            }

            return Page();
        }
    }
}

