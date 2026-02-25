using Microsoft.AspNetCore.Mvc.RazorPages; // Deze using is essentieel!

namespace MCA_HOROSCOPE_CS.Pages.HOROSCOPE
{
    // Je moet de klasse definiëren en laten overerven van PageModel
    public class AstroModel : PageModel
    {
        public void OnGet()
        {
            ViewData["LeftNavPath"] = "/Pages/FRAMESET/LEFT_NAV/LN_Horoscope.cshtml";
            ViewData["ActivePage"] = "Horoscope";
            ViewData["HeaderActive"] = "Horoscope";
        }
    }
}