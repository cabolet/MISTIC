// ===============================
// File: LanguageController.cs
// Location: Pages/FRAMESET/HEADER/LanguageController.cs
// Purpose: Centrale afhandeling voor taalkeuze en sessie-parameters
// ===============================

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace MCA_Shared.Controllers
{
    [Route("Language")]
    public class LanguageController : Controller
    {
        // ✅ De actie die de vlaggetjes aanroepen
        [HttpGet("SetLanguage")]
        public IActionResult SetLanguage(string iso, int num)
        {
            if (string.IsNullOrEmpty(iso) || num <= 0)
            {
                return Redirect("/");
            }

            // 🔑 1. Update de Sessie (voor de hele site & andere projecten)
            HttpContext.Session.SetString("SelectedLanguage", iso.ToLower().Trim());
            HttpContext.Session.SetInt32("LanguageNumber", num);

            // 🔑 2. Update de Cookie (optioneel, voor persistentie na browser-sluiten)
            // Response.Cookies.Append("MCA_Culture", iso);

            // 🔑 3. Redirect terug naar de pagina waar de gebruiker vandaan kwam
            var referer = Request.Headers["Referer"].ToString();
            if (!string.IsNullOrEmpty(referer))
            {
                return Redirect(referer);
            }

            return Redirect("/");
        }
    }
}