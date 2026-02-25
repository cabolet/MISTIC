using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MCA_Shared.Pages.FRAMESET.CONTENT.ADMINTOOLS
{
    public class AdmintoolsModel : PageModel
    {
        public void OnGet()
        {
            // Dit zorgt ervoor dat de zijbalk zichtbaar blijft na de klik
            ViewData["LeftNavPath"] = "/Pages/FRAMESET/LEFT_NAV/LN_Admintools.cshtml";

            // Optioneel: zorg dat de header-button 'active' blijft
            ViewData["LeftNavSection"] = "admintools";
        }
    }
}
