// ===============================
// Date/Time: 2025-11-19 23:12 (CET)
// File: Dashboard.cshtml.cs
// Location: W:\WEB\WWWROOT\MCA_Kaballa_CS\Pages\Admin\Dashboard.cshtml.cs
// ===============================

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MCA_Kaballa_CS.Pages.Admin
{
    public class DashboardModel : PageModel
    {
        public string UserName { get; private set; } = string.Empty;
        public string SecurityLevel { get; private set; } = string.Empty;

        public void OnGet()
        {
            UserName = HttpContext.Session.GetString("UserName") ?? string.Empty;
            SecurityLevel = HttpContext.Session.GetString("SecurityLevel") ?? string.Empty;
        }
    }
}