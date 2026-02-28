// =============================================================================
// Created: 2024-12-30
// File: Calculate.cshtml.cs
// Location: /Pages/RADIX/Calculate.cshtml.cs
// Purpose: Page model for radix calculation input form
// =============================================================================

using MCA_HOROSCOPE_CS.Models;
using MCA_HOROSCOPE_CS.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System.ComponentModel.DataAnnotations;  // ✅ For DataType and DisplayFormat attributes

namespace MCA_HOROSCOPE_CS.Pages.RADIX
{
	public class CalculateModel : PageModel
	{
		private readonly RadixService _radixService;
		private readonly UserRadixDataService _userRadixDataService;
		private readonly IConfiguration _configuration;
		private readonly ILogger<CalculateModel> _logger;

		// ========================================================================
		// LABELS - All UI text in one place for future LCM migration
		// Format: lab_<fieldname>, msg_<name>, val_<name>, btn_<name>
		// ========================================================================
		private Dictionary<string, string> Labels { get; set; } = new();

		private void InitializeLabels(int languageId)
		{
			// TODO: Replace with LCM database call:
			// Labels = await _lcmService.GetLabelsForPage("Calculate", languageId);

			// Database field labels
			Labels["lab_URD_User"] = "Gebruiker";
			Labels["lab_URD_Name"] = "First Name";
			Labels["lab_URD_MiddleName"] = "Tussenvoegsel";
			Labels["lab_URD_LastName"] = "Achternaam";
			Labels["lab_URD_BirthDay"] = "Geboortedatum";
			Labels["lab_URD_BirthTime"] = "Geboortetijd (lokaal)";
			Labels["lab_URD_GMT"] = "GMT/UTC";
			Labels["lab_URD_BirthCity"] = "Geboorteplaats";
			Labels["lab_URD_Country"] = "Land";
			Labels["lab_URD_Region"] = "Regio";
			Labels["lab_URD_Latitude_Decimal"] = "Latitude (decimal °)";
			Labels["lab_URD_Longitude_Decimal"] = "Longitude (decimal °)";
			Labels["lab_URD_Latitude_DMS"] = "Latitude (DMS)";
			Labels["lab_URD_Longitude_DMS"] = "Longitude (DMS)";
			Labels["lab_URD_TimeZone"] = "Tijdzone";
			Labels["lab_URD_IsDST"] = "Zomertijd";
			Labels["lab_URD_HouseSystem"] = "Huizensysteem";
			Labels["lab_URD_ID"] = "Radix ID";

			// Section headers
			Labels["hdr_SavedRadix"] = "OPGESLAGEN RADIXEN";
			Labels["hdr_PersonalData"] = "PERSOONLIJKE GEGEVENS";
			Labels["hdr_BirthData"] = "GEBOORTEGEGEVENS";
			Labels["hdr_BirthPlace"] = "GEBOORTEPLAATS";
			Labels["hdr_Coordinates"] = "COÖRDINATEN";
			Labels["hdr_TimeZone"] = "TIJDZONE & ZOMERTIJD";
			Labels["hdr_HouseSystem"] = "HUIZENSYSTEEM & TAAL";
			Labels["hdr_DatabaseInfo"] = "DATABASE INFO";

			// Field labels (detailed)
			Labels["lbl_Degrees"] = "Graden";
			Labels["lbl_Minutes"] = "Minuten";
			Labels["lbl_Seconds"] = "Seconden";
			Labels["lbl_Direction"] = "Richting";
			Labels["lbl_CitySearch"] = "Stad opzoeken";
			Labels["lbl_SearchResults"] = "zoekresultaten";
			Labels["lbl_DSTActive"] = "Zomertijd actief";
			Labels["lbl_ManualCoordinate"] = "Handmatig aangepast";
			Labels["lbl_SiderealTime"] = "Siderale tijd";
			Labels["lbl_WCC_ID"] = "WCC ID";

			// Messages
			Labels["msg_RadixLoaded"] = "Radix geladen: {0}";
			Labels["msg_RadixSaved"] = "{0}: {1} succesvol opgeslagen!";
			Labels["msg_RadixDeleted"] = "Radix (ID: {0}) succesvol verwijderd.";
			Labels["msg_RadixDeletedLoadNext"] = "Radix (ID: {0}) succesvol verwijderd. Laatst bewerkte radix (ID: {1}) wordt nu geladen.";
			Labels["msg_RadixDeletedLast"] = "Radix (ID: {0}) succesvol verwijderd. Dit was uw laatste opgeslagen radix.";
			Labels["msg_RadixNotFound"] = "Radix data niet gevonden";
			Labels["msg_RadixDeletedNoLoad"] = "Radix (ID: {0}) succesvol verwijderd, maar kon volgende radix niet laden.";
			Labels["msg_RadixDoesNotExist"] = "Radix (ID: {0}) bestaat niet (meer) in de database.";
			Labels["msg_NoAccess"] = "Radix data niet gevonden of geen toegang.";

			// Validation messages
			Labels["val_MustLogin"] = "U moet ingelogd zijn om gegevens op te slaan.";
			Labels["val_NameRequired"] = "Vul minimaal voornaam OF achternaam in.";
			Labels["val_NameRequiredShort"] = "⚠ Vul minimaal voornaam OF achternaam in";
			Labels["val_Lat90Error"] = "Als latitude graden 90° zijn, moeten minuten en seconden 0 zijn.";
			Labels["val_Long180Error"] = "Als longitude graden 180° zijn, moeten minuten en seconden 0 zijn.";
			Labels["val_CoordinatesRequired"] = "Latitude en Longitude coördinaten zijn verplicht voor radix berekening.";
			Labels["val_NoRadixSelected"] = "Geen radix data geselecteerd om te verwijderen.";
			Labels["val_MustLoginDelete"] = "U moet ingelogd zijn om gegevens te verwijderen.";

			// Error messages
			Labels["err_SaveFailed"] = "Fout bij opslaan: {0}";
			Labels["err_CalculateFailed"] = "Error calculating radix: {0}";
			Labels["err_DeleteFailed"] = "Fout bij verwijderen: {0}";
			Labels["err_LoadFailed"] = "Fout bij laden: {0}";
			Labels["err_RefreshFailed"] = "Fout: {0}";
			Labels["err_NotLoggedIn"] = "Niet ingelogd";

			// Button labels (for future use in HTML)
			Labels["btn_Calculate"] = "🔮 Bereken Radix";
			Labels["btn_Save"] = "💾 Opslaan";
			Labels["btn_Delete"] = "🗑 Verwijderen";
			Labels["btn_Load"] = "📂 Laden";
			Labels["btn_New"] = "🆕 Nieuw";
			Labels["btn_Search"] = "🔍 Zoeken";
			Labels["btn_SelectRadix"] = "-- Selecteer een opgeslagen radix --";

			// Misc
			Labels["lbl_Unknown"] = "Onbekend";
			Labels["lbl_New"] = "Nieuw";
			Labels["lbl_Yes"] = "Ja";
			Labels["lbl_No"] = "Nee";
		}

		[BindProperty]
		public string? Name { get; set; }

		[BindProperty]
		public string? MiddleName { get; set; }

		[BindProperty]
		public string? LastName { get; set; }

		[BindProperty]
		[DataType(DataType.Date)]
		[DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
		public DateTime BirthDate { get; set; }

		[BindProperty]
		public TimeSpan BirthTime { get; set; }

		[BindProperty]
		public string? CityName { get; set; }

		[BindProperty]
		public int? SelectedCityId { get; set; } // WCC_ID of selected city

		[BindProperty]
		public string? Country { get; set; }

		[BindProperty]
		public string? Region { get; set; }

		[BindProperty]
		public string? LatitudeDMS { get; set; }  // Display only from WCC

		[BindProperty]
		public decimal? LatitudeDecimal { get; set; }  // Decimal latitude for display

		[BindProperty]
		public int? LatDegrees { get; set; }  // Manual input: Degrees

		[BindProperty]
		public int? LatMinutes { get; set; }  // Manual input: Minutes

		[BindProperty]
		public int? LatSeconds { get; set; }  // Manual input: Seconds

		[BindProperty]
		public string? Lat_NS { get; set; }  // N or S

		[BindProperty]
		public string? LongitudeDMS { get; set; }  // Display only from WCC

		[BindProperty]
		public decimal? LongitudeDecimal { get; set; }  // Decimal longitude for display

		[BindProperty]
		public int? LongDegrees { get; set; }  // Manual input: Degrees

		[BindProperty]
		public int? LongMinutes { get; set; }  // Manual input: Minutes

		[BindProperty]
		public int? LongSeconds { get; set; }  // Manual input: Seconds

		[BindProperty]
		public string? Long_EW { get; set; }  // E or W

		[BindProperty]
		public decimal? TimeZoneOffset { get; set; }

		[BindProperty]
		public decimal? DSTOffset { get; set; }

		[BindProperty]
		public TimeSpan? GMT { get; set; }  // Calculated GMT/UTC time

		[BindProperty]
		public int HouseSystemType { get; set; } = 1;  // Placidus

		[BindProperty]
		public int LanguageCode { get; set; } = 2;  // Dutch

		[BindProperty]
		public bool IsDST { get; set; } = false;

		[BindProperty]
		public int CurrentURD_ID { get; set; } = 0;  // ID of currently loaded radix data

		// Info fields (readonly display)
		public int? WCC_ID { get; set; }  // WCC_ID from database (city lookup)
		public decimal? SiderealTime { get; set; }  // Sidereal Time in hours
		public bool ManualCoordinate { get; set; }  // True if coordinates were manually adjusted

		public string? ErrorMessage { get; set; }
		public string? SuccessMessage { get; set; }

		// List of saved radix data for dropdown
		public List<UserRadixData> SavedRadixList { get; set; } = new();

		// List of available house systems from database
		public List<HouseSystem> HouseSystemList { get; set; } = new();

		// Cache busting timestamp
		public string PageVersion => DateTime.Now.ToString("yyyyMMddHHmmssfff");

		public CalculateModel(
			RadixService radixService,
			UserRadixDataService userRadixDataService,
			IConfiguration configuration,
			ILogger<CalculateModel> logger)
		{
			_radixService = radixService;
			_userRadixDataService = userRadixDataService;
			_configuration = configuration;
			_logger = logger;
		}

		public async Task OnGetAsync()
		{
			// ✅ Ensure session is loaded before reading values
			await HttpContext.Session.LoadAsync();

			// Get language from session or cookie (set by LanguageController)
			var languageId = GetLanguageId();

			// ========================================================================
			// ✅ STEP 1: Load ALL DATA from MCA_HOROSCOPE_CS database FIRST
			// This ensures we have all placeholders/context before fetching labels
			// ========================================================================

			try
			{
				// Load available house systems from database using session language
				HouseSystemList = await _userRadixDataService.GetHouseSystemsAsync(languageId);
				_logger.LogInformation("Loaded {Count} house systems from database (Language: {Lang})",
					HouseSystemList.Count, languageId);
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Error loading house systems from database");
				// Continue even if house systems fail - fallback list in HTML will be used
				HouseSystemList = new List<HouseSystem>();
			}

			// Load user radix data if logged in
			string? fullName = null;
			int? loadedRadixId = null;

			try
			{
				// Check if user is logged in
				var userName = User.Identity?.Name;
				if (!string.IsNullOrEmpty(userName))
				{
					// Load all saved radix data for dropdown
					SavedRadixList = await _userRadixDataService.GetAllUserRadixDataAsync(userName);

					// Try to load the latest saved radix data for this user
					var savedData = await _userRadixDataService.GetLatestUserRadixDataAsync(userName);

					if (savedData != null)
					{
						LoadRadixData(savedData);

						// Build full name for success message (BEFORE InitializeLabels!)
						fullName = BuildDisplayNameWithoutLabels(savedData);
						loadedRadixId = savedData.URD_ID;

						_logger.LogInformation("Loaded saved radix data for user {User} (ID: {Id}), Name: {Name}", 
							userName, savedData.URD_ID, fullName);
					}
					else
					{
						_logger.LogInformation("No saved radix data found for user {User}", userName);
					}
				}
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Error loading saved radix data");
				// Don't show error to user, just use default values
			}

			// ========================================================================
			// ✅ STEP 2: Initialize labels AFTER data is loaded (future LCM migration point)
			// This is where we'll fetch labels from LCM database with all context available
			// ========================================================================
			InitializeLabels(languageId);

			// ========================================================================
			// ✅ STEP 3: Build messages using labels + data placeholders
			// ========================================================================
			if (fullName != null && loadedRadixId.HasValue)
			{
				SuccessMessage = string.Format(Labels["msg_RadixLoaded"], fullName);
			}

			// Make labels available to JavaScript via ViewData (for client-side use)
			ViewData["Labels"] = Labels;

			_logger.LogInformation("Calculate page loaded - Version: {Version}", PageVersion);
		}

		/// <summary>
		/// Build display name WITHOUT using Labels (for use BEFORE InitializeLabels)
		/// </summary>
		private string BuildDisplayNameWithoutLabels(UserRadixData radix)
		{
			var displayName = "";
			if (!string.IsNullOrEmpty(radix.URD_Name))
			{
				displayName = radix.URD_Name;
				if (!string.IsNullOrEmpty(radix.URD_MiddleName))
				{
					displayName += " " + radix.URD_MiddleName;
				}
				if (!string.IsNullOrEmpty(radix.URD_LastName))
				{
					displayName += " " + radix.URD_LastName;
				}
			}
			else if (!string.IsNullOrEmpty(radix.URD_LastName))
			{
				displayName = radix.URD_LastName;
			}
			else
			{
				displayName = "Onbekend";  // Hardcoded fallback for now
			}
			return displayName;
		}

		/// <summary>
		/// Helper method to load radix data into form fields
		/// </summary>
		private void LoadRadixData(UserRadixData data)
		{
			CurrentURD_ID = data.URD_ID;
			Name = data.URD_Name;
			MiddleName = data.URD_MiddleName;
			LastName = data.URD_LastName;
			BirthDate = data.URD_BirthDay;
			BirthTime = data.URD_BirthTime ?? new TimeSpan(8, 35, 0);
			CityName = data.URD_BirthCity;
			Country = data.URD_Country;
			Region = data.URD_Region;

			// Load DMS string (for display)
			LatitudeDMS = data.URD_Latitude_DMS;
			LongitudeDMS = data.URD_Longitude_DMS;

			// Load decimal coordinates (for display)
			LatitudeDecimal = data.URD_Latitude_Decimal;
			LongitudeDecimal = data.URD_Longitude_Decimal;

			// Parse DMS string into separate fields
			ParseDMSToFields(data.URD_Latitude_DMS, out var latDeg, out var latMin, out var latSec);
			LatDegrees = latDeg;
			LatMinutes = latMin;
			LatSeconds = latSec;
			Lat_NS = data.URD_Lat_NS;

			ParseDMSToFields(data.URD_Longitude_DMS, out var longDeg, out var longMin, out var longSec);
			LongDegrees = longDeg;
			LongMinutes = longMin;
			LongSeconds = longSec;
			Long_EW = data.URD_Long_EW;

			TimeZoneOffset = data.URD_TimeZone;
			IsDST = data.URD_IsDST;
			DSTOffset = data.URD_DSTOffset;
			GMT = data.URD_GMT;  // Load GMT time from database
			HouseSystemType = data.URD_HouseSystem ?? 1;
			LanguageCode = data.URD_LNG_ID ?? 2;

			// Load info fields (readonly display)
			WCC_ID = data.URD_WCC_ID;
			SiderealTime = data.URD_SiderealTime;
			ManualCoordinate = data.URD_ManualCoordinate;
		}

		/// <summary>
		/// Parse DMS string "52° 4' 35" into separate degree, minute, second integers
		/// </summary>
		private void ParseDMSToFields(string? dms, out int? degrees, out int? minutes, out int? seconds)
		{
			degrees = null;
			minutes = null;
			seconds = null;

			if (string.IsNullOrWhiteSpace(dms))
				return;

			try
			{
				var cleanDms = dms.Replace("\"", "").Trim();

				// Extract degrees
				var degreeIndex = cleanDms.IndexOf('°');
				if (degreeIndex >= 0)
				{
					var degreesStr = cleanDms.Substring(0, degreeIndex).Trim();
					if (int.TryParse(degreesStr, out var deg))
						degrees = Math.Abs(deg);
				}

				// Extract minutes
				var minuteIndex = cleanDms.IndexOf('\'');
				if (minuteIndex >= 0 && degreeIndex >= 0)
				{
					var minutesStr = cleanDms.Substring(degreeIndex + 1, minuteIndex - degreeIndex - 1).Trim();
					if (int.TryParse(minutesStr, out var min))
						minutes = min;
				}

				// Extract seconds (as integer, rounding)
				if (minuteIndex >= 0)
				{
					var secondsStr = cleanDms.Substring(minuteIndex + 1).Trim().TrimEnd('\'', '"');
					if (decimal.TryParse(secondsStr, out var sec))
						seconds = (int)Math.Round(sec);
				}
			}
			catch
			{
				// Ignore parsing errors
			}
		}

		/// <summary>
		/// Get current language number from session.
		/// Session is guaranteed to be populated by UseMCALanguageSelector middleware
		/// (seeded from MCA_Language cookie, default 1).
		/// </summary>
		private int GetLanguageId()
		{
			var cookieValue = Request.Cookies["SelectedLanguage"];
			var lngId = int.TryParse(cookieValue, out var parsed) ? parsed : 1;
			_logger.LogWarning(">>> GetLanguageId: Cookie='SelectedLanguage'={Cookie}, Resolved={LngId}", cookieValue ?? "NULL", lngId);
			return lngId;
		}

		/// <summary>
		/// TEST: Simple handler to verify handlers work
		/// </summary>
		public IActionResult OnGetTest()
		{
			return new JsonResult(new { message = "Handler works!", timestamp = DateTime.Now });
		}

		public async Task<IActionResult> OnPostAsync(string? action = "calculate")
		{
			// Custom validation: At least Name OR LastName must be filled
			if (string.IsNullOrWhiteSpace(Name) && string.IsNullOrWhiteSpace(LastName))
			{
				ModelState.AddModelError(string.Empty, "Vul minimaal voornaam OF achternaam in.");
				return Page();
			}

			if (!ModelState.IsValid)
			{
				return Page();
			}

			try
			{
				// Combine date and time
				var birthDateTime = BirthDate.Date + BirthTime;

				// Convert DMS to decimal coordinates
				string? latitudeDMS = BuildDMSString(LatDegrees, LatMinutes, LatSeconds);
				string? longitudeDMS = BuildDMSString(LongDegrees, LongMinutes, LongSeconds);

				decimal? latDecimal = ConvertDMSToDecimal(latitudeDMS ?? LatitudeDMS, Lat_NS);
				decimal? longDecimal = ConvertDMSToDecimal(longitudeDMS ?? LongitudeDMS, Long_EW);

				if (!latDecimal.HasValue || !longDecimal.HasValue)
				{
					ErrorMessage = "Latitude en Longitude coördinaten zijn verplicht voor radix berekening.";
					return Page();
				}

				_logger.LogInformation("Calculating radix for {City} on {DateTime} (Lat: {Lat}, Long: {Long})",
					CityName, birthDateTime, latDecimal, longDecimal);

				// Create request with decimal coordinates
				var request = new MCA_HOROSCOPE_SC.Models.RadixRequest
				{
					BirthDateTime = birthDateTime,
					CityName = CityName ?? string.Empty,
					HouseSystemType = HouseSystemType,
					LanguageId = LanguageCode,
					IsDST = IsDST,
					LatitudeDecimal = latDecimal,
					LongitudeDecimal = longDecimal
				};

				// Calculate radix
				var radixData = await _radixService.CalculateRadixAsync(request);

				// Generate unique session key
				var sessionKey = Guid.NewGuid().ToString();

				// Store input data and result in Session for Result page
				HttpContext.Session.SetString($"RadixData_{sessionKey}", System.Text.Json.JsonSerializer.Serialize(radixData));
				HttpContext.Session.SetString($"InputData_{sessionKey}", System.Text.Json.JsonSerializer.Serialize(new
				{
					Name,
					MiddleName,
					LastName,
					BirthDate = BirthDate.ToString("dd-MM-yyyy"),
					BirthTime = BirthTime.ToString(@"hh\:mm"),
					CityName,
					Country,
					Region,
					LatitudeDMS = latitudeDMS ?? LatitudeDMS,
					Lat_NS,
					LongitudeDMS = longitudeDMS ?? LongitudeDMS,
					Long_EW,
					TimeZoneOffset,
					IsDST,
					HouseSystemType,
					HouseSystemName = GetHouseSystemName(HouseSystemType)
				}));

				// Redirect to result page with session key
				return RedirectToPage("RadixResult", new { id = sessionKey });
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Error calculating radix");
				ErrorMessage = $"Error calculating radix: {ex.Message}";
				return Page();
			}
		}

		/// <summary>
		/// Get house system name from type
		/// </summary>
		private string GetHouseSystemName(int houseSystemType)
		{
			return houseSystemType switch
			{
				1 => "Placidus",
				2 => "Koch",
				3 => "Whole Sign",
				4 => "Equal House (ASC)",
				5 => "Equal House (MC)",
				6 => "Porphyry",
				_ => "Placidus" // Default
			};
		}

		/// <summary>
		/// AJAX handler: Save user radix data (no page refresh)
		/// </summary>
		public async Task<IActionResult> OnPostSaveRadixDataAsync()
		{
			try
			{
				// Initialize labels for AJAX handlers (no OnGet call for POST)
				var languageId = GetLanguageId();
				InitializeLabels(languageId);

				// Get current user (email or username)
				var userName = User.Identity?.Name;
				if (string.IsNullOrEmpty(userName))
				{
					return new JsonResult(new { success = false, message = Labels["val_MustLogin"] });
				}

				// Custom validation: At least Name OR LastName must be filled
				if (string.IsNullOrWhiteSpace(Name) && string.IsNullOrWhiteSpace(LastName))
				{
					return new JsonResult(new { success = false, message = Labels["val_NameRequired"] });
				}

				// Validate DMS coordinates logic
				if (LatDegrees.HasValue && LatDegrees.Value == 90)
				{
					if ((LatMinutes.HasValue && LatMinutes.Value != 0) || (LatSeconds.HasValue && LatSeconds.Value != 0))
					{
						return new JsonResult(new { success = false, message = Labels["val_Lat90Error"] });
					}
				}

				if (LongDegrees.HasValue && LongDegrees.Value == 180)
				{
					if ((LongMinutes.HasValue && LongMinutes.Value != 0) || (LongSeconds.HasValue && LongSeconds.Value != 0))
					{
						return new JsonResult(new { success = false, message = Labels["val_Long180Error"] });
					}
				}

				// Parse GMT time from hidden form field (calculated client-side)
				TimeSpan? gmtTime = null;
				if (Request.Form.TryGetValue("UTTimeHidden", out var utTimeValue) && !string.IsNullOrEmpty(utTimeValue))
				{
					if (TimeSpan.TryParse(utTimeValue, out var parsedTime))
					{
						gmtTime = parsedTime;
					}
				}

				// Convert DMS to decimal coordinates ONLY if decimal values are not already set
				// (Decimal values come directly from city search API or are calculated from DMS input)
				decimal? latDecimal = LatitudeDecimal;
				decimal? longDecimal = LongitudeDecimal;

				_logger.LogWarning(">>> [SAVE DEBUG] LatitudeDecimal from form: {LatDec}", LatitudeDecimal);
				_logger.LogWarning(">>> [SAVE DEBUG] LongitudeDecimal from form: {LongDec}", LongitudeDecimal);

				// If decimal values not set, try to convert from DMS fields
				if (!latDecimal.HasValue || !longDecimal.HasValue)
				{
					_logger.LogWarning(">>> [SAVE DEBUG] Decimal values NOT set, converting from DMS...");
					string? latitudeDMS = BuildDMSString(LatDegrees, LatMinutes, LatSeconds);
					string? longitudeDMS = BuildDMSString(LongDegrees, LongMinutes, LongSeconds);

					latDecimal = ConvertDMSToDecimal(latitudeDMS ?? LatitudeDMS, Lat_NS);
					longDecimal = ConvertDMSToDecimal(longitudeDMS ?? LongitudeDMS, Long_EW);
					_logger.LogWarning(">>> [SAVE DEBUG] Converted to Lat: {Lat}, Long: {Long}", latDecimal, longDecimal);
				}
				else
				{
					_logger.LogWarning(">>> [SAVE DEBUG] Using existing decimal values: Lat={Lat}, Long={Long}", latDecimal, longDecimal);
				}

				// Build DMS strings for display
				string? displayLatDMS = LatitudeDMS ?? BuildDMSString(LatDegrees, LatMinutes, LatSeconds);
				string? displayLongDMS = LongitudeDMS ?? BuildDMSString(LongDegrees, LongMinutes, LongSeconds);

				_logger.LogInformation("Saving coordinates - Lat: {LatDMS} {LatNS} = {LatDec}, Long: {LongDMS} {LongEW} = {LongDec}",
					displayLatDMS, Lat_NS, latDecimal, displayLongDMS, Long_EW, longDecimal);

				// Create UserRadixData object
				var userData = new UserRadixData
				{
					URD_ID = CurrentURD_ID, // BELANGRIJK: Voor UPDATE scenario!
					URD_User = userName,
					URD_Name = Name,
					URD_MiddleName = MiddleName,
					URD_LastName = LastName,
					URD_BirthDay = BirthDate.Date,
					URD_BirthTime = BirthTime,
					URD_GMT = gmtTime,
					URD_BirthCity = CityName,
					URD_Country = Country,
					URD_Region = Region,
					URD_Latitude_DMS = displayLatDMS,
					URD_Lat_NS = Lat_NS,
					URD_Longitude_DMS = displayLongDMS,
					URD_Long_EW = Long_EW,
					URD_Latitude_Decimal = latDecimal,
					URD_Longitude_Decimal = longDecimal,
					URD_TimeZone = TimeZoneOffset,
					URD_IsDST = IsDST,
					URD_DSTOffset = DSTOffset,
					URD_HouseSystem = HouseSystemType,
					URD_LNG_ID = LanguageCode,
					URD_WCC_ID = null,  // Will be set by city search if applicable
					URD_ManualCoordinate = false,  // Will be true if user manually edits coordinates
					URD_SiderealTime = null  // Will be calculated from city details or manual calculation
				};

				// Try to get Sidereal Time from city details
				if (latDecimal.HasValue && longDecimal.HasValue && gmtTime.HasValue)
				{
					try
					{
						var birthDateTime = BirthDate.Date + BirthTime;

						// Try to lookup WCC_ID and ISO2 from city name (NOT coordinates!)
						int? wccId = null;
						string? iso2 = null;

						if (!string.IsNullOrEmpty(CityName))
						{
							try
							{
								_logger.LogWarning("⚠️ ABOUT TO CALL WCC SEARCH: CityName='{City}', BirthDateTime={BirthDateTime}",
									CityName, birthDateTime);

								// Search for city in WCC database to get WCC_ID and ISO2
								var searchResults = await _radixService.SearchCitiesAsync(CityName, birthDateTime);

								_logger.LogWarning("⚠️ WCC SEARCH RESULTS: Count={Count}", searchResults?.Count() ?? 0);

								// Take first match by city name (most likely match)
								var matchingCity = searchResults?.FirstOrDefault();

								if (matchingCity != null)
								{
									wccId = matchingCity.WCC_ID;
									iso2 = matchingCity.IsoCode2;
									userData.URD_WCC_ID = wccId;

									_logger.LogWarning("⚠️ MATCHED CITY: WCC_ID={WccId}, Lat={Lat}, Long={Long}",
										wccId, matchingCity.Lat, matchingCity.Long);
									_logger.LogWarning("⚠️ USER COORDS: Lat={Lat}, Long={Long}",
										latDecimal.Value, longDecimal.Value);

									// Check if coordinates were manually adjusted
									// Compare with tolerance of 0.01 degrees (~1km)
									bool coordsMatch =
										Math.Abs((double)(matchingCity.Lat - latDecimal.Value)) < 0.01 &&
										Math.Abs((double)(matchingCity.Long - longDecimal.Value)) < 0.01;

									userData.URD_ManualCoordinate = !coordsMatch;

									_logger.LogWarning("⚠️ COORDS MATCH: {Match}, ManualCoordinate={Manual}",
										coordsMatch, userData.URD_ManualCoordinate);

									_logger.LogInformation("Found WCC city: WCC_ID={WccId}, ISO2={Iso2}, ManualCoords={Manual}",
										wccId, iso2, userData.URD_ManualCoordinate);
								}
								else
								{
									// No city found - completely manual entry
									iso2 = "XX";
									userData.URD_ManualCoordinate = true;
									_logger.LogWarning("No WCC city found for '{City}' - using ISO2=XX, ManualCoordinate=true", CityName);
								}
							}
							catch (Exception lookupEx)
							{
								_logger.LogWarning(lookupEx, "WCC lookup failed - using default ISO2=XX");
								iso2 = "XX";
								userData.URD_ManualCoordinate = true;
							}
						}
						else
						{
							iso2 = "XX";
							userData.URD_ManualCoordinate = true;
						}

						_logger.LogWarning("⚠️ CALLING SIDEREAL: Date={Date}, Time={Time}, Long={Long}, Offset={Offset}",
							BirthDate.Date, BirthTime, longDecimal.Value, TimeZoneOffset ?? 1.0m);

						// Use precise ephemeris-based calculation with Obliquity correction
						var siderealTime = await _radixService.CalculateSiderealTimeAsync(
							BirthDate.Date,
							BirthTime,
							longDecimal.Value,
							TimeZoneOffset ?? 1.0m  // Default to +1 if not set
						);

						userData.URD_SiderealTime = siderealTime;
						_logger.LogWarning("⚠️ SIDEREAL RESULT: {SiderealTime} hours", userData.URD_SiderealTime);
					}
					catch (Exception siderealEx)
					{
						_logger.LogError(siderealEx, "Failed to calculate Sidereal Time");
					}
				}

				// Save to database
				_logger.LogWarning(">>> DEBUG SAVE: CurrentURD_ID={UrdId}, URD_User={User}, URD_BirthDay={BirthDay}, URD_BirthCity={City}",
					CurrentURD_ID, userName, userData.URD_BirthDay, userData.URD_BirthCity);
				_logger.LogWarning(">>> DEBUG SAVE: userData.URD_ID={UrdId}", userData.URD_ID);
				var savedId = await _userRadixDataService.SaveUserRadixDataAsync(userData);

				_logger.LogInformation("User radix data saved for {User} with ID {Id}", userName, savedId);

				// ✅ AUTO-CALCULATE PLANETS after saving radix! [TEMPORARILY DISABLED FOR TESTING]
				/*
				try
				{
					_logger.LogInformation("🌟 AUTO-CALCULATING planets for URD_ID={UrdId}...", savedId);

					var connStr = MCA_Shared.HELPERS.ConnectionHelper.GetHoroscopeConnectionString(_configuration, _logger);
					using var connection = new SqlConnection(connStr);
					await connection.OpenAsync();

					// Call SP to calculate and save planets
					using var command = new SqlCommand("[HOR].[prc_HOR_GetHoroscopePlanets]", connection);
					command.CommandType = System.Data.CommandType.StoredProcedure;
					command.CommandTimeout = 60; // 60 seconds timeout

					command.Parameters.AddWithValue("@iMethod", "PLANETS_FULL");
					command.Parameters.AddWithValue("@URD_ID", savedId);
					command.Parameters.AddWithValue("@B_Date", BirthDate.Date.ToString("yyyy-MM-dd"));
					command.Parameters.AddWithValue("@B_Time", BirthTime.ToString(@"HH\:mm"));
					command.Parameters.AddWithValue("@LNG", LanguageCode);
					command.Parameters.AddWithValue("@iECHO", 0);

					// Execute and read planets (this will also save them to tbl_HOR_UHP_UserHoroscopePlanets)
					using var reader = await command.ExecuteReaderAsync();
					int planetCount = 0;
					while (await reader.ReadAsync())
					{
						planetCount++;
					}

					_logger.LogInformation("✅ AUTO-CALC SUCCESS: {Count} planets calculated and saved for URD_ID={UrdId}", 
						planetCount, savedId);
				}
				catch (Exception planetEx)
				{
					_logger.LogError(planetEx, "❌ AUTO-CALC PLANETS FAILED for URD_ID={UrdId} - User can manually calculate via Planets page", savedId);
					// Don't fail the save - planets can be calculated manually later
				}
				*/

				// Build full name for success message
				var fullName = BuildDisplayName(new UserRadixData
				{
					URD_Name = Name,
					URD_MiddleName = MiddleName,
					URD_LastName = LastName
				});

				// Format: "000024: Maurice Privé Prive succesvol opgeslagen!"
				var successMessage = string.Format(Labels["msg_RadixSaved"], savedId.ToString("D6"), fullName);

				// Return success with URD_ID
				return new JsonResult(new { success = true, message = successMessage, urdId = savedId });
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Error saving user radix data");
				return new JsonResult(new { success = false, message = string.Format(Labels["err_SaveFailed"], ex.Message) });
			}
		}

		/// <summary>
		/// Build DMS string from separate degree, minute, second integers
		/// Returns format: "52° 4' 35""
		/// </summary>
		private string? BuildDMSString(int? degrees, int? minutes, int? seconds)
		{
			if (!degrees.HasValue)
				return null;

			var deg = degrees.Value;
			var min = minutes ?? 0;
			var sec = seconds ?? 0;

			return $"{deg}° {min}' {sec}\"";
		}

		/// <summary>
		/// Convert DMS (Degrees Minutes Seconds) to Decimal degrees
		/// Format: "52° 4' 60.000000"" with direction "N", "S", "E", or "W"
		/// </summary>
		private decimal? ConvertDMSToDecimal(string? dms, string? direction)
		{
			if (string.IsNullOrWhiteSpace(dms) || string.IsNullOrWhiteSpace(direction))
				return null;

			try
			{
				// Parse DMS string: "52° 4' 60.000000""
				// Remove extra quotes and split by degree, minute, second markers
				var cleanDms = dms.Replace("\"", "").Trim();

				// Extract degrees
				var degreeIndex = cleanDms.IndexOf('°');
				if (degreeIndex < 0) return null;

				var degreesStr = cleanDms.Substring(0, degreeIndex).Trim();
				if (!decimal.TryParse(degreesStr, out var degrees))
					return null;

				// Extract minutes
				var minuteIndex = cleanDms.IndexOf('\'');
				if (minuteIndex < 0) return null;

				var minutesStr = cleanDms.Substring(degreeIndex + 1, minuteIndex - degreeIndex - 1).Trim();
				if (!decimal.TryParse(minutesStr, out var minutes))
					return null;

				// Extract seconds
				var secondsStr = cleanDms.Substring(minuteIndex + 1).Trim().TrimEnd('\'', '"');
				if (!decimal.TryParse(secondsStr, out var seconds))
					return null;

				// Calculate decimal degrees
				decimal decimalDegrees = Math.Abs(degrees) + (minutes / 60m) + (seconds / 3600m);

				// Apply direction (South and West are negative)
				if (direction.ToUpper() == "S" || direction.ToUpper() == "W")
				{
					decimalDegrees = -decimalDegrees;
				}

				return decimalDegrees;
			}
			catch (Exception ex)
			{
				_logger.LogWarning(ex, "Failed to convert DMS '{DMS}' to decimal", dms);
				return null;
			}
		}

		/// <summary>
		/// AJAX handler: Load specific radix data by ID
		/// </summary>
		public async Task<IActionResult> OnGetLoadRadixAsync(int urdId)
		{
			try
			{
				// ========================================================================
				// ✅ STEP 1: Load ALL DATA from database FIRST
				// ========================================================================
				var radixData = await _userRadixDataService.GetRadixDataByIdAsync(urdId);

				if (radixData == null)
				{
					InitializeLabels(GetLanguageId());
					return new JsonResult(new { success = false, message = Labels["msg_RadixNotFound"] });
				}

				// Build full name BEFORE InitializeLabels
				var fullName = BuildDisplayNameWithoutLabels(radixData);

				// ========================================================================
				// ✅ STEP 2: Initialize labels AFTER data is loaded
				// ========================================================================
				InitializeLabels(GetLanguageId());

				// ========================================================================
				// ✅ STEP 3: Build message using labels + data placeholders
				// ========================================================================
				var successMessage = string.Format(Labels["msg_RadixLoaded"], fullName);

				// Parse DMS strings into separate fields for client
				ParseDMSToFields(radixData.URD_Latitude_DMS, out var latDeg, out var latMin, out var latSec);
				ParseDMSToFields(radixData.URD_Longitude_DMS, out var longDeg, out var longMin, out var longSec);

				// Return all data as JSON + pre-built message
				return new JsonResult(new
				{
					success = true,
					message = successMessage,  // ✅ Server-built message with placeholders filled!
					data = new
					{
						urdId = radixData.URD_ID,
						name = radixData.URD_Name,
						middleName = radixData.URD_MiddleName,
						lastName = radixData.URD_LastName,
						birthDate = radixData.URD_BirthDay.ToString("yyyy-MM-dd"),
						birthTime = radixData.URD_BirthTime?.ToString(@"hh\:mm") ?? "",
						gmt = radixData.URD_GMT?.ToString(@"hh\:mm") ?? "",
						cityName = radixData.URD_BirthCity,
						country = radixData.URD_Country,
						region = radixData.URD_Region,
						latitudeDMS = radixData.URD_Latitude_DMS,
						latitudeDecimal = radixData.URD_Latitude_Decimal,
						latDegrees = latDeg,
						latMinutes = latMin,
						latSeconds = latSec,
						lat_NS = radixData.URD_Lat_NS,
						longitudeDMS = radixData.URD_Longitude_DMS,
						longitudeDecimal = radixData.URD_Longitude_Decimal,
						longDegrees = longDeg,
						longMinutes = longMin,
						longSeconds = longSec,
						long_EW = radixData.URD_Long_EW,
						timeZoneOffset = radixData.URD_TimeZone,
						isDST = radixData.URD_IsDST,
						dstOffset = radixData.URD_DSTOffset,
						houseSystemType = radixData.URD_HouseSystem ?? 1,
						languageCode = radixData.URD_LNG_ID ?? 2,
						// ✅ DATABASE INFO velden
						wccId = radixData.URD_WCC_ID,
						siderealTime = radixData.URD_SiderealTime,
						manualCoordinate = radixData.URD_ManualCoordinate
					}
				});
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Error loading radix data for ID: {UrdId}", urdId);

				// Initialize labels for error message
				var languageId = HttpContext.Session.GetInt32("LanguageNumber") ?? 2;
				InitializeLabels(languageId);

				return new JsonResult(new { success = false, message = string.Format(Labels["err_LoadFailed"], ex.Message) });
			}
		}

		/// <summary>
		/// AJAX handler: Get refreshed list of saved radix data for dropdown
		/// </summary>
		public async Task<IActionResult> OnGetRefreshRadixListAsync()
		{
			try
			{
				// Initialize labels
				InitializeLabels(GetLanguageId());

				var userName = User.Identity?.Name;
				if (string.IsNullOrEmpty(userName))
				{
					return new JsonResult(new { success = false, message = Labels["err_NotLoggedIn"] });
				}

				var radixList = await _userRadixDataService.GetAllUserRadixDataAsync(userName);

				var result = radixList.Select(r => new
				{
					urdId = r.URD_ID,
					displayName = BuildDisplayName(r),
					birthInfo = BuildBirthInfo(r)
				}).ToList();

				return new JsonResult(new { success = true, radixList = result });
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Error refreshing radix list");
				return new JsonResult(new { success = false, message = string.Format(Labels["err_RefreshFailed"], ex.Message) });
			}
		}

		/// <summary>
		/// Helper: Build display name from radix data
		/// </summary>
		private string BuildDisplayName(UserRadixData radix)
		{
			var displayName = "";
			if (!string.IsNullOrEmpty(radix.URD_Name))
			{
				displayName = radix.URD_Name;
				if (!string.IsNullOrEmpty(radix.URD_MiddleName))
				{
					displayName += " " + radix.URD_MiddleName;
				}
				if (!string.IsNullOrEmpty(radix.URD_LastName))
				{
					displayName += " " + radix.URD_LastName;
				}
			}
			else if (!string.IsNullOrEmpty(radix.URD_LastName))
			{
				displayName = radix.URD_LastName;
			}
			else
			{
				// Use label if available, fallback to hardcoded
				displayName = Labels.ContainsKey("lbl_Unknown") ? Labels["lbl_Unknown"] : "Onbekend";
			}
			return displayName;
		}

		/// <summary>
		/// Helper: Build birth info string
		/// </summary>
		private string BuildBirthInfo(UserRadixData radix)
		{
			var birthInfo = $"({radix.URD_BirthDay:dd-MM-yyyy})";
			if (!string.IsNullOrEmpty(radix.URD_BirthCity))
			{
				birthInfo += $" - {radix.URD_BirthCity}";
			}
			return birthInfo;
		}

		/// <summary>
		/// AJAX handler: Delete current radix data by URD_ID
		/// Returns Return_URD_ID from stored procedure:
		/// - > 0: URD_ID of last modified record for same user (load it)
		/// - 0: Error during delete
		/// - -2: URD_ID does not exist
		/// </summary>
		public async Task<IActionResult> OnPostDeleteRadixDataAsync()
		{
			try
			{
				// Initialize labels
				InitializeLabels(GetLanguageId());

				// Get current user (email or username)
				var userName = User.Identity?.Name;
				if (string.IsNullOrEmpty(userName))
				{
					return new JsonResult(new { success = false, message = Labels["val_MustLoginDelete"] });
				}

				// Validate URD_ID
				if (CurrentURD_ID <= 0)
				{
					return new JsonResult(new { success = false, message = Labels["val_NoRadixSelected"] });
				}

				_logger.LogInformation("Deleting radix data: User={User}, URD_ID={UrdId}", userName, CurrentURD_ID);

				// Verify that the radix belongs to the current user (security check)
				var radixData = await _userRadixDataService.GetRadixDataByIdAsync(CurrentURD_ID);
				if (radixData == null || radixData.URD_User != userName)
				{
					return new JsonResult(new { success = false, message = Labels["msg_NoAccess"] });
				}

				// Perform delete - returns Return_URD_ID
				var returnUrdId = await _userRadixDataService.DeleteUserRadixDataByIdAsync(CurrentURD_ID);

				_logger.LogInformation("Delete returned Return_URD_ID={ReturnUrdId}", returnUrdId);

				// Process result based on Return_URD_ID value
				if (returnUrdId > 0)
				{
					// User has more records - load the next radix data and return it
					_logger.LogInformation("User has more records - loading URD_ID={NextId}", returnUrdId);

					var nextRadixData = await _userRadixDataService.GetRadixDataByIdAsync(returnUrdId);
					if (nextRadixData == null)
					{
						_logger.LogWarning("Could not load next radix URD_ID={NextId}", returnUrdId);
						return new JsonResult(new
						{
							success = true,
							message = string.Format(Labels["msg_RadixDeletedNoLoad"], CurrentURD_ID),
							action = "new"
						});
					}

					// Parse DMS strings into separate fields
					ParseDMSToFields(nextRadixData.URD_Latitude_DMS, out var latDeg, out var latMin, out var latSec);
					ParseDMSToFields(nextRadixData.URD_Longitude_DMS, out var longDeg, out var longMin, out var longSec);

					// Return the next radix data directly (no second AJAX call needed!)
					return new JsonResult(new
					{
						success = true,
						message = string.Format(Labels["msg_RadixDeletedLoadNext"], CurrentURD_ID, returnUrdId),
						action = "load",
						data = new
						{
							urdId = nextRadixData.URD_ID,
							name = nextRadixData.URD_Name,
							middleName = nextRadixData.URD_MiddleName,
							lastName = nextRadixData.URD_LastName,
							birthDate = nextRadixData.URD_BirthDay.ToString("yyyy-MM-dd"),
							birthTime = nextRadixData.URD_BirthTime?.ToString(@"hh\:mm") ?? "",
							gmt = nextRadixData.URD_GMT?.ToString(@"hh\:mm") ?? "",
							cityName = nextRadixData.URD_BirthCity,
							country = nextRadixData.URD_Country,
							region = nextRadixData.URD_Region,
							latitudeDMS = nextRadixData.URD_Latitude_DMS,
							latitudeDecimal = nextRadixData.URD_Latitude_Decimal,
							latDegrees = latDeg,
							latMinutes = latMin,
							latSeconds = latSec,
							lat_NS = nextRadixData.URD_Lat_NS,
							longitudeDMS = nextRadixData.URD_Longitude_DMS,
							longitudeDecimal = nextRadixData.URD_Longitude_Decimal,
							longDegrees = longDeg,
							longMinutes = longMin,
							longSeconds = longSec,
							long_EW = nextRadixData.URD_Long_EW,
							timeZoneOffset = nextRadixData.URD_TimeZone,
							isDST = nextRadixData.URD_IsDST,
							dstOffset = nextRadixData.URD_DSTOffset,
							houseSystemType = nextRadixData.URD_HouseSystem ?? 1,
							languageCode = nextRadixData.URD_LNG_ID ?? 2,
							// ✅ DATABASE INFO velden
							wccId = nextRadixData.URD_WCC_ID,
							siderealTime = nextRadixData.URD_SiderealTime,
							manualCoordinate = nextRadixData.URD_ManualCoordinate
						}
					});
				}
				else if (returnUrdId == -2)
				{
					// URD_ID does not exist
					_logger.LogWarning("URD_ID={UrdId} does not exist", CurrentURD_ID);
					return new JsonResult(new
					{
						success = false,
						message = string.Format(Labels["msg_RadixDoesNotExist"], CurrentURD_ID),
						action = "new"
					});
				}
				else // returnUrdId == 0 or other error
				{
					// No more records for this user OR error during delete
					_logger.LogInformation("No more records for user or delete completed - Return_URD_ID={ReturnId}", returnUrdId);
					return new JsonResult(new
					{
						success = true,
						message = string.Format(Labels["msg_RadixDeletedLast"], CurrentURD_ID),
						action = "new"
					});
				}
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Error deleting user radix data");
				return new JsonResult(new { success = false, message = string.Format(Labels["err_DeleteFailed"], ex.Message), action = "none" });
			}
		}

		/// <summary>
		/// AJAX handler: Calculate radix and return session key for result page
		/// </summary>
		public async Task<IActionResult> OnPostCalculateRadixAsync()
		{
			// Initialize labels
			var languageId = GetLanguageId();
			InitializeLabels(languageId);

			// Custom validation: At least Name OR LastName must be filled
			if (string.IsNullOrWhiteSpace(Name) && string.IsNullOrWhiteSpace(LastName))
			{
				return new JsonResult(new { success = false, message = Labels["val_NameRequired"] });
			}

			try
			{
				// Combine date and time
				var birthDateTime = BirthDate.Date + BirthTime;

				// Convert DMS to decimal coordinates
				string? latitudeDMS = BuildDMSString(LatDegrees, LatMinutes, LatSeconds);
				string? longitudeDMS = BuildDMSString(LongDegrees, LongMinutes, LongSeconds);

				decimal? latDecimal = ConvertDMSToDecimal(latitudeDMS ?? LatitudeDMS, Lat_NS);
				decimal? longDecimal = ConvertDMSToDecimal(longitudeDMS ?? LongitudeDMS, Long_EW);

				if (!latDecimal.HasValue || !longDecimal.HasValue)
				{
					return new JsonResult(new { success = false, message = Labels["val_CoordinatesRequired"] });
				}

				_logger.LogInformation("Calculating radix for {City} on {DateTime} (Lat: {Lat}, Long: {Long})",
					CityName, birthDateTime, latDecimal, longDecimal);

				// Create request with decimal coordinates
				var request = new MCA_HOROSCOPE_SC.Models.RadixRequest
				{
					BirthDateTime = birthDateTime,
					CityName = CityName ?? string.Empty,
					HouseSystemType = HouseSystemType,
					LanguageId = languageId,
					IsDST = IsDST,
					LatitudeDecimal = latDecimal,
					LongitudeDecimal = longDecimal
				};

				// Calculate radix
				var radixData = await _radixService.CalculateRadixAsync(request);

				// Generate unique session key
				var sessionKey = Guid.NewGuid().ToString();

				// Store input data and result in Session for Result page
				HttpContext.Session.SetString($"RadixData_{sessionKey}", System.Text.Json.JsonSerializer.Serialize(radixData));
				HttpContext.Session.SetString($"InputData_{sessionKey}", System.Text.Json.JsonSerializer.Serialize(new
				{
					Name,
					MiddleName,
					LastName,
					BirthDate = BirthDate.ToString("dd-MM-yyyy"),
					BirthTime = BirthTime.ToString(@"hh\:mm"),
					CityName,
					Country,
					Region,
					LatitudeDMS = latitudeDMS ?? LatitudeDMS,
					Lat_NS,
					LongitudeDMS = longitudeDMS ?? LongitudeDMS,
					Long_EW,
					TimeZoneOffset,
					IsDST,
					HouseSystemType,
					HouseSystemName = GetHouseSystemName(HouseSystemType)
				}));

				_logger.LogInformation("Radix calculated successfully, session key: {Key}", sessionKey);

				// Return session key to client
				return new JsonResult(new { success = true, sessionKey = sessionKey });
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Error calculating radix");
				return new JsonResult(new { success = false, message = string.Format(Labels["err_CalculateFailed"], ex.Message) });
			}
		}

		/// <summary>
		/// AJAX handler: Search for cities by name
		/// </summary>
		public async Task<IActionResult> OnGetSearchCitiesAsync(string cityName, DateTime? birthDate = null)
		{
			try
			{
				if (string.IsNullOrWhiteSpace(cityName))
				{
					return new JsonResult(new List<CitySearchResult>());
				}

				var searchDate = birthDate ?? DateTime.Today;
				var cities = await _radixService.SearchCitiesAsync(cityName, searchDate);

				return new JsonResult(cities);
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Error searching cities for: {CityName}", cityName);
				return new JsonResult(new { error = ex.Message });
			}
		}

		/// <summary>
		/// AJAX handler: Get detailed city information
		/// </summary>
		public async Task<IActionResult> OnGetCityDetailsAsync(int wccId, DateTime? birthDate = null)
		{
			try
			{
				if (wccId <= 0)
				{
					return new JsonResult(new { error = "Invalid WCC_ID" });
				}

				var searchDate = birthDate ?? DateTime.Today;
				var cityDetails = await _radixService.GetCityDetailsAsync(wccId, searchDate);

				return new JsonResult(cityDetails);
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Error getting city details for WCC_ID: {WccId}", wccId);
				return new JsonResult(new { error = ex.Message });
			}
		}
	}
}
