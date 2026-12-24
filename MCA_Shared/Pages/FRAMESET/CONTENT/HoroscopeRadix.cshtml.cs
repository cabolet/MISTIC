// =============================================================================
// Version     : 01.01.001
// File        : HoroscopeRadix.cshtml.cs
// Location    : /Pages/FRAMESET/CONTENT/HoroscopeRadix.cshtml.cs
// Description : Redirects default Horoscope header click to live LocalRadixNow.
// =============================================================================

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MCA_Shared.Pages.FRAMESET.CONTENT
{
    public class HoroscopeModel : PageModel
    {
        public IActionResult OnGet()
        {
            return Redirect("/HOROSCOPE/LocalRadixNow");
        }
    }
}
