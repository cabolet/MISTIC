// =============================================================================
// Created: 2024-12-30
// File: Result.cshtml.cs
// Location: /Pages/RADIX/Result.cshtml.cs
// Purpose: Page model for displaying radix calculation results with SVG chart
// =============================================================================

using MCA_Horoscope_Web.Models;
using MCA_Horoscope_Web.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging;

namespace MCA_Horoscope_Web.Pages.RADIX
{
    public class ResultModel : PageModel
    {
        private readonly RadixRenderer _radixRenderer;
        private readonly ILogger<ResultModel> _logger;

        public RadixData? RadixData { get; set; }
        public string SvgChart { get; set; } = string.Empty;

        public ResultModel(RadixRenderer radixRenderer, ILogger<ResultModel> logger)
        {
            _radixRenderer = radixRenderer;
            _logger = logger;
        }

        public void OnGet()
        {
            // Get RadixData from TempData
            var radixDataJson = TempData["RadixData"] as string;

            if (!string.IsNullOrEmpty(radixDataJson))
            {
                try
                {
                    RadixData = System.Text.Json.JsonSerializer.Deserialize<RadixData>(radixDataJson);

                    if (RadixData != null)
                    {
                        _logger.LogInformation("Rendering SVG for radix chart");

                        // Generate SVG
                        SvgChart = _radixRenderer.GenerateSVG(RadixData);

                        _logger.LogInformation("SVG rendered successfully");
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error deserializing or rendering radix data");
                }
            }
            else
            {
                _logger.LogWarning("No radix data found in TempData");
            }
        }
    }
}
