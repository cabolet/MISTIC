// ===============================
// Date/Time: 2025-11-20 04:45 (CET)
// File: EditProfile.cshtml.cs
// Location: W:\WEB\WWWROOT\MCA_Kaballa_CS\Pages\Admin\EditProfile.cshtml.cs
// ===============================

using MCA_Shared.HELPERS;
using MCA_Shared.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MCA_Kaballa_CS.Pages.Admin
{
    [Authorize(Roles = "Admin")]
    public class EditProfileModel : PageModel
    {
        private readonly AdminHelper _adminHelper;

        public EditProfileModel(AdminHelper AdminHelper)
        {
            _adminHelper = AdminHelper;
        }

        [BindProperty]
        public AccountProfile Profile { get; set; } = new AccountProfile();

        public async Task<IActionResult> OnGetAsync(int id)
        {
            var profile = await _adminHelper.GetProfileAsync(id);
            if (profile == null)
            {
                TempData["ErrorMessage"] = $"Profile {id} not found.";
                return RedirectToPage("/Admin/ProfileList");
            }

            Profile = profile;
            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            var result = await _adminHelper.EditProfileAsync(Profile);

            if (result == 1)
            {
                TempData["SuccessMessage"] = $"Profile {Profile.KBP_ID} updated successfully.";
                return RedirectToPage("/Admin/ProfileList");
            }

            ModelState.AddModelError(string.Empty, "Profile update failed.");
            return Page();
        }
    }
}

