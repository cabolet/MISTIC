// ===============================
// Date/Time: 2025-11-20 05:25 (CET)
// File: CreateProfile.cshtml.cs
// Location: W:\WEB\WWWROOT\MCA_Kaballa_CS\Pages\Admin\CreateProfile.cshtml.cs
// ===============================

using MCA_Shared.HELPERS;
using MCA_Shared.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;


namespace MCA_Kaballa_CS.Pages.Admin
{
    [Authorize(Roles = "Admin")]
    public class CreateProfileModel : PageModel
    {
        private readonly AdminHelper _AdminHelper;

        public CreateProfileModel(AdminHelper AdminHelper)
        {
            _AdminHelper = AdminHelper;
        }

        [BindProperty]
        public AccountProfile Profile { get; set; } = new AccountProfile();

        public void OnGet()
        {
            // Show empty form
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            var newId = await _AdminHelper.CreateProfileAsync(Profile);
            if (newId > 0)
            {
                TempData["SuccessMessage"] = $"Profile created with ID {newId}.";
                return RedirectToPage("/Admin/ProfileList");
            }
            else
            {
                ModelState.AddModelError(string.Empty, "Profile creation failed.");
                return Page();
            }
        }
        public string? Message { get; set; }




    }
}

