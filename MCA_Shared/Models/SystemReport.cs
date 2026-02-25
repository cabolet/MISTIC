// ===============================
// Date/Time: 2025-11-19 23:50 (CET)
// File: SystemReport.cs
// Location: W:\WEB\WWWROOT\MCA_Kaballa_CS\Models\SystemReport.cs
// ===============================

namespace MCA_Shared.Models
{
    public class SystemReport
    {
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public DateTime GeneratedOn { get; set; }
    }
}