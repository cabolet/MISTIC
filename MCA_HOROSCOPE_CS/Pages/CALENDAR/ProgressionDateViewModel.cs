// =============================================================================
// Created: 2025-12-05 12:15:00 GMT
// File: ProgressionDateViewModel.cs
// Location: W:\WEB\VS\MISTIC\MCA_HOROSCOPE_CS\Pages\CALENDAR\ProgressionDateViewModel.cs
// Summary: View model with string properties for year/month/day to match dropdown
//          string values from database. Includes data validation and helper
//          properties to convert strings to integers for calculations.
// =============================================================================

using System.ComponentModel.DataAnnotations;

namespace MCA_HOROSCOPE_CS.Pages.CALENDAR
{
    public class ProgressionDateViewModel
    {
        [Display(Name = "Calculate For Year")]
        [Required]
        public string CalculateForYear { get; set; } = DateTime.Now.Year.ToString();

        [Display(Name = "Birth Year")]
        [Required]
        public string BirthYear { get; set; } = DateTime.Now.Year.ToString();

        [Display(Name = "Birth Month")]
        [Required]
        public string BirthMonth { get; set; } = DateTime.Now.Month.ToString();

        [Display(Name = "Birth Day")]
        [Required]
        public string BirthDay { get; set; } = "1";

        [Display(Name = "Birth Time")]
        public string BirthTime { get; set; } = string.Empty;

        [Display(Name = "Use Gieles Method")]
        public bool GielesCheck { get; set; } = true;

        [Display(Name = "Calculated Date")]
        public DateTime? CalculatedDate { get; set; }

        [Display(Name = "GMT")]
        public string CalculatedTimeGmt { get; set; } = string.Empty;

        public int? ActiveUrdId { get; set; }
        public string ActiveRadixLabel { get; set; } = string.Empty;
        public decimal? ActiveLat { get; set; }
        public decimal? ActiveLon { get; set; }

        public string Header { get; set; } = "Progression Date Calculator";

        // ⭐ Helper properties to get int values for calculations
        public int BirthYearInt => int.TryParse(BirthYear, out int y) ? y : DateTime.Now.Year;
        public int BirthMonthInt => int.TryParse(BirthMonth, out int m) ? m : DateTime.Now.Month;
        public int BirthDayInt => int.TryParse(BirthDay, out int d) ? d : 1;
        public int CalculateForYearInt => int.TryParse(CalculateForYear, out int y) ? y : DateTime.Now.Year;
    }
}