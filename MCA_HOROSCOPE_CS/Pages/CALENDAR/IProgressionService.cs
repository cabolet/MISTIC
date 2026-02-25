// =============================================================================
// Created: 2025-12-04 22:16:00 MET
// File: IProgressionService.cs
// Location: W:\WEB\WWWROOT\MCA_KABALL_CS\MCA_Kaballa_CS\Pages\ADMIN\Tools\Calendar\IProgressionService.cs
// Summary: Service interface defining the contract for progression date 
//          calculation operations. Declares async methods for retrieving 
//          dropdown list data (years, months, days) and calculating astrological
//          progression dates. Enables dependency injection and allows for mock
//          implementations during testing. All methods return Task for async
//          database operations.
// =============================================================================

namespace MCA_HOROSCOPE_CS.Pages.CALENDAR
{
    public interface IProgressionService
    {
        Task<List<YearMonthDay>> GetYearsAsync(int currentYear, int? startYear = null);
        Task<List<YearMonthDay>> GetMonthsAsync(int year, int? selectedMonth = null);
        Task<List<YearMonthDay>> GetDaysAsync(int year, int month);
        Task<DateTime?> CalculateProgressionDateAsync(DateTime birthDate, int targetYear, bool useGielesMethod);
    }
}