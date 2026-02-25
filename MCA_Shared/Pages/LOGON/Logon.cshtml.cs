// ===============================
// File: Logon.cshtml.cs
// Location: W:\WEB\WWWROOT\MCA_Kaballa_CS\Pages\LOGON\Logon.cshtml.cs
// Purpose: CLEANED - Final version for stable login handling
// ===============================

using MCA_Shared.HELPERS;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;

namespace MCA_Shared.Pages.LOGON
{
    public class LogonModel : PageModel
    {
        private readonly LogonHelper _helper;

        [BindProperty]
        public string Email { get; set; } = string.Empty;

        [BindProperty]
        public string Password { get; set; } = string.Empty;

        public LogonModel(LogonHelper helper)
        {
            _helper = helper;
        }

        public void OnGet()
        {
            Email = string.Empty;
            Password = string.Empty;
            ModelState.Clear();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            string inputEmail = Email?.Trim() ?? string.Empty;
            string inputPassword = Password?.Trim() ?? string.Empty;


            // 1. Database controle via de Helper
            var result = await _helper.LogonAsync(inputEmail, inputPassword);

            // 2. Feedback voor de footer (rood/gele balk)
            ViewData["FooterError"] = result.Message;

            // 3. VEILIGHEID: Wis de velden direct na de actie
            this.Email = string.Empty;
            this.Password = string.Empty;
            ModelState.Clear();

            // 4. Succes-check op basis van ResponseActionID 8
            if (result.ResponseActionID == 8)
            {
                // We zetten het level om naar een string voor de claim en een int voor de check
                int level = Convert.ToInt32(result.SecurityLevel);

                var claims = new List<Claim>
            {
                new(ClaimTypes.Name, inputEmail),
                new("SecurityLevel", level.ToString()),
                new("AccountID", result.AccountID.ToString()),
                // Gebruik de 'level' variabele voor de vergelijking
                new(ClaimTypes.Role, level == 99 ? "Admin" : "User")
            };

                var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
                var principal = new ClaimsPrincipal(identity);

                await HttpContext.SignInAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme,
                    principal,
                    new AuthenticationProperties { IsPersistent = true });

                return RedirectToPage("/Index");
            }

            return Page();
        }
    }
}