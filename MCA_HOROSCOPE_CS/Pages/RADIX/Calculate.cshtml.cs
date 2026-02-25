// =============================================================================
// Created: 2024-12-30
// File: Calculate.cshtml.cs
// Location: /Pages/RADIX/Calculate.cshtml.cs
// Purpose: Page model for radix calculation input form
// =============================================================================

using MCA_Horoscope_Web.Models;
using MCA_Horoscope_Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging;

namespace MCA_Horoscope_Web.Pages.RADIX
{
    public class CalculateModel : PageModel
    {
        private readonly RadixService _radixService;
        private readonly ILogger<CalculateModel> _logger;

        [BindProperty]
        public DateTime BirthDate { get; set; } = new DateTime(1954, 2, 14);

        [BindProperty]
        public TimeSpan BirthTime { get; set; } = new TimeSpan(15, 48, 0);

        [BindProperty]
        public string CityName { get; set; } = "Dusseldorf";

        [BindProperty]
        public int HouseSystemType { get; set; } = 1;  // Placidus

        [BindProperty]
        public int LanguageCode { get; set; } = 2;  // Dutch

        [BindProperty]
        public bool IsDST { get; set; } = false;

        public string? ErrorMessage { get; set; }

        public CalculateModel(RadixService radixService, ILogger<CalculateModel> logger)
        {
            _radixService = radixService;
            _logger = logger;
        }

        public void OnGet()
        {
            // Default test data already set in properties
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            try
            {
                // Combine date and time
                var birthDateTime = BirthDate.Date + BirthTime;

                _logger.LogInformation("Calculating radix for {City} on {DateTime}", CityName, birthDateTime);

                // Create request
                var request = new RadixRequest
                {
                    BirthDateTime = birthDateTime,
                    CityName = CityName,
                    HouseSystemType = HouseSystemType,
                    LanguageCode = LanguageCode,
                    IsDST = IsDST
                };

                // Calculate radix
                var radixData = await _radixService.CalculateRadixAsync(request);

                // Store in TempData for Result page
                TempData["RadixData"] = System.Text.Json.JsonSerializer.Serialize(radixData);

                // Redirect to result page
                return RedirectToPage("Result");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calculating radix");
                ErrorMessage = $"Error calculating radix: {ex.Message}";
                return Page();
            }
        }
    }
}
