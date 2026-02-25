// ===============================
// File: Logout.cshtml.cs
// Location: W:\WEB\WWWROOT\MCA_Kaballa_CS\Pages\LOGON\Logout.cshtml.cs
// Purpose: Handle logout, clear cookie and session, force mismatch GUID
// ===============================

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MCA_Kaballa_CS.Pages.LOGON
{
    public class LogoutModel : PageModel
    {
        public async Task<IActionResult> OnGetAsync()
        {
            // 🔑 Sign out and clear session
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            HttpContext.Session.Clear();

            // 🔑 Force mismatch: set a new GUID in session so any lingering cookie claim is invalid
            var mismatchGuid = Guid.NewGuid().ToString();
            HttpContext.Session.SetString("KaballaSessionID", mismatchGuid);

            return RedirectToPage("/Index");
        }
    }
}

