// ===============================
// Date/Time: 2025-11-21 16:30 (CET)
// File: BlockProfile.cshtml.cs
// Location: W:\WEB\WWWROOT\MCA_Kaballa_CS\Pages\Admin\BlockProfile.cshtml.cs
// ===============================



// ===============================
// Date/Time: 2025-11-21 16:30 (CET)
// File: BlockProfile.cshtml.cs
// Location: W:\WEB\WWWROOT\MCA_Kaballa_CS\Pages\Admin\BlockProfile.cshtml.cs
// ===============================


using MCA_Shared.Models;

namespace MCA_Shared.Pages.FRAMESET.CONTENT.ADMINTOOLS
{
    public class AccountProfileList
    {
        public int KBP_EmailCheckForAccess { get; internal set; }
        public object? KBP_ID { get; internal set; }
        public object? Email { get; internal set; }
        public DateTime? KBP_Birthday { get; set; }
        public static implicit operator AccountProfileList?(AccountProfile? v)
        {
            throw new NotImplementedException();
        }
    }
}

