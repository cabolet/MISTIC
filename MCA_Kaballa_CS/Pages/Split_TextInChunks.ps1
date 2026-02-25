# Path to your file (adjust as needed)
$filePath = "W:\WEB\WWWROOT\MCA_KABALL_CS\MCA_Kaballa_CS\Pages\FRAMESET\CONTENT\v2_045_XXX_Kaballa_Calc.cshtml.cs"

# Read the entire file as one string
$content = Get-Content $filePath -Raw

# Define chunk size (9000 characters is safe under 10k)
$chunkSize = 9000

# Split into chunks
for ($i = 0; $i -lt $content.Length; $i += $chunkSize) {
    $chunk = $content.Substring($i, [Math]::Min($chunkSize, $content.Length - $i))
    $chunkFile = "{0}\chunk_{1}.txt" -f (Split-Path $filePath), (($i / $chunkSize) + 1)
    Set-Content -Path $chunkFile -Value $chunk -Encoding UTF8
    Write-Host "Created $chunkFile"
}

