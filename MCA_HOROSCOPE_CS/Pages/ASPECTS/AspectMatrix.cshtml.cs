// =============================================================================
// Created: 2025-01-30
// File: AspectMatrix.cshtml.cs
// Location: /Pages/ASPECTS/AspectMatrix.cshtml.cs
// Purpose: Page model for aspect matrix display (klassieke grid weergave)
// =============================================================================

using MCA_HOROSCOPE_CS.Models;
using MCA_HOROSCOPE_CS.Services;
using MCA_HOROSCOPE_SC.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace MCA_HOROSCOPE_CS.Pages.ASPECTS
{
	[Microsoft.AspNetCore.Mvc.ResponseCache(Duration = 0, Location = Microsoft.AspNetCore.Mvc.ResponseCacheLocation.None, NoStore = true)]
	public class AspectMatrixModel : PageModel
	{
		private readonly UserRadixDataService _userRadixDataService;
		private readonly RadixService _radixService;
		private readonly PlanetService _planetService;
		private readonly MCA_Shared.Services.LcmService _lcmService;
		private readonly IConfiguration _configuration;
		private readonly ILogger<AspectMatrixModel> _logger;

		public Dictionary<(int CardId, int LabelNumber), string> LcmLabels { get; set; } = new();

		// ✅ Planet-Planet Aspect Grid
		public List<UserAspect> Aspects { get; set; } = new();
		public AspectGridData AspectGrid { get; set; } = new();
		public List<(int Number, string Symbol, string Name, string CssClass)> LegendAspects { get; set; } = new();

		// ✅ Shared data
		public UserRadixData? RadixData { get; set; }
		public List<UserRadixData> SavedRadixList { get; set; } = new();
		public List<MCA_HOROSCOPE_SC.Models.UserHoroscopePlanet> PlanetPositions { get; set; } = new();
		public string? ErrorMessage { get; set; }
		public string? SuccessMessage { get; set; }

		public AspectMatrixModel(
			UserRadixDataService userRadixDataService,
			RadixService radixService,
			PlanetService planetService,
			MCA_Shared.Services.LcmService lcmService,
			IConfiguration configuration,
			ILogger<AspectMatrixModel> logger)
		{
			_userRadixDataService = userRadixDataService;
			_radixService = radixService;
			_planetService = planetService;
			_lcmService = lcmService;
			_configuration = configuration;
			_logger = logger;
		}

		public string GetLabel(int cardId, int labelNumber)
			=> MCA_Shared.Services.LcmService.GetLabel(LcmLabels, cardId, labelNumber);

		private int ResolveLanguageId()
			=> MCA_Shared.Services.LcmService.ResolveLanguageId(HttpContext);

		public async Task OnGetAsync(int? urdId = null, int live = 0, decimal? lat = null, decimal? lon = null)
		{
			try
			{
				ViewData["ActivePage"] = "AspectMatrix";
				int languageId = ResolveLanguageId();
				LcmLabels = await _lcmService.GetLabelsForFormAsync(1, 4, languageId);

				if (live == 1)
				{
					await LoadLiveLocalMatrixAsync(languageId, lat, lon);
					return;
				}

				var userName = User.Identity?.Name;
				if (string.IsNullOrEmpty(userName))
				{
					ErrorMessage = "U moet ingelogd zijn om de aspect matrix te bekijken.";
					return;
				}

				SavedRadixList = await _userRadixDataService.GetAllUserRadixDataAsync(userName);

				UserRadixData? targetRadix = null;
				int? effectiveUrdId = UserRadixDataService.ResolveActiveUrdId(HttpContext, urdId);

				if (effectiveUrdId.HasValue)
				{
					targetRadix = await _userRadixDataService.GetRadixDataByIdAsync(effectiveUrdId.Value);

					if (targetRadix == null || !MCA_Shared.HELPERS.SecurityHelper.CanAccessRadix(User, targetRadix.URD_User))
					{
						if (urdId.HasValue)
						{
							ErrorMessage = "Radix niet gevonden of geen toegang.";
							return;
						}
						targetRadix = null;
					}
				}

				if (targetRadix == null)
				{
					targetRadix = await _userRadixDataService.GetLatestUserRadixDataAsync(userName);
				}

				if (targetRadix == null)
				{
					ErrorMessage = "Geen radix data gevonden. Ga eerst naar Calculate om een radix te maken.";
					return;
				}

				RadixData = targetRadix;
				UserRadixDataService.SetActiveUrdId(HttpContext, targetRadix.URD_ID, targetRadix.URD_HTY_Number);

				_logger.LogInformation("📍 Using Radix URD_ID: {UrdId} for user: {UserName}", RadixData.URD_ID, userName);

				// ✅ Load Planet-Planet aspects
				Aspects = await LoadAspectsFromDatabaseAsync(RadixData.URD_ID);

				// ✅ LOAD PLANET DEFINITIONS (taalgevoelig)
				var planetDefinitions = await LoadPlanetDefinitionsAsync();

				// ✅ Build Planet-Planet grid
				AspectGrid = BuildAspectGrid(Aspects, planetDefinitions);

				// ✅ ALTIJD planeet positions laden (ook zonder aspecten!)
				PlanetPositions = await LoadPlanetPositionsAsync(RadixData.URD_ID);

				// ✅ Laad actieve aspect-legenda uit tbl_HOR_UAT_UserAspectType (taalgevoelig)
				LegendAspects = await LoadAspectLegendAsync(RadixData.URD_ID);

				// ✅ Log wat we ontvangen van de database
				_logger.LogInformation("🔢 Database returned {Count} planets with APN numbers: {Numbers}", 
					PlanetPositions.Count,
					string.Join(", ", PlanetPositions.Select(p => $"{p.UHP_APN_Number}({p.PlanetSymbol})")));

				// ✅ Sorteer EXACT zoals matrix rows: op DisplayOrder van grid.Planets
				var sortedPlanets = new List<MCA_HOROSCOPE_SC.Models.UserHoroscopePlanet>();
				foreach (var gridPlanet in AspectGrid.Planets.OrderBy(gp => gp.DisplayOrder))
				{
					var planet = PlanetPositions.FirstOrDefault(p => p.UHP_APN_Number == gridPlanet.PlanetNumber);
					if (planet != null)
					{
						sortedPlanets.Add(planet);
						_logger.LogDebug("  ✓ Planet {APN}({Symbol}) in Huis {House}", 
							planet.UHP_APN_Number, planet.PlanetSymbol, planet.HouseNumber);
					}
					else
					{
						_logger.LogWarning("  ✗ Missing planet {APN} (expected at position {Order})", 
							gridPlanet.PlanetNumber, gridPlanet.DisplayOrder);
					}
				}
				PlanetPositions = sortedPlanets;

				_logger.LogInformation("✅ Final planet list order: {Order}", 
					string.Join(", ", PlanetPositions.Select(p => $"{p.UHP_APN_Number}({p.PlanetSymbol})")));

				if (!Aspects.Any())
				{
					SuccessMessage = "Matrix wordt getoond zonder aspecten. Ga naar Aspects pagina om aspecten te berekenen en op te slaan.";
				}
				else
				{
					_logger.LogInformation("Aspect grid built: {Count} planet-planet aspects loaded", Aspects.Count);
				}
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Error loading aspect matrix");
				ErrorMessage = $"Fout bij laden: {ex.Message}";
			}
		}

		private async Task LoadLiveLocalMatrixAsync(int languageId, decimal? lat, decimal? lon)
		{
			DateTime localNow = DateTime.Now;
			DateTime utcNow = DateTime.UtcNow;
			decimal useLat = lat ?? 52.0705m;
			decimal useLon = lon ?? 4.3007m;

			RadixData = new UserRadixData
			{
				URD_ID = 0,
				URD_Name = "MCA-HOROSCOPE",
				URD_BirthDay = localNow,
				URD_BirthTime = localNow.TimeOfDay,
				URD_BirthCity = "Local"
			};

			var radixData = await _radixService.CalculateRadixAsync(new RadixRequest
			{
				BirthDateTime = utcNow,
				CityName = "Local",
				HouseSystemType = 1,
				LanguageId = languageId,
				IsDST = TimeZoneInfo.Local.IsDaylightSavingTime(localNow),
				LatitudeDecimal = useLat,
				LongitudeDecimal = useLon
			});

			var planets = (await _planetService.GetPlanetsFullAsync(utcNow.Date, utcNow.TimeOfDay, languageId))
				.Where(p => p.APN_Number <= 15)
				.OrderBy(p => p.APN_Number)
				.ToList();

			var rules = new (int num, string sym, string name, double deg, double maxOrb)[]
			{
				(1, "☌", "Conjunction", 0, 8),
				(2, "⚹", "Sextile",     60, 6),
				(3, "□", "Square",      90, 8),
				(4, "△", "Trine",       120, 8),
				(5, "☍", "Opposition",  180, 8)
			};

			Aspects = new List<UserAspect>();
			for (int i = 0; i < planets.Count; i++)
			{
				for (int j = i + 1; j < planets.Count; j++)
				{
					double diff = Math.Abs((double)planets[i].Longitude_Decimal - (double)planets[j].Longitude_Decimal);
					if (diff > 180.0) diff = 360.0 - diff;

					foreach (var r in rules)
					{
						double orb = Math.Abs(diff - r.deg);
						if (orb <= r.maxOrb)
						{
							Aspects.Add(new UserAspect
							{
								UHA_Base_APN_Number = planets[i].APN_Number,
								UHA_Target_APN_Number = planets[j].APN_Number,
								UHA_AspectSymbol = r.sym,
								UHA_AspectName = r.name,
								UHA_OrbDistance = (decimal)Math.Round(orb, 2),
								UHA_IsValidAspect = 1
							});
							break;
						}
					}
				}
			}

			var planetDefinitions = await LoadPlanetDefinitionsAsync();
			AspectGrid = BuildAspectGrid(Aspects, planetDefinitions);

			PlanetPositions = planets.Select(p => new MCA_HOROSCOPE_SC.Models.UserHoroscopePlanet
			{
				UHP_APN_Number = p.APN_Number,
				PlanetSymbol = p.APN_Symbol,
				PlanetName = p.APN_Name,
				SignSymbol = p.ASI_Symbol,
				UHP_str_PlanetCoordinate = p.str_PlanetCoordinate,
				UHP_Direction = p.Direction,
				HouseNumber = ResolveHouseForLive(radixData.Houses, (double)p.Longitude_Decimal)
			}).ToList();

			var sorted = new List<MCA_HOROSCOPE_SC.Models.UserHoroscopePlanet>();
			foreach (var gp in AspectGrid.Planets.OrderBy(gp => gp.DisplayOrder))
			{
				var match = PlanetPositions.FirstOrDefault(p => p.UHP_APN_Number == gp.PlanetNumber);
				if (match != null) sorted.Add(match);
			}
			PlanetPositions = sorted;
			LegendAspects = await LoadAspectLegendAsync(0);
		}

		private static int ResolveHouseForLive(List<House> houses, double lon)
		{
			var ordered = houses.OrderBy(h => h.HouseNumber).ToList();
			if (ordered.Count != 12) return 1;
			for (int i = 0; i < 12; i++)
			{
				double start = ordered[i].Longitude;
				double end = ordered[(i + 1) % 12].Longitude;
				if (start <= end)
				{
					if (lon >= start && lon < end) return ordered[i].HouseNumber;
				}
				else
				{
					if (lon >= start || lon < end) return ordered[i].HouseNumber;
				}
			}
			return 1;
		}

		private async Task<List<UserAspect>> LoadAspectsFromDatabaseAsync(int urdId)
		{
			var aspects = new List<UserAspect>();

			_logger.LogInformation("🔍 Loading aspects from database for URD_ID: {UrdId}", urdId);

			try
			{
				var connStr = MCA_Shared.HELPERS.ConnectionHelper.GetHoroscopeConnectionString(_configuration, _logger);
				using var connection = new SqlConnection(connStr);
				await connection.OpenAsync();
				var languageNumber = ResolveLanguageId();

				// ✅ USE NEW SP: prc_HOR_GAD_GetAspectData
				var command = new SqlCommand("[HOR].[prc_HOR_GAD_GetAspectData]", connection)
				{
					CommandType = System.Data.CommandType.StoredProcedure
				};

				command.Parameters.AddWithValue("@iMethod", "PLANET_ASPECTS");
				command.Parameters.AddWithValue("@Full", 2);  // VIEW mode - returns data with planet names
				command.Parameters.AddWithValue("@URD_ID", urdId);
				command.Parameters.AddWithValue("@LNG", languageNumber);

				using var reader = await command.ExecuteReaderAsync();
				while (await reader.ReadAsync())
				{
					aspects.Add(new UserAspect
					{
						UHA_Base_APN_Number = reader.GetInt32(reader.GetOrdinal("UHA_Base_APN_Number")),
						UHA_Target_APN_Number = reader.GetInt32(reader.GetOrdinal("UHA_Target_APN_Number")),
						UHA_AspectSymbol = reader.IsDBNull(reader.GetOrdinal("UHA_AspectSymbol")) ? "" : reader.GetString(reader.GetOrdinal("UHA_AspectSymbol")),
						UHA_AspectName = reader.IsDBNull(reader.GetOrdinal("UHA_AspectName")) ? "" : reader.GetString(reader.GetOrdinal("UHA_AspectName")),
						UHA_OrbDistance = reader.IsDBNull(reader.GetOrdinal("UHA_OrbDistance")) ? null : reader.GetDecimal(reader.GetOrdinal("UHA_OrbDistance")),
						UHA_IsValidAspect = 1,
						BasePlanetSymbol = reader.IsDBNull(reader.GetOrdinal("BasePlanetSymbol")) ? "" : reader.GetString(reader.GetOrdinal("BasePlanetSymbol")),
						BasePlanetName = reader.IsDBNull(reader.GetOrdinal("BasePlanetName")) ? "" : reader.GetString(reader.GetOrdinal("BasePlanetName")),
						TargetPlanetSymbol = reader.IsDBNull(reader.GetOrdinal("TargetPlanetSymbol")) ? "" : reader.GetString(reader.GetOrdinal("TargetPlanetSymbol")),
						TargetPlanetName = reader.IsDBNull(reader.GetOrdinal("TargetPlanetName")) ? "" : reader.GetString(reader.GetOrdinal("TargetPlanetName"))
					});
				}

				_logger.LogInformation("✅ Loaded {Count} total aspects from database for URD_ID: {UrdId}", aspects.Count, urdId);

				if (aspects.Any())
				{
					var validCount = aspects.Count(a => a.UHA_IsValidAspect == 1);
					_logger.LogInformation("📊 Valid aspects: {ValidCount} of {TotalCount}", validCount, aspects.Count);

					var firstAspect = aspects.First();
					_logger.LogInformation("📝 First aspect: Base={Base}, Target={Target}, Symbol={Symbol}, Valid={Valid}",
						firstAspect.UHA_Base_APN_Number, firstAspect.UHA_Target_APN_Number,
						firstAspect.UHA_AspectSymbol, firstAspect.UHA_IsValidAspect);
				}
				else
				{
					_logger.LogWarning("⚠️ NO ASPECTS found in database for URD_ID: {UrdId}!", urdId);
				}
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "❌ Error loading aspects for URD_ID: {UrdId}", urdId);
			}

				return aspects;
			}

			/// <summary>
			/// Load planet positions (taalgevoelig) voor matrix headers
			/// </summary>
			private async Task<List<MCA_HOROSCOPE_SC.Models.UserHoroscopePlanet>> LoadPlanetPositionsAsync(int urdId)
		{
			var planets = new List<MCA_HOROSCOPE_SC.Models.UserHoroscopePlanet>();

			try
			{
				var languageNumber = ResolveLanguageId();

				var connStr = MCA_Shared.HELPERS.ConnectionHelper.GetHoroscopeConnectionString(_configuration, _logger);
				using var connection = new SqlConnection(connStr);
				await connection.OpenAsync();

				// ✅ USE SAVED PLANETS: GET_SAVED_PLANETS method
				var command = new SqlCommand("[HOR].[prc_HOR_GetHoroscopePlanets]", connection)
				{
					CommandType = System.Data.CommandType.StoredProcedure
				};

				command.Parameters.AddWithValue("@iMethod", "GET_SAVED_PLANETS");
				command.Parameters.AddWithValue("@URD_ID", urdId);
				command.Parameters.AddWithValue("@LNG", languageNumber);
				command.Parameters.AddWithValue("@iECHO", 0);

				using var reader = await command.ExecuteReaderAsync();
				while (await reader.ReadAsync())
				{
					planets.Add(new MCA_HOROSCOPE_SC.Models.UserHoroscopePlanet
					{
						UHP_APN_Number = reader.GetInt32(reader.GetOrdinal("UHP_APN_Number")),
						PlanetSymbol = reader.IsDBNull(reader.GetOrdinal("APN_Symbol")) ? "" : reader.GetString(reader.GetOrdinal("APN_Symbol")),
						PlanetName = reader.IsDBNull(reader.GetOrdinal("APN_Name")) ? "" : reader.GetString(reader.GetOrdinal("APN_Name")),
						SignSymbol = reader.IsDBNull(reader.GetOrdinal("ASI_Symbol")) ? "" : reader.GetString(reader.GetOrdinal("ASI_Symbol")),
						SignName = reader.IsDBNull(reader.GetOrdinal("ASI_Name")) ? "" : reader.GetString(reader.GetOrdinal("ASI_Name")),
						UHP_str_PlanetCoordinate = reader.IsDBNull(reader.GetOrdinal("UHP_str_PlanetCoordinate")) ? "" : reader.GetString(reader.GetOrdinal("UHP_str_PlanetCoordinate")),
						UHP_Direction = reader.IsDBNull(reader.GetOrdinal("UHP_Direction")) ? "" : reader.GetString(reader.GetOrdinal("UHP_Direction")),
						UHP_Longitude_Decimal = reader.IsDBNull(reader.GetOrdinal("UHP_Longitude_Decimal")) ? 0 : reader.GetDecimal(reader.GetOrdinal("UHP_Longitude_Decimal")),
						HouseNumber = reader.IsDBNull(reader.GetOrdinal("House_Number")) ? null : reader.GetInt32(reader.GetOrdinal("House_Number"))  // ✅ NIEUW!
					});
				}

				_logger.LogInformation("Loaded {Count} planet positions for URD_ID: {UrdId}", planets.Count, urdId);

				if (planets.Any())
				{
					_logger.LogInformation("Planet APN numbers loaded: {Numbers}",
						string.Join(", ", planets.Select(p => p.UHP_APN_Number)));
				}
				else
				{
					_logger.LogWarning("⚠️ NO PLANET POSITIONS found in database for URD_ID: {UrdId}! Table might be empty.", urdId);
				}
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Error loading planet positions for URD_ID: {UrdId}", urdId);
			}

			return planets;
		}

		/// <summary>
		/// Load planet definitions (taalgevoelig) voor matrix headers
		/// </summary>
		private async Task<List<(int Number, string Symbol, string Name, int Order)>> LoadPlanetDefinitionsAsync()
		{
			var definitions = new List<(int Number, string Symbol, string Name, int Order)>();

			try
			{
				var languageNumber = ResolveLanguageId();

				var connStr = MCA_Shared.HELPERS.ConnectionHelper.GetHoroscopeConnectionString(_configuration, _logger);
				using var connection = new SqlConnection(connStr);
				await connection.OpenAsync();

				using var command = new SqlCommand("[HOR].[prc_HOR_GetHoroscopePlanets]", connection);
				command.CommandType = System.Data.CommandType.StoredProcedure;

				command.Parameters.AddWithValue("@iMethod", "GET_PLANET_NAMES");
				command.Parameters.AddWithValue("@LNG", languageNumber);
				command.Parameters.AddWithValue("@iECHO", 0);

				using var reader = await command.ExecuteReaderAsync();
				while (await reader.ReadAsync())
				{
					var number = reader.GetInt32(reader.GetOrdinal("APN_Number"));
					definitions.Add((
						Number: number,
						Symbol: reader.IsDBNull(reader.GetOrdinal("APN_Symbol")) ? "" : reader.GetString(reader.GetOrdinal("APN_Symbol")),
						Name: reader.IsDBNull(reader.GetOrdinal("APN_Name")) ? "" : reader.GetString(reader.GetOrdinal("APN_Name")),
						Order: number
					));
				}

				_logger.LogInformation("✅ Loaded {Count} planet definitions using SP for language {Lang} (includes house cusps 101-112: {HasCusps})", 
					definitions.Count, 
					languageNumber,
					definitions.Any(d => d.Number >= 101));

				// Debug: Log which objects are loaded
				if (definitions.Any(d => d.Number >= 101))
				{
					var cusps = definitions.Where(d => d.Number >= 101).ToList();
					_logger.LogInformation("   House cusps found: {Cusps}", string.Join(", ", cusps.Select(c => $"{c.Number}={c.Symbol}")));
				}
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Error loading planet definitions for AspectMatrix");
			}

			return definitions;
		}

		private AspectGridData BuildAspectGrid(List<UserAspect> aspects, List<(int Number, string Symbol, string Name, int Order)> planetDefinitions)
		{
			var grid = new AspectGridData();

			// ✅ ROW PLANETS: Alle objecten (1-13 planeten + 101-112 huizen) = 25 rijen
			grid.Planets = planetDefinitions
				.Select(p => new GridPlanet
				{
					PlanetNumber = p.Number,
					Symbol = p.Symbol,
					Name = p.Name,
					DisplayOrder = p.Order
				})
				.OrderBy(p => p.DisplayOrder)
				.ToList();

			// ✅ COLUMN PLANETS: Alleen planeten 1-13 (huizen hebben geen aspecten met huizen!)
			grid.ColumnPlanets = planetDefinitions
				.Where(p => p.Number < 100)  // Alleen planeten, geen huizen
				.Select(p => new GridPlanet
				{
					PlanetNumber = p.Number,
					Symbol = p.Symbol,
					Name = p.Name,
					DisplayOrder = p.Order
				})
				.OrderBy(p => p.DisplayOrder)
				.ToList();

			_logger.LogInformation("🔢 Building aspect grid: {Rows} rows (all objects) × {Cols} columns (planets only)", 
				grid.Planets.Count, grid.ColumnPlanets.Count);

			// ✅ Build grid: 25 rows × 13 columns
			for (int rowIndex = 0; rowIndex < grid.Planets.Count; rowIndex++)
			{
				var rowPlanet = grid.Planets[rowIndex];

				for (int colIndex = 0; colIndex < grid.ColumnPlanets.Count; colIndex++)
				{
					var colPlanet = grid.ColumnPlanets[colIndex];
					var key = $"{rowPlanet.PlanetNumber}_{colPlanet.PlanetNumber}";

					if (rowPlanet.PlanetNumber == colPlanet.PlanetNumber)
					{
						grid.Grid[key] = new AspectGridCell
						{
							RowPlanetNumber = rowPlanet.PlanetNumber,
							ColPlanetNumber = colPlanet.PlanetNumber,
							IsDiagonal = true,
							CssClass = "diagonal"
						};
					}
					else if (rowIndex > colIndex)
					{
						// Lower triangle: show aspects
						grid.Grid[key] = new AspectGridCell
						{
							RowPlanetNumber = rowPlanet.PlanetNumber,
							ColPlanetNumber = colPlanet.PlanetNumber,
							IsDiagonal = false,
							CssClass = "empty"
						};
					}
					else
					{
						// Upper triangle: disabled (for planet-planet portion)
						// But for house rows (rowIndex 13-24), all columns are active!
						var isHouseRow = rowPlanet.PlanetNumber >= 101;
						grid.Grid[key] = new AspectGridCell
						{
							RowPlanetNumber = rowPlanet.PlanetNumber,
							ColPlanetNumber = colPlanet.PlanetNumber,
							IsDiagonal = false,
							CssClass = isHouseRow ? "empty" : "disabled"
						};
					}
				}
			}

			var validAspects = aspects.Where(a => a.UHA_IsValidAspect == 1).ToList();
			var addedAspectCount = 0;
			var skippedAspectCount = 0;

			_logger.LogInformation("Processing {Count} valid aspects for grid", validAspects.Count);

			foreach (var aspect in validAspects)
			{
				var basePlanet = aspect.UHA_Base_APN_Number;
				var targetPlanet = aspect.UHA_Target_APN_Number;

				// Houses never form aspects with other houses (only objects with house cusps)
				if (basePlanet >= 101 && targetPlanet >= 101) continue;

				// Check if base/target are in rows and columns
				var baseInRows = grid.Planets.Any(p => p.PlanetNumber == basePlanet);
				var targetInRows = grid.Planets.Any(p => p.PlanetNumber == targetPlanet);
				var baseInCols = grid.ColumnPlanets.Any(p => p.PlanetNumber == basePlanet);
				var targetInCols = grid.ColumnPlanets.Any(p => p.PlanetNumber == targetPlanet);

				// Determine row and column for grid key
				int rowPlanet = 0;
				int colPlanet = 0;

				// Case 1: Base is house (101+), target is planet (1-13) → Row=Base, Col=Target
				if (basePlanet >= 101 && targetPlanet < 100)
				{
					rowPlanet = basePlanet;  // House in row
					colPlanet = targetPlanet; // Planet in column
				}
				// Case 2: Base is planet (1-13), target is house (101+) → Row=Target, Col=Base (swap!)
				else if (basePlanet < 100 && targetPlanet >= 101)
				{
					rowPlanet = targetPlanet; // House in row (swapped!)
					colPlanet = basePlanet;   // Planet in column (swapped!)
				}
				// Case 3: Both planets → use lower triangle logic
				else if (basePlanet < 100 && targetPlanet < 100)
				{
					var baseIndex = grid.Planets.FindIndex(p => p.PlanetNumber == basePlanet);
					var targetIndex = grid.Planets.FindIndex(p => p.PlanetNumber == targetPlanet);

					if (baseIndex > targetIndex)
					{
						rowPlanet = basePlanet;
						colPlanet = targetPlanet;
					}
					else if (targetIndex > baseIndex)
					{
						rowPlanet = targetPlanet;
						colPlanet = basePlanet;
					}
					else
					{
						continue; // Same planet (diagonal)
					}
				}
				// Case 4: Both houses → skip (not in our grid!)
				else
				{
					_logger.LogDebug("Skipping house-house aspect: {Base} - {Target}", basePlanet, targetPlanet);
					skippedAspectCount++;
					continue;
				}

				// Verify row and column are valid
				if (!baseInRows && !targetInRows)
				{
					_logger.LogDebug("Skipping aspect: Neither {Base} nor {Target} in rows", basePlanet, targetPlanet);
					skippedAspectCount++;
					continue;
				}

				if (!baseInCols && !targetInCols)
				{
					_logger.LogDebug("Skipping aspect: Neither {Base} nor {Target} in columns", basePlanet, targetPlanet);
					skippedAspectCount++;
					continue;
				}

				var key = $"{rowPlanet}_{colPlanet}";

				if (grid.Grid.ContainsKey(key))
				{
					var cell = grid.Grid[key];
					cell.AspectSymbol = aspect.UHA_AspectSymbol;
					cell.AspectName = aspect.UHA_AspectName;
					cell.OrbDistance = aspect.UHA_OrbDistance;
					cell.IsValidAspect = true;
					cell.CssClass = GetAspectCssClass(aspect.UHA_AspectSymbol);
					addedAspectCount++;

					_logger.LogDebug("Added aspect to grid [{Key}]: {Base} - {Target} = {Symbol}", 
						key, basePlanet, targetPlanet, aspect.UHA_AspectSymbol);
				}
				else
				{
					_logger.LogWarning("⚠️ Grid key not found: {Key} for aspect {Base} - {Target}", 
						key, basePlanet, targetPlanet);
				}
			}

			_logger.LogInformation("Grid population: {Added} aspects added, {Skipped} aspects skipped (planets not in grid)", 
				addedAspectCount, skippedAspectCount);

				return grid;
			}

			private string GetAspectCssClass(string? aspectSymbol)
			{
				return aspectSymbol switch
				{
					"☌" => "aspect-conjunction",
					"⚹" => "aspect-sextile",
					"□" => "aspect-square",
					"△" => "aspect-trine",
					"☍" => "aspect-opposition",
					"⚺" => "aspect-semisextile",
					"⚼" => "aspect-quincunx",
					"∠" => "aspect-semisquare",
					_ => "aspect-other"
				};
			}

			private async Task<List<(int Number, string Symbol, string Name, string CssClass)>> LoadAspectLegendAsync(int urdId)
			{
				var list = new List<(int Number, string Symbol, string Name, string CssClass)>();
				var languageNumber = ResolveLanguageId();

				try
				{
					var connStr = MCA_Shared.HELPERS.ConnectionHelper.GetHoroscopeConnectionString(_configuration, _logger);
					using var connection = new SqlConnection(connStr);
					await connection.OpenAsync();

					const string uatSql = @"
						SELECT UAT_Number, UAT_Symbol, UAT_Name
						FROM [HOR].[tbl_HOR_UAT_UserAspectType]
						WHERE UTA_URD_ID = @URD_ID
						  AND UAT_LNG_Number = @LNG
						  AND UAT_Active = 1
						ORDER BY UAT_Number;";

					using (var cmd = new SqlCommand(uatSql, connection))
					{
						cmd.Parameters.AddWithValue("@URD_ID", urdId);
						cmd.Parameters.AddWithValue("@LNG", languageNumber);
						using var reader = await cmd.ExecuteReaderAsync();
						while (await reader.ReadAsync())
						{
							var num = reader.GetInt32(0);
							var sym = reader.IsDBNull(1) ? "" : reader.GetString(1).Trim();
							var name = reader.IsDBNull(2) ? "" : reader.GetString(2).Trim();
							list.Add((num, sym, name, GetAspectCssClass(sym)));
						}
					}

					if (list.Count == 0)
					{
						const string atdSql = @"
							SELECT ATD_Number, ATD_Symbol, ATD_Name
							FROM [HOR].[tbl_HOR_ATD_AspectTypeDefault]
							WHERE ATD_Lng_Number = @LNG
							  AND ATD_Active = 1
							  AND ATD_Deletestatus = 0
							ORDER BY ATD_Number;";

						using var cmd = new SqlCommand(atdSql, connection);
						cmd.Parameters.AddWithValue("@LNG", languageNumber);
						using var reader = await cmd.ExecuteReaderAsync();
						while (await reader.ReadAsync())
						{
							var num = reader.GetInt32(0);
							var sym = reader.IsDBNull(1) ? "" : reader.GetString(1).Trim();
							var name = reader.IsDBNull(2) ? "" : reader.GetString(2).Trim();
							list.Add((num, sym, name, GetAspectCssClass(sym)));
						}
					}
				}
				catch (Exception ex)
				{
					_logger.LogError(ex, "Error loading aspect legend for URD_ID {UrdId}", urdId);
				}

				return list;
			}
		}
		}
