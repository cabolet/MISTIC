using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MCA_Shared.Pages
{
    // Geen [Authorize] hier als je wilt dat de homepage voor iedereen zichtbaar is
    public class IndexModel : PageModel
    {
        public IActionResult OnGet()
        {
            // Stuur de bezoeker direct door naar de echte homepage
            return RedirectToPage("/FRAMESET/CONTENT/Homepage");
        }
    }
}