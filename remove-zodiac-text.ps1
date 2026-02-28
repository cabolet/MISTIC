# PowerShell script to remove text labels from zodiac SVG files
# Removes the second <path> element which contains the text

$svgFolder = "W:\WEB\VS\MISTIC\MCA_HOROSCOPE_CS\wwwroot\IMAGE\HOROSCOPE\ZODIAC\SVG"
$files = Get-ChildItem -Path $svgFolder -Filter "*.svg" | Where-Object { $_.Name -match '^\d+_.*\.svg$' }

Write-Host "Found $($files.Count) zodiac SVG files" -ForegroundColor Cyan

foreach ($file in $files) {
    Write-Host "Processing: $($file.Name)" -ForegroundColor Yellow
    
    # Read the SVG content
    $content = Get-Content $file.FullName -Raw
    
    # Parse as XML
    [xml]$xml = $content
    
    # Get the <g> element (should be the first one)
    $gElement = $xml.svg.g
    
    if ($gElement -and $gElement.path.Count -ge 2) {
        # Remove the second path (the text)
        $pathToRemove = $gElement.path[1]
        $gElement.RemoveChild($pathToRemove) | Out-Null
        
        Write-Host "  ✓ Removed text path from $($file.Name)" -ForegroundColor Green
        
        # Save the modified XML
        $xml.Save($file.FullName)
    } else {
        Write-Host "  ! Unexpected structure in $($file.Name)" -ForegroundColor Red
    }
}

Write-Host "`n✅ Done! All zodiac text labels removed." -ForegroundColor Green
Write-Host "Refresh your browser to see the changes." -ForegroundColor Cyan
