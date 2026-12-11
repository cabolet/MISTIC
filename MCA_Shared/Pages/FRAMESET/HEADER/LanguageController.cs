// ===============================
// File: LanguageController.cs
// Location: Pages/FRAMESET/HEADER/LanguageController.cs
// Purpose: Centrale afhandeling voor taalkeuze en sessie-parameters
// ===============================

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace MCA_Shared.Controllers
{
    [Route("Language")]
    public class LanguageController : Controller
    {
        private readonly ILogger<LanguageController> _logger;

        public LanguageController(ILogger<LanguageController> logger)
        {
            _logger = logger;
        }

        [HttpGet("SetLanguage")]
        public IActionResult SetLanguage(string iso, int num)
        {
            _logger.LogWarning("🌐 SetLanguage called: iso={Iso}, num={Num}", iso, num);

            if (string.IsNullOrEmpty(iso) || num <= 0)
            {
                _logger.LogWarning("🌐 SetLanguage: invalid parameters, redirecting to /");
                return Redirect("/");
            }

            HttpContext.Session.SetString("SelectedLanguage", iso.ToLower().Trim());
            HttpContext.Session.SetInt32("LanguageNumber", num);

            Response.Cookies.Append("MCA_Language", num.ToString(), new CookieOptions
            {
                Expires     = DateTimeOffset.UtcNow.AddYears(1),
                IsEssential = true,
                SameSite    = SameSiteMode.Lax
            });
            Response.Cookies.Delete("SelectedLanguage");

            _logger.LogWarning("🌐 SetLanguage: session + cookie set. Redirecting...");

            var referer = Request.Headers["Referer"].ToString();
            if (!string.IsNullOrEmpty(referer))
            {
                return Redirect(referer);
            }

            return Redirect("/");
        }
    }
}