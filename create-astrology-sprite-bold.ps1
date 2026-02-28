# PowerShell Script to create BOLD version of astrology sprite sheet
# Created: 2025-01-02
# This creates a bold version by adding stroke to filled paths

$inputFile = "MCA_Shared\wwwroot\images\astrology-symbols-etsy.svg"
$outputFile = "MCA_Shared\wwwroot\images\astrology-symbols-etsy-bold.svg"

Write-Host "Creating BOLD version of astrology sprite sheet..." -ForegroundColor Cyan

# Read the original sprite sheet
$content = Get-Content $inputFile -Raw

# Replace all symbol IDs to add "-bold" suffix
$content = $content -replace 'id="planet-([^"]+)"', 'id="planet-$1-bold"'
$content = $content -replace 'id="sign-([^"]+)"', 'id="sign-$1-bold"'
$content = $content -replace 'id="aspect-([^"]+)"', 'id="aspect-$1-bold"'

# Add bold effect to all paths by adding stroke (uniform stroke-width for all)
$content = $content -replace '<path\s+([^>]*id="[^"]+")([^>]*)d="', '<path $1 style="fill: currentColor; stroke: currentColor; stroke-width: 10; paint-order: stroke fill;" $2 d="'

# Save the bold version
Set-Content -Path $outputFile -Value $content -Encoding UTF8

Write-Host "✅ BOLD sprite sheet created: $outputFile" -ForegroundColor Green
Write-Host ""
Write-Host "📝 Changes made:" -ForegroundColor Cyan
Write-Host "   - All symbol IDs now end with '-bold'" -ForegroundColor White
Write-Host "   - All symbols: stroke-width 10px (uniform)" -ForegroundColor White
Write-Host "   - Paint order set to stroke-fill for better rendering" -ForegroundColor White
Write-Host ""
Write-Host "💡 Usage in HTML:" -ForegroundColor Yellow
Write-Host '   Normal: <svg><use href="#planet-sun"></use></svg>' -ForegroundColor White
Write-Host '   Bold:   <svg><use href="#planet-sun-bold"></use></svg>' -ForegroundColor White
Write-Host ""
Write-Host "⚙️  Adjust stroke-width value in script if needed" -ForegroundColor Gray
