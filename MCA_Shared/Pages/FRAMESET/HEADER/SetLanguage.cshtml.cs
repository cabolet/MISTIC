using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging;

namespace MCA_Shared.Pages.FRAMESET.HEADER
{
    public class SetLanguageModel : PageModel
    {
        private readonly ILogger<SetLanguageModel> _logger;

        public SetLanguageModel(ILogger<SetLanguageModel> logger)
        {
            _logger = logger;
        }

        public IActionResult OnGet(int num)
        {
            _logger.LogWarning("🌐 SetLanguage called: num={Num}", num);

            if (num > 0)
            {
                HttpContext.Session.SetInt32("LanguageNumber", num);

                Response.Cookies.Append("MCA_Language", num.ToString(), new CookieOptions
                {
                    Expires     = DateTimeOffset.UtcNow.AddYears(1),
                    IsEssential = true,
                    SameSite    = SameSiteMode.Lax
                });
                Response.Cookies.Delete("SelectedLanguage");

                _logger.LogWarning("🌐 SetLanguage: session + cookie set. LNG={Num}", num);
            }

            var referer = Request.Headers["Referer"].ToString();
            return Redirect(!string.IsNullOrEmpty(referer) ? referer : "/");
        }
    }
}
