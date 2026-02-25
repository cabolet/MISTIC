// =============================================================================
// Created: 2025-12-05 12:15:00 GMT
// File: ProgressionCalculator.cshtml.cs
// Location: W:\WEB\VS\MISTIC\MCA_HOROSCOPE_CS\Pages\CALENDAR\ProgressionCalculator.cshtml.cs
// Summary: Razor Pages PageModel for the progression date calculator. Handles
//          GET requests to display the form with user's birth date from profile,
//          POST requests to calculate dates, populates dropdown lists, validates
//          user input, and handles errors. Sets ViewData to maintain left nav.
//          Uses string properties to match dropdown string values for proper selection.
// =============================================================================

using MCA_Shared.HELPERS;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging;

namespace MCA_HOROSCOPE_CS.Pages.CALENDAR
{
    public class ProgressionCalculatorModel(
        IProgressionService progressionService,
        AdminHelper adminHelper,
        ILogger<ProgressionCalculatorModel> logger) : PageModel
    {

        [BindProperty]
        public ProgressionDateViewModel Input { get; set; } = new();

        public List<YearMonthDay> Years { get; set; } = new();
        public List<YearMonthDay> CalculateYears { get; set; } = new();
        public List<YearMonthDay> Months { get; set; } = new();
        public List<YearMonthDay> Days { get; set; } = new();

        public async Task<IActionResult> OnGetAsync()
        {
            // ⭐ SET LEFT NAV SECTION TO HOROSCOPE
            ViewData["LeftNavSection"] = "horoscope";

            // ⭐ LOAD USER'S BIRTH DATE FROM PROFILE
            await LoadUserBirthDateAsync();

            await PopulateDropdownsAsync();

            // ⭐ CALCULATE DATE ON INITIAL LOAD
            if (IsValidDate(Input.BirthYearInt, Input.BirthMonthInt, Input.BirthDayInt))
            {
                try
                {
                    var birthDate = new DateTime(Input.BirthYearInt, Input.BirthMonthInt, Input.BirthDayInt);
                    Input.CalculatedDate = await progressionService.CalculateProgressionDateAsync(
                        birthDate,
                        Input.CalculateForYearInt,
                        Input.GielesCheck);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Error calculating initial progression date");
                }
            }

            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            // ⭐ SET LEFT NAV SECTION TO HOROSCOPE
            ViewData["LeftNavSection"] = "horoscope";

            if (!ModelState.IsValid)
            {
                await PopulateDropdownsAsync();
                return Page();
            }

            try
            {
                // ⭐ Use helper properties to get int values
                if (!IsValidDate(Input.BirthYearInt, Input.BirthMonthInt, Input.BirthDayInt))
                {
                    ModelState.AddModelError("", "Invalid date specified");
                    await PopulateDropdownsAsync();
                    return Page();
                }

                var birthDate = new DateTime(Input.BirthYearInt, Input.BirthMonthInt, Input.BirthDayInt);
                Input.CalculatedDate = await progressionService.CalculateProgressionDateAsync(
                    birthDate,
                    Input.CalculateForYearInt,
                    Input.GielesCheck);

                await PopulateDropdownsAsync();
                return Page();
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error calculating progression date");
                ModelState.AddModelError("", "An error occurred while calculating the date");
                await PopulateDropdownsAsync();
                return Page();
            }
        }

        private async Task LoadUserBirthDateAsync()
        {
            try
            {
                // ⭐ CHANGED: Get user ID from AccountID claim instead of NameIdentifier
                var userIdClaim = User.FindFirst("AccountID")?.Value;

                logger.LogInformation($"DEBUG: AccountID claim = {userIdClaim}");

                if (int.TryParse(userIdClaim, out int userId))
                {
                    logger.LogInformation($"DEBUG: Parsed userId = {userId}");

                    // Load user profile
                    var profile = await adminHelper.GetProfileItemAsync(userId);

                    logger.LogInformation($"DEBUG: Profile is null? {profile == null}");

                    if (profile != null)
                    {
                        logger.LogInformation($"DEBUG: KBP_Birthday = {profile.KBP_Birthday}");
                    }

                    if (profile?.KBP_Birthday != null && profile.KBP_Birthday is DateTime birthDate)
                    {
                        // Gebruik nu 'birthDate' in plaats van 'profile.KBP_Birthday.Value'
                        Input.BirthYear = birthDate.Year.ToString();
                        Input.BirthMonth = birthDate.Month.ToString();
                        Input.BirthDay = birthDate.Day.ToString();
                        Input.CalculateForYear = DateTime.Now.Year.ToString();

                        logger.LogInformation($"Loaded birth date: {birthDate:yyyy-MM-dd}");
                    }
                    else
                    {
                        logger.LogInformation("DEBUG: No birthday in profile, using defaults");

                        // Use current date as default
                        Input.BirthYear = DateTime.Now.Year.ToString();
                        Input.BirthMonth = DateTime.Now.Month.ToString();
                        Input.BirthDay = "1";
                        Input.CalculateForYear = DateTime.Now.Year.ToString();
                    }
                }
                else
                {
                    logger.LogInformation("DEBUG: User not logged in or no AccountID");

                    // User not logged in or no ID, use defaults
                    Input.BirthYear = DateTime.Now.Year.ToString();
                    Input.BirthMonth = DateTime.Now.Month.ToString();
                    Input.BirthDay = "1";
                    Input.CalculateForYear = DateTime.Now.Year.ToString();
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error loading user birth date from profile");

                // Fallback to defaults
                Input.BirthYear = DateTime.Now.Year.ToString();
                Input.BirthMonth = DateTime.Now.Month.ToString();
                Input.BirthDay = "1";
                Input.CalculateForYear = DateTime.Now.Year.ToString();
            }
        }
        private async Task PopulateDropdownsAsync()
        {
            // Get birth year as starting point
            int birthYear = Input.BirthYearInt;

            // Years list: from birth year to current year
            Years = await progressionService.GetYearsAsync(
                birthYear,  // Start from birth year
                null);      // No startYear parameter needed

            // Calculate years list: from birth year to current year + future years
            CalculateYears = await progressionService.GetYearsAsync(
                DateTime.Now.Year,
                birthYear);  // Start from birth year

            Months = await progressionService.GetMonthsAsync(
                Input.BirthYearInt,
                Input.BirthMonthInt);

            Days = await progressionService.GetDaysAsync(
                Input.BirthYearInt,
                Input.BirthMonthInt);
        }

        private bool IsValidDate(int year, int month, int day)
        {
            try
            {
                var date = new DateTime(year, month, day);
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}