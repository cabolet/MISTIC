using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MCA_Shared.Pages.FRAMESET.CONTENT
{
    public class iChingModel : PageModel
    {
        public IActionResult OnGet()
        {
            return RedirectToPage("/ICHING/Consultation");
        }
    }
}
