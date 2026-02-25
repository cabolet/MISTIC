// ===============================
// Date/Time: 2025-11-21 16:30 (CET)
// File: BlockProfile.cshtml.cs
// Location: W:\WEB\WWWROOT\MCA_Kaballa_CS\Pages\Admin\BlockProfile.cshtml.cs
// ===============================


using MCA_Shared.HELPERS;
using MCA_Shared.Pages.FRAMESET.CONTENT.ADMINTOOLS;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MCA_Shared.Pages.ASTRO.AdminModel
{
    [Authorize(Roles = "Admin")]
    public class BlockProfileModel : PageModel
    {
        private readonly AdminHelper _adminHelper;

        public BlockProfileModel(AdminHelper adminHelper)
        {
            _adminHelper = adminHelper;
        }

        [BindProperty(SupportsGet = true)]
        public int Id { get; set; }

        public AccountProfileList? Profile { get; set; }

        public string? Message { get; set; }

        public async Task<IActionResult> OnGetAsync()
        {
            if (Id <= 0)
            {
                TempData["ErrorMessage"] = "Invalid profile ID.".Trim();
                return RedirectToPage("/Admin/ProfileList");
            }

            Profile = await _adminHelper.GetProfileForBlockAsync(Id);
            if (Profile == null)
            {
                TempData["ErrorMessage"] = $"Profile {Id} not found.".Trim();
                return RedirectToPage("/Admin/ProfileList");
            }

            // Use KBP_EmailCheckForAccess to determine current block state
            if (Profile.KBP_EmailCheckForAccess == 1)
            {
                Message = $"Profile {Profile.KBP_ID} ({Profile.Email}) is currently BLOCKED.".Trim();
            }
            else
            {
                Message = $"Profile {Profile.KBP_ID} ({Profile.Email}) is currently ACTIVE.".Trim();
            }

            return Page();
        }

        public async Task<IActionResult> OnPostAsync(int blocking)
        {
            if (Id <= 0)
            {
                ModelState.AddModelError(string.Empty, "Invalid profile ID.".Trim());
                return Page();
            }

            var result = await _adminHelper.SetAccountBlockingAsync(Id, blocking);

            if (result == 1)
            {
                TempData["SuccessMessage"] = blocking == 1
                    ? $"Profile {Id} blocked successfully.".Trim()
                    : $"Profile {Id} unblocked successfully.".Trim();

                return RedirectToPage("/Admin/ProfileList");
            }

            ModelState.AddModelError(string.Empty, $"Profile {Id} could not be updated.".Trim());
            Profile = await _adminHelper.GetProfileForBlockAsync(Id);
            return Page();
        }
    }
}

