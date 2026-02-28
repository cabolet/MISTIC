// =============================================================================
// Created: 2025-03-01
// File: CityController.cs
// Location: /Controllers/CityController.cs
// Purpose: API Controller for city search and details
// =============================================================================

using MCA_HOROSCOPE_CS.Services;
using MCA_HOROSCOPE_SC.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace MCA_HOROSCOPE_CS.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CityController : ControllerBase
    {
        private readonly RadixService _radixService;
        private readonly ILogger<CityController> _logger;

        public CityController(RadixService radixService, ILogger<CityController> logger)
        {
            _radixService = radixService;
            _logger = logger;
        }

        /// <summary>
        /// Search for cities by name
        /// GET /api/city/search?cityName=New York&birthDate=1954-02-14
        /// </summary>
        [HttpGet("search")]
        public async Task<ActionResult<List<CitySearchResult>>> SearchCities(
            [FromQuery] string cityName,
            [FromQuery] DateTime? birthDate = null)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(cityName))
                {
                    return BadRequest(new { error = "City name is required" });
                }

                var searchDate = birthDate ?? DateTime.Today;
                var cities = await _radixService.SearchCitiesAsync(cityName, searchDate);

                _logger.LogInformation("City search for '{CityName}' returned {Count} results",
                    cityName, cities.Count);

                return Ok(cities);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error searching cities for: {CityName}", cityName);
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// <summary>
        /// Get detailed city information by WCC_ID
        /// GET /api/city/details/2853895?birthDate=1954-02-14
        /// </summary>
        [HttpGet("details/{wccId}")]
        public async Task<ActionResult<CityDetails>> GetCityDetails(
            int wccId,
            [FromQuery] DateTime? birthDate = null)
        {
            try
            {
                if (wccId <= 0)
                {
                    return BadRequest(new { error = "Invalid WCC_ID" });
                }

                var searchDate = birthDate ?? DateTime.Today;
                var cityDetails = await _radixService.GetCityDetailsAsync(wccId, searchDate);

                _logger.LogInformation("Retrieved details for city WCC_ID: {WccId}", wccId);

                return Ok(cityDetails);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting city details for WCC_ID: {WccId}", wccId);
                return StatusCode(500, new { error = ex.Message });
            }
        }
    }
}
