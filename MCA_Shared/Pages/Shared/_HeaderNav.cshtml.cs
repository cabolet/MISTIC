using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MCA_Kaballa_CS.Pages.FRAMESET
{
    public class HeaderNavModel : PageModel
    {
        public void OnGet()
        {
            ViewData["LeftNavPath"] = "/Pages/FRAMESET/LEFT_NAV/LN_Admintools.cshtml";
            ViewData["LeftNavSection"] = "admintools"; // Voor de 'active' class in de header
        }
    }
}
