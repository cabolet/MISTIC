// ===============================
// Date/Time: 2025-11-19 23:50 (CET)
// File: Reports.cshtml.cs
// Location: W:\WEB\WWWROOT\MCA_Kaballa_CS\Pages\Admin\Reports.cshtml.cs
// ===============================

using MCA_Shared.Models;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MCA_Kaballa_CS.Pages.Admin
{
    public class ReportsModel : PageModel
    {
        public List<SystemReport> Reports { get; private set; } = new List<SystemReport>();

        public void OnGet()
        {
            // Demo data — replace with DB queries or service calls
            Reports = new List<SystemReport>
            {
                new() { Title = "Login Activity", Description = "Summary of user logins in the past 7 days", GeneratedOn = DateTime.Now },
                new() { Title = "Profile Changes", Description = "Accounts created or updated", GeneratedOn = DateTime.Now },
                new() { Title = "System Errors", Description = "Error logs captured", GeneratedOn = DateTime.Now }
            };
        }
    }
}