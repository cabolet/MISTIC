# PowerShell Script to combine purchased Etsy SVGs into one sprite sheet
# Created: 2025-01-02

$outputFile = "MCA_Shared\wwwroot\images\astrology-symbols-etsy.svg"
$planetPath = "MCA_Shared\wwwroot\IMAGE\HOROSCOPE\PLANETS\SVG"
$zodiacPath = "MCA_Shared\wwwroot\IMAGE\HOROSCOPE\ZODIAC\SVG"
$aspectPath = "MCA_Shared\wwwroot\IMAGE\HOROSCOPE\ASPECTS\SVG"

# Start sprite sheet
$spriteContent = @"
<svg xmlns="http://www.w3.org/2000/svg" style="display: none;">
  <!-- PLANETS -->

"@

# Process Planet SVGs
$planetFiles = @(
    @{File="01_P_Sun.svg"; Id="planet-sun"},
    @{File="02_P_Moon.svg"; Id="planet-moon"},
    @{File="03_P_Mercury.svg"; Id="planet-mercury"},
    @{File="04_P_Venus.svg"; Id="planet-venus"},
    @{File="05_P_Mars.svg"; Id="planet-mars"},
    @{File="06_P_Jupiter.svg"; Id="planet-jupiter"},
    @{File="07_P_Saturn.svg"; Id="planet-saturn"},
    @{File="08_P_Uranus.svg"; Id="planet-uranus"},
    @{File="09_P_Neptune.svg"; Id="planet-neptune"},
    @{File="10_P_Pluto.svg"; Id="planet-pluto"},
    @{File="11_P_Ascending Node.svg"; Id="planet-north-node"},
    @{File="21_P_Descending Node.svg"; Id="planet-south-node"},
    @{File="12_P_Chiron.svg"; Id="planet-chiron"},
    @{File="13_P_ParsFortuna.svg"; Id="planet-pars"}
)

foreach ($planet in $planetFiles) {
    $filePath = Join-Path $planetPath $planet.File
    if (Test-Path $filePath) {
        Write-Host "Processing: $($planet.File)"
        
        [xml]$svgXml = Get-Content $filePath
        $viewBox = $svgXml.svg.viewBox
        
        # Extract the inner content (remove svg wrapper)
        $innerContent = $svgXml.svg.InnerXml
        
        # Add as symbol
        $spriteContent += @"
  <!-- $($planet.Id) -->
  <symbol id="$($planet.Id)" viewBox="$viewBox">
$innerContent
  </symbol>

"@
    } else {
        Write-Warning "File not found: $filePath"
    }
}

$spriteContent += @"
  <!-- ZODIAC SIGNS -->

"@

# Process Zodiac SVGs
$zodiacFiles = @(
    @{File="01_S_Aries.svg"; Id="sign-aries"},
    @{File="02_S_Taurus.svg"; Id="sign-taurus"},
    @{File="03_S_Gemini.svg"; Id="sign-gemini"},
    @{File="04_S_Cancer.svg"; Id="sign-cancer"},
    @{File="05_S_Leo.svg"; Id="sign-leo"},
    @{File="06_S_Virgo.svg"; Id="sign-virgo"},
    @{File="07_S_Libra.svg"; Id="sign-libra"},
    @{File="08_S_Scorpio.svg"; Id="sign-scorpio"},
    @{File="09_S_Sagittarius.svg"; Id="sign-sagittarius"},
    @{File="10_S_Capricorn.svg"; Id="sign-capricorn"},
    @{File="11_S_Aquarius.svg"; Id="sign-aquarius"},
    @{File="12_S_Pisces.svg"; Id="sign-pisces"}
)

foreach ($zodiac in $zodiacFiles) {
    $filePath = Join-Path $zodiacPath $zodiac.File
    if (Test-Path $filePath) {
        Write-Host "Processing: $($zodiac.File)"
        
        [xml]$svgXml = Get-Content $filePath
        $viewBox = $svgXml.svg.viewBox
        
        # Extract the inner content
        $innerContent = $svgXml.svg.InnerXml
        
        # Add as symbol
        $spriteContent += @"
  <!-- $($zodiac.Id) -->
  <symbol id="$($zodiac.Id)" viewBox="$viewBox">
$innerContent
  </symbol>

"@
    } else {
        Write-Warning "File not found: $filePath"
    }
}

$spriteContent += @"
  <!-- ASPECTS -->

"@

# Process Aspect SVGs
$aspectFiles = @(
    @{File="Conjunction.svg"; Id="aspect-conjunction"},
    @{File="Opposition.svg"; Id="aspect-opposition"},
    @{File="Quincunx.svg"; Id="aspect-quincunx"},
    @{File="Semi Square.svg"; Id="aspect-semi-square"},
    @{File="Semisextile.svg"; Id="aspect-semisextile"},
    @{File="Sesquiquadrate.svg"; Id="aspect-sesquiquadrate"},
    @{File="Sextile.svg"; Id="aspect-sextile"},
    @{File="Square.svg"; Id="aspect-square"},
    @{File="Trine.svg"; Id="aspect-trine"}
)

foreach ($aspect in $aspectFiles) {
    $filePath = Join-Path $aspectPath $aspect.File
    if (Test-Path $filePath) {
        Write-Host "Processing: $($aspect.File)"
        
        [xml]$svgXml = Get-Content $filePath
        $viewBox = $svgXml.svg.viewBox
        
        # Extract the inner content
        $innerContent = $svgXml.svg.InnerXml
        
        # Add as symbol
        $spriteContent += @"
  <!-- $($aspect.Id) -->
  <symbol id="$($aspect.Id)" viewBox="$viewBox">
$innerContent
  </symbol>

"@
    } else {
        Write-Warning "File not found: $filePath"
    }
}

# Close SVG
$spriteContent += "</svg>"

# Write to file
Set-Content -Path $outputFile -Value $spriteContent -Encoding UTF8
Write-Host "✅ Sprite sheet created: $outputFile" -ForegroundColor Green
Write-Host "Total symbols: $($planetFiles.Count + $zodiacFiles.Count + $aspectFiles.Count)" -ForegroundColor Cyan
