// =============================================================================
// Created: 2024-12-30
// File: RadixRenderer.cs
// Location: /Services/RadixRenderer.cs
// Purpose: Pure C# server-side SVG rendering for horoscope radix charts
//          ZERO JavaScript dependencies - complete server-side rendering
// =============================================================================

using MCA_Horoscope_Web.Models;
using Microsoft.Extensions.Logging;
using System.Text;

namespace MCA_Horoscope_Web.Services
{
    public class RadixRenderer
    {
        // SVG Configuration
        private const int SVG_WIDTH = 800;
        private const int SVG_HEIGHT = 800;
        private const int CENTER_X = 400;
        private const int CENTER_Y = 400;

        // Radii
        private const int RADIUS_OUTER = 350;       // Outer edge (zodiac wheel)
        private const int RADIUS_ZODIAC = 320;      // Zodiac sign symbols
        private const int RADIUS_HOUSES = 300;      // House cusps endpoints
        private const int RADIUS_PLANETS = 260;     // Planet placement circle
        private const int RADIUS_INNER = 100;       // Inner circle

        private readonly ILogger<RadixRenderer> _logger;

        public RadixRenderer(ILogger<RadixRenderer> logger)
        {
            _logger = logger;
        }

        /// <summary>
        /// Generate complete SVG radix chart
        /// </summary>
        public string GenerateSVG(RadixData radixData)
        {
            _logger.LogInformation("Generating SVG for radix chart");

            var svg = new StringBuilder();

            // SVG Header
            svg.AppendLine($@"<svg width=""{SVG_WIDTH}"" height=""{SVG_HEIGHT}"" viewBox=""0 0 {SVG_WIDTH} {SVG_HEIGHT}"" xmlns=""http://www.w3.org/2000/svg"">");

            // Define styles
            svg.AppendLine(@"
  <defs>
    <style>
      .zodiac-line { stroke: #333; stroke-width: 1; fill: none; }
      .house-line { stroke: #666; stroke-width: 2; fill: none; }
      .house-line-intercepted { stroke: #999; stroke-width: 1; stroke-dasharray: 5,5; fill: none; }
      .planet-symbol { font-family: Arial, sans-serif; font-size: 20px; fill: #000; text-anchor: middle; }
      .planet-position { font-family: Arial, sans-serif; font-size: 12px; fill: #666; text-anchor: middle; }
      .aspect-line { stroke-width: 1; fill: none; opacity: 0.6; }
      .zodiac-symbol { font-family: Arial, sans-serif; font-size: 24px; fill: #000; text-anchor: middle; }
      .house-number { font-family: Arial, sans-serif; font-size: 14px; fill: #666; text-anchor: middle; }
    </style>
  </defs>");

            // Draw components
            DrawZodiacCircle(svg);
            DrawHouses(svg, radixData.Houses);
            DrawAspects(svg, radixData.Aspects);
            DrawPlanets(svg, radixData.Planets);

            svg.AppendLine("</svg>");

            _logger.LogInformation("SVG generation completed");
            return svg.ToString();
        }

        /// <summary>
        /// Draw outer zodiac wheel with 12 signs
        /// </summary>
        private void DrawZodiacCircle(StringBuilder svg)
        {
            svg.AppendLine("  <!-- Zodiac Circle -->");

            // Outer circle
            svg.AppendLine($@"  <circle cx=""{CENTER_X}"" cy=""{CENTER_Y}"" r=""{RADIUS_OUTER}"" class=""zodiac-line"" />");

            // Inner circle
            svg.AppendLine($@"  <circle cx=""{CENTER_X}"" cy=""{CENTER_Y}"" r=""{RADIUS_INNER}"" class=""zodiac-line"" />");

            // 12 zodiac divisions (30° each, starting from Aries at 0°)
            string[] zodiacSymbols = { "♈", "♉", "♊", "♋", "♌", "♍", "♎", "♏", "♐", "♑", "♒", "♓" };

            for (int i = 0; i < 12; i++)
            {
                double angleStart = i * 30.0;
                double angleEnd = (i + 1) * 30.0;

                // Division line
                var (x1, y1) = PolarToCartesian(angleStart, RADIUS_INNER);
                var (x2, y2) = PolarToCartesian(angleStart, RADIUS_OUTER);
                svg.AppendLine($@"  <line x1=""{x1:F2}"" y1=""{y1:F2}"" x2=""{x2:F2}"" y2=""{y2:F2}"" class=""zodiac-line"" />");

                // Zodiac symbol in middle of segment
                double angleMid = angleStart + 15.0;
                var (xSymbol, ySymbol) = PolarToCartesian(angleMid, RADIUS_ZODIAC);
                svg.AppendLine($@"  <text x=""{xSymbol:F2}"" y=""{ySymbol + 8:F2}"" class=""zodiac-symbol"">{zodiacSymbols[i]}</text>");
            }
        }

        /// <summary>
        /// Draw house cusps with intercepted detection
        /// </summary>
        private void DrawHouses(StringBuilder svg, List<House> houses)
        {
            svg.AppendLine("  <!-- House Cusps -->");

            for (int i = 0; i < houses.Count; i++)
            {
                var house = houses[i];
                var (x1, y1) = PolarToCartesian(house.Longitude, RADIUS_INNER);
                var (x2, y2) = PolarToCartesian(house.Longitude, RADIUS_HOUSES);

                // Determine if house is intercepted
                string cssClass = house.IsIntercepted ? "house-line-intercepted" : "house-line";

                svg.AppendLine($@"  <line x1=""{x1:F2}"" y1=""{y1:F2}"" x2=""{x2:F2}"" y2=""{y2:F2}"" class=""{cssClass}"" />");

                // House number
                var (xNum, yNum) = PolarToCartesian(house.Longitude + 15, RADIUS_HOUSES - 30);
                svg.AppendLine($@"  <text x=""{xNum:F2}"" y=""{yNum + 5:F2}"" class=""house-number"">{house.HouseNumber}</text>");
            }
        }

        /// <summary>
        /// Draw planets with symbols and positions
        /// </summary>
        private void DrawPlanets(StringBuilder svg, List<Planet> planets)
        {
            svg.AppendLine("  <!-- Planets -->");

            foreach (var planet in planets)
            {
                var (x, y) = PolarToCartesian(planet.Longitude, RADIUS_PLANETS);

                // Planet symbol
                svg.AppendLine($@"  <text x=""{x:F2}"" y=""{y + 7:F2}"" class=""planet-symbol"">{planet.PlanetSymbol}</text>");

                // Position text (below symbol)
                svg.AppendLine($@"  <text x=""{x:F2}"" y=""{y + 24:F2}"" class=""planet-position"">{planet.FormattedPosition}</text>");

                // Retrograde indicator
                if (planet.IsRetrograde)
                {
                    svg.AppendLine($@"  <text x=""{x + 12:F2}"" y=""{y + 4:F2}"" class=""planet-position"">℞</text>");
                }
            }
        }

        /// <summary>
        /// Draw aspect lines between planets
        /// </summary>
        private void DrawAspects(StringBuilder svg, List<Aspect> aspects)
        {
            svg.AppendLine("  <!-- Aspects -->");

            foreach (var aspect in aspects)
            {
                // Get planet positions on inner circle to avoid cluttering center
                var (x1, y1) = PolarToCartesian(aspect.Planet1Longitude, RADIUS_INNER + 20);
                var (x2, y2) = PolarToCartesian(aspect.Planet2Longitude, RADIUS_INNER + 20);

                svg.AppendLine($@"  <line x1=""{x1:F2}"" y1=""{y1:F2}"" x2=""{x2:F2}"" y2=""{y2:F2}"" class=""aspect-line"" stroke=""{aspect.Color}"" />");
            }
        }

        /// <summary>
        /// Convert astrological longitude to SVG Cartesian coordinates
        /// Astro: 0° = Aries (9 o'clock position), counter-clockwise
        /// SVG: 0° = 3 o'clock, clockwise
        /// </summary>
        private (double x, double y) PolarToCartesian(double astroLongitude, double radius)
        {
            // Convert astrological longitude to SVG angle
            // Aries 0° should be at 9 o'clock (left), which is 180° in SVG
            // We need to mirror and rotate
            double svgAngle = (180 - astroLongitude) % 360;

            // Convert to radians
            double radians = svgAngle * Math.PI / 180.0;

            // Calculate Cartesian coordinates
            double x = CENTER_X + (radius * Math.Cos(radians));
            double y = CENTER_Y + (radius * Math.Sin(radians));

            return (x, y);
        }
    }
}
