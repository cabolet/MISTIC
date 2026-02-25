// ===============================
// File: Homepage.cshtml.cs
// Location: /FRAMESET/CONTENT/Homepage.cshtml.cs
// Purpose: PageModel voor de Homepage met Security Check
// ===============================

using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MCA_Shared.Pages.FRAMESET.CONTENT
{
    public class HomepageModel : PageModel
    {
        public string Message { get; private set; } = string.Empty;
        public string SecurityLevel { get; private set; } = "0";
        public bool IsAuthenticated { get; private set; }
        public string AccountID { get; private set; } = "0";

        public void OnGet()
        {
            Message = "Welcome to the Kaballa Homepage!";

            // Controleer of de gebruiker door de middleware wordt herkend
            IsAuthenticated = User.Identity?.IsAuthenticated ?? false;

            if (IsAuthenticated)
            {
                // Zoek de SecurityLevel claim die in Logon.cshtml.cs is gezet
                var secClaim = User.FindFirst("SecurityLevel");
                if (secClaim != null)
                {
                    SecurityLevel = secClaim.Value;
                }
            }
        }
    }
}