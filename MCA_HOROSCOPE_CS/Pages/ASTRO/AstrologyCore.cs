
using SwissEphNet;
using System.Text.Json;

namespace MCA_Kaballa_CS.Pages.ASTRO
{
	// --- 1. Data Models ---
	public class FullChart
	{
		public List<PlanetPosition> Planets { get; set; } = new List<PlanetPosition>();
		public List<HousePosition> Houses { get; set; } = new List<HousePosition>();
		public PlanetPosition? Ascendant { get; set; }
		public PlanetPosition? Midheaven { get; set; }
		public List<AspectResult> Aspects { get; set; } = new List<AspectResult>();
	}

	public class PlanetPosition
	{
		public required string Name { get; set; }
		public required string Sign { get; set; }
		public double Degree { get; set; }
		public bool IsRetrograde { get; set; }
		public double FullDegree { get; set; }
	}

	public class HousePosition
	{
		public int Number { get; set; }
		public required PlanetPosition Data { get; set; }
	}

	public class AspectResult
	{
		public required string PlanetA { get; set; }
		public required string PlanetB { get; set; }
		public required string AspectType { get; set; }
		public required string Symbol { get; set; }
		public double Orb { get; set; }
		public required string Reading { get; set; }
	}

	public class ReadingEntry
	{
		public required string PlanetA { get; set; }
		public required string Aspect { get; set; }
		public required string PlanetB { get; set; }
		public required string Text { get; set; }
	}

	// --- 2. The Interpretation System ---
	public static class AstrologyReadings
	{
		private static Dictionary<string, string> _library = new Dictionary<string, string>();

		public static void LoadFromFile(string filePath)
		{
			if (!File.Exists(filePath)) return;
			try
			{
				string jsonContent = File.ReadAllText(filePath);
				var entries = JsonSerializer.Deserialize<List<ReadingEntry>>(jsonContent);
				_library.Clear();

				if (entries != null)
				{
					foreach (var entry in entries)
					{
						var planets = new List<string> { entry.PlanetA, entry.PlanetB };
						planets.Sort();
						string key = $"{planets[0]}-{entry.Aspect}-{planets[1]}";
						if (!_library.ContainsKey(key)) _library.Add(key, entry.Text);
					}
				}
			}
			catch { /* Handle JSON errors silently or log them */ }
		}

		public static string GetReading(string planetA, string aspect, string planetB)
		{
			var planets = new List<string> { planetA, planetB };
			planets.Sort();
			string key = $"{planets[0]}-{aspect}-{planets[1]}";
			return _library.ContainsKey(key) ? _library[key] : "Interpretation not yet added to database.";
		}
	}

	// --- 3. The Calculation Engine ---
	public class AstrologyService : IDisposable
	{
		private readonly SwissEph _swe;
		private readonly string _ephePath;

		public AstrologyService(string ephemerisPath)
		{
			_swe = new SwissEph();
			_ephePath = ephemerisPath;

				// Hook the event
				_swe.OnLoadFile += OnLoadFileHandler;

				// Set the path
				_swe.swe_set_ephe_path(_ephePath);
			}

			// CORRECTED METHOD SIGNATURE
			private void OnLoadFileHandler(object? sender, LoadFileEventArgs e)
		{
			// 1. Build the full path
			string fullPath = System.IO.Path.Combine(_ephePath, e.FileName);

			// 2. Check if the file exists on the disk
			if (System.IO.File.Exists(fullPath))
			{
				// 3. USE REFLECTION (This bypasses the compiler error)
				// We ask the object: "Do you have a property named 'Stream' or 'Opener'?"
				var type = e.GetType();
				var streamProp = type.GetProperty("Stream");
				var openerProp = type.GetProperty("Opener");

				// Case A: The library expects a direct Stream (Newer versions)
				if (streamProp != null && streamProp.CanWrite)
				{
					var fs = new System.IO.FileStream(fullPath, System.IO.FileMode.Open, System.IO.FileAccess.Read);
					streamProp.SetValue(e, fs);
				}
				// Case B: The library expects a Function/Delegate (Older/Portable versions)
				else if (openerProp != null && openerProp.CanWrite)
				{
					// Create a function that returns the stream
					Func<System.IO.Stream> openerFunc = () =>
						new System.IO.FileStream(fullPath, System.IO.FileMode.Open, System.IO.FileAccess.Read);

					openerProp.SetValue(e, openerFunc);
				}
			}
		}

		public FullChart CalculateFullChart(DateTime utcTime, double lat, double lon)
		{
			var chart = new FullChart();

			// Convert to Julian Day
			double jul_day_ut = _swe.swe_julday(utcTime.Year, utcTime.Month, utcTime.Day,
												utcTime.Hour + (utcTime.Minute / 60.0), SwissEph.SE_GREG_CAL);

			// Planets
			int[] planetIds = { SwissEph.SE_SUN, SwissEph.SE_MOON, SwissEph.SE_MERCURY, SwissEph.SE_VENUS,
								SwissEph.SE_MARS, SwissEph.SE_JUPITER, SwissEph.SE_SATURN,
								SwissEph.SE_URANUS, SwissEph.SE_NEPTUNE, SwissEph.SE_PLUTO };

			foreach (int pId in planetIds)
			{
				double[] xx = new double[6];
				string err = "";
				// Use Moshier (No file) first to test calculation, then Files if available
				int flags = SwissEph.SEFLG_SWIEPH | SwissEph.SEFLG_SPEED;

				_swe.swe_calc_ut(jul_day_ut, pId, flags, xx, ref err);

				// Fallback to Moshier if file failed to load
				if (!string.IsNullOrEmpty(err) && !err.Contains("OK"))
				{
					flags = SwissEph.SEFLG_MOSEPH | SwissEph.SEFLG_SPEED;
					_swe.swe_calc_ut(jul_day_ut, pId, flags, xx, ref err);
				}
				chart.Planets.Add(FormatBody(_swe.swe_get_planet_name(pId), xx[0], xx[3]));
			}

			// Houses
			double[] cusps = new double[13];
			double[] ascmc = new double[10];
			_swe.swe_houses(jul_day_ut, lat, lon, 'P', cusps, ascmc);

			chart.Ascendant = FormatBody("Ascendant", ascmc[0], 0);
			chart.Midheaven = FormatBody("Midheaven", ascmc[1], 0);

			for (int i = 1; i <= 12; i++)
				chart.Houses.Add(new HousePosition { Number = i, Data = FormatBody($"House {i}", cusps[i], 0) });

			chart.Aspects = CalculateAspects(chart.Planets);
			return chart;
		}

		// ... Keep FormatBody, CalculateAspects, and GetAspect exactly as they were ...
		private PlanetPosition FormatBody(string name, double longitude, double speed)
		{
			// (Copy from previous version)
			longitude %= 360;
			if (longitude < 0) longitude += 360;
			string[] signs = { "Aries", "Taurus", "Gemini", "Cancer", "Leo", "Virgo", "Libra", "Scorpio", "Sagittarius", "Capricorn", "Aquarius", "Pisces" };
			int signIndex = (int)(longitude / 30);
			return new PlanetPosition
			{
				Name = name,
				Sign = signs[signIndex],
				Degree = Math.Round(longitude - (signIndex * 30), 2),
				IsRetrograde = speed < 0,
				FullDegree = longitude
			};
		}

		private List<AspectResult> CalculateAspects(List<PlanetPosition> planets)
		{
			// (Copy from previous version)
			var aspects = new List<AspectResult>();
			for (int i = 0; i < planets.Count; i++)
			{
				for (int j = i + 1; j < planets.Count; j++)
				{
					double diff = Math.Abs(planets[i].FullDegree - planets[j].FullDegree);
					if (diff > 180) diff = 360 - diff;
					var aspect = GetAspect(diff);
					if (aspect != null)
					{
						aspect.PlanetA = planets[i].Name;
						aspect.PlanetB = planets[j].Name;
						aspect.Reading = AstrologyReadings.GetReading(aspect.PlanetA, aspect.AspectType, aspect.PlanetB);
						aspects.Add(aspect);
					}
				}
			}
			return aspects;
		}

		private AspectResult GetAspect(double angle)
		{
			// (Copy from previous version)
			if (angle < 8) return new AspectResult { AspectType = "Conjunction", Symbol = "☌", Orb = angle, PlanetA = "", PlanetB = "", Reading = "" };
			if (Math.Abs(angle - 180) < 8) return new AspectResult { AspectType = "Opposition", Symbol = "☍", Orb = Math.Abs(angle - 180), PlanetA = "", PlanetB = "", Reading = "" };
			if (Math.Abs(angle - 120) < 8) return new AspectResult { AspectType = "Trine", Symbol = "△", Orb = Math.Abs(angle - 120), PlanetA = "", PlanetB = "", Reading = "" };
			if (Math.Abs(angle - 90) < 8) return new AspectResult { AspectType = "Square", Symbol = "□", Orb = Math.Abs(angle - 90), PlanetA = "", PlanetB = "", Reading = "" };
			if (Math.Abs(angle - 60) < 6) return new AspectResult { AspectType = "Sextile", Symbol = "⚹", Orb = Math.Abs(angle - 60), PlanetA = "", PlanetB = "", Reading = "" };
			return null!;
		}

		public void Dispose() { _swe.swe_close(); }
	}
}