// =============================================================================
// Created: 2025-01-31
// File: Chart.cshtml.cs
// Location: /Pages/HOROSCOPE/Chart.cshtml.cs
// Purpose: Page model for horoscope chart visualization
// 
// STAP 1: Lege radix met 12 equal houses (elk 30°)
// STAP 2: Planeten toevoegen (komt later)
// STAP 3: Aspecten toevoegen (komt later)
// =============================================================================

using MCA_HOROSCOPE_CS.Models;
using MCA_HOROSCOPE_CS.Services;
using MCA_Shared.HELPERS;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace MCA_HOROSCOPE_CS.Pages.HOROSCOPE
{
    public class ChartModel : PageModel
    {
        private readonly UserRadixDataService _userRadixDataService;
        private readonly IConfiguration _configuration;
        private readonly ILogger<ChartModel> _logger;

        public UserRadixData? RadixData { get; set; }
        public List<UserRadixData> SavedRadixList { get; set; } = new();
        public string? ErrorMessage { get; set; }
        public string? SuccessMessage { get; set; }

        // ✅ Chart data as JSON for JavaScript
        public string ChartDataJson { get; set; } = "{}";

        public ChartModel(
            UserRadixDataService userRadixDataService,
            IConfiguration configuration,
            ILogger<ChartModel> logger)
        {
            _userRadixDataService = userRadixDataService;
            _configuration = configuration;
            _logger = logger;
        }

        /// <summary>
        /// Load chart for selected radix
        /// </summary>
        public async Task OnGetAsync(int? urdId = null)
        {
            try
            {
                // Get current user
                var userName = User.Identity?.Name;
                if (string.IsNullOrEmpty(userName))
                {
                    ErrorMessage = "U moet ingelogd zijn om een horoscoop te bekijken.";
                    return;
                }

                // ✅ Load all saved radix data for dropdown
                SavedRadixList = await _userRadixDataService.GetAllUserRadixDataAsync(userName);

                // Get radix data - either specified urdId or latest
                UserRadixData? targetRadix = null;

                if (urdId.HasValue)
                {
                    targetRadix = await _userRadixDataService.GetRadixDataByIdAsync(urdId.Value);

                    if (targetRadix == null || !MCA_Shared.HELPERS.SecurityHelper.CanAccessRadix(User, targetRadix.URD_User))
                    {
                        ErrorMessage = "Radix niet gevonden of geen toegang.";
                        return;
                    }
                }
                else
                {
                    targetRadix = await _userRadixDataService.GetLatestUserRadixDataAsync(userName);
                }

                if (targetRadix == null)
                {
                    ErrorMessage = "Geen radix data gevonden. Ga eerst naar Calculate om een radix te maken.";
                    return;
                }

                RadixData = targetRadix;

                // ✅ STAP 1: Build chart data met 12 equal houses
                var chartData = BuildChartData(targetRadix);

                _logger.LogInformation("Chart data built: URD_ID={UrdId}, Houses={HouseCount}, Name={Name}",
                    chartData.URD_ID, chartData.Houses.Count, chartData.PersonName);

                // Serialize to JSON for JavaScript
                ChartDataJson = JsonSerializer.Serialize(chartData, new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                    WriteIndented = false
                });

                _logger.LogInformation("Chart JSON length: {Length} bytes", ChartDataJson.Length);
                _logger.LogInformation("Chart JSON preview: {Preview}...", 
                    ChartDataJson.Length > 100 ? ChartDataJson.Substring(0, 100) : ChartDataJson);

                var displayName = BuildDisplayName(targetRadix);
                SuccessMessage = $"Horoscoop kaart geladen voor {displayName}";

                _logger.LogInformation("Chart loaded for URD_ID {UrdId}", targetRadix.URD_ID);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading chart");
                ErrorMessage = $"Fout bij laden horoscoop: {ex.Message}";
            }
        }

        /// <summary>
        /// STAP 1: Build chart data met ECHTE house cusps uit database
        /// </summary>
        private HoroscopeChartData BuildChartData(UserRadixData radix)
        {
            var chartData = new HoroscopeChartData
            {
                URD_ID = radix.URD_ID,
                PersonName = BuildDisplayName(radix),
                BirthDate = radix.URD_BirthDay,
                BirthTime = radix.URD_BirthTime ?? TimeSpan.Zero,
                CityName = radix.URD_BirthCity ?? ""
            };

            // ✅ STAP 1: Load houses from database - data is AL KLAAR, geen berekeningen!
            var houses = LoadHousesFromDatabase(radix.URD_ID);

            foreach (var house in houses)
            {
                chartData.Houses.Add(new ChartHouse
                {
                    HouseNumber = house.HouseNumber,
                    SignSymbol = house.SignSymbol,       // Direct uit database!
                    CoordinateString = house.CoordinateStr // Bijv. " 05° 38' 44""
                });
            }

            _logger.LogInformation("Loaded {Count} real houses from database for chart", chartData.Houses.Count);

            // ✅ STAP 2: Load planets from database
            var planets = LoadPlanetsFromDatabase(radix.URD_ID);
            foreach (var planet in planets)
            {
                chartData.Planets.Add(new ChartPlanet
                {
                    PlanetNumber = planet.PlanetNumber,
                    Symbol = planet.Symbol,
                    Name = planet.Name,
                    Longitude = planet.Longitude,
                    SignNumber = planet.SignNumber,
                    SignSymbol = planet.SignSymbol,
                    Direction = planet.Direction,
                    HouseNumber = planet.HouseNumber
                });
            }
            _logger.LogInformation("Loaded {Count} planets from database for chart", chartData.Planets.Count);

            // STAP 3: Aspecten (komt later!)

            return chartData;
        }

        /// <summary>
        /// Load house cusps using stored procedure - gives ALL data including sign symbols!
        /// </summary>
        private List<(int HouseNumber, string SignSymbol, string CoordinateStr)> LoadHousesFromDatabase(int urdId)
        {
            var houses = new List<(int HouseNumber, string SignSymbol, string CoordinateStr)>();

            try
            {
                var connStr = MCA_Shared.HELPERS.ConnectionHelper.GetHoroscopeConnectionString(_configuration, _logger);
                using var connection = new Microsoft.Data.SqlClient.SqlConnection(connStr);
                connection.Open();

                using var command = new Microsoft.Data.SqlClient.SqlCommand("HOR.prc_HOR_GetHoroscopePlanets", connection);
                command.CommandType = System.Data.CommandType.StoredProcedure;
                command.Parameters.AddWithValue("@iMethod", "GET_RADIX_HOUSES");
                command.Parameters.AddWithValue("@URD_ID", urdId);
                command.Parameters.AddWithValue("@LNG", 2); // 2 = Dutch
                command.Parameters.AddWithValue("@iECHO", 0);

                using var reader = command.ExecuteReader();
                while (reader.Read())
                {
                    houses.Add((
                        HouseNumber: reader.GetInt32(reader.GetOrdinal("UHR_House_Number")),
                        SignSymbol: reader.GetString(reader.GetOrdinal("ASI_Symbol")),
                        CoordinateStr: reader.GetString(reader.GetOrdinal("UHR_str_PlanetCoordinate")).Trim()
                    ));
                }

                _logger.LogInformation("Loaded {Count} houses from stored procedure for URD_ID {UrdId}", houses.Count, urdId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading houses from stored procedure for URD_ID: {UrdId}", urdId);
            }

            return houses;
        }

        /// <summary>
        /// Load planet positions from database for given radix using stored procedure
        /// </summary>
        private List<(int PlanetNumber, string Symbol, string Name, decimal Longitude, int SignNumber, string SignSymbol, string Direction, int HouseNumber)> LoadPlanetsFromDatabase(int urdId)
        {
            var planets = new List<(int, string, string, decimal, int, string, string, int)>();

            try
            {
                var connStr = MCA_Shared.HELPERS.ConnectionHelper.GetHoroscopeConnectionString(_configuration, _logger);
                using var connection = new Microsoft.Data.SqlClient.SqlConnection(connStr);
                connection.Open();

                using var command = new Microsoft.Data.SqlClient.SqlCommand("HOR.prc_HOR_GetHoroscopePlanets", connection);
                command.CommandType = System.Data.CommandType.StoredProcedure;
                command.Parameters.AddWithValue("@iMethod", "GET_SAVED_PLANETS_ONLY");
                command.Parameters.AddWithValue("@URD_ID", urdId);
                command.Parameters.AddWithValue("@LNG", 2); // Dutch
                command.Parameters.AddWithValue("@iECHO", 0);

                using var reader = command.ExecuteReader();
                while (reader.Read())
                {
                    planets.Add((
                        reader.GetInt32(reader.GetOrdinal("UHP_APN_Number")),      // PlanetNumber (1-13)
                        reader.GetString(reader.GetOrdinal("APN_Symbol")),         // Symbol (☉ ☽ ☿ etc.)
                        reader.GetString(reader.GetOrdinal("APN_Name")),           // Name (ZON, MAAN, etc.)
                        reader.GetDecimal(reader.GetOrdinal("UHP_Longitude_Decimal")), // Longitude (0-360°)
                        reader.GetInt32(reader.GetOrdinal("UHP_ASI_Number")),      // SignNumber (1-12)
                        reader.GetString(reader.GetOrdinal("ASI_Symbol")),         // SignSymbol (♈ ♉ etc.)
                        reader.GetString(reader.GetOrdinal("UHP_Direction")),      // Direction (D/R)
                        reader.GetInt32(reader.GetOrdinal("House_Number"))         // HouseNumber (1-12)
                    ));
                }

                _logger.LogInformation("Loaded {Count} planets from stored procedure for URD_ID {UrdId}", planets.Count, urdId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading planets from stored procedure for URD_ID: {UrdId}", urdId);
            }

            return planets;
        }

        /// <summary>
        /// Build display name from radix data
        /// </summary>
        private string BuildDisplayName(UserRadixData radix)
        {
            var name = "";
            if (!string.IsNullOrEmpty(radix.URD_Name))
            {
                name = radix.URD_Name;
                if (!string.IsNullOrEmpty(radix.URD_MiddleName))
                    name += " " + radix.URD_MiddleName;
                if (!string.IsNullOrEmpty(radix.URD_LastName))
                    name += " " + radix.URD_LastName;
            }
            else if (!string.IsNullOrEmpty(radix.URD_LastName))
            {
                name = radix.URD_LastName;
            }
            else
            {
                name = "Onbekend";
            }
            return name;
        }

        /// <summary>
        /// Get zodiac sign symbol (1=♈, 2=♉, etc.)
        /// </summary>
        private string GetSignSymbol(int signNumber)
        {
            return signNumber switch
            {
                1 => "♈",  // Aries
                2 => "♉",  // Taurus
                3 => "♊",  // Gemini
                4 => "♋",  // Cancer
                5 => "♌",  // Leo
                6 => "♍",  // Virgo
                7 => "♎",  // Libra
                8 => "♏",  // Scorpio
                9 => "♐",  // Sagittarius
                10 => "♑", // Capricorn
                11 => "♒", // Aquarius
                12 => "♓", // Pisces
                _ => ""
            };
        }

        /// <summary>
        /// Get zodiac sign name (Dutch)
        /// </summary>
        private string GetSignName(int signNumber)
        {
            return signNumber switch
            {
                1 => "Ram",
                2 => "Stier",
                3 => "Tweelingen",
                4 => "Kreeft",
                5 => "Leeuw",
                6 => "Maagd",
                7 => "Weegschaal",
                8 => "Schorpioen",
                9 => "Boogschutter",
                10 => "Steenbok",
                11 => "Waterman",
                12 => "Vissen",
                _ => ""
            };
        }
    }
}
