// ===============================
// Date/Time: 2025-11-21 01:31 (CET)
// File: DeleteProfile.cshtml.cs
// Location: W:\WEB\WWWROOT\MCA_Kaballa_CS\Pages\Admin\DeleteProfile.cshtml.cs
// ===============================

using MCA_Shared.HELPERS;
using MCA_Shared.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MCA_Kaballa_CS.Pages.ADMIN
{
    [Authorize(Roles = "Admin")]
    public class DeleteProfileModel : PageModel
    {
        private readonly AdminHelper _adminHelper;

        public DeleteProfileModel(AdminHelper adminHelper)
        {
            _adminHelper = adminHelper;
        }

        [BindProperty(SupportsGet = true)]
        public int Id { get; set; }

        public AccountProfile? Profile { get; set; }

        public string? Message { get; set; }

        public async Task<IActionResult> OnGetAsync()
        {
            if (Id <= 0)
            {
                TempData["ErrorMessage"] = "Invalid profile ID.";
                return RedirectToPage("/Admin/ProfileList");
            }

            Profile = await _adminHelper.GetProfileForDeleteAsync(Id);
            if (Profile == null)
            {
                TempData["ErrorMessage"] = $"Profile {Id} not found.";
                return RedirectToPage("/Admin/ProfileList");
            }

            Message = $"Are you sure you want to delete profile {Profile.KBP_ID} ({Profile.KBP_Email})?";
            return Page();
        }

    }
}

