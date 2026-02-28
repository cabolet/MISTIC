# =============================================================================
# Generate SQL script voor DAT.tbl_DAT_CTZ_CountryTimezones
# =============================================================================
# DOEL: Genereer complete CREATE TABLE + INSERT statements ZONDER database te raken
# SOURCE: Haalt data uit FIX_DST_Historical_Netherlands.sql
# OUTPUT: D:\GIT\GIT-PROJECTS\MISTIC_SQL\MCA_HOROSCOPE_SQL\CREATESTRUCTURE\DEVELOPMENT
# =============================================================================

# Parameters
$SourceFile = "SQL\FIX_DST_Historical_Netherlands.sql"
$OutputPath = "D:\GIT\GIT-PROJECTS\MISTIC_SQL\MCA_HOROSCOPE_SQL\CREATESTRUCTURE\DEVELOPMENT"
$OutputFile = "tbl_DAT_CTZ_CountryTimezones.sql"
$FullOutputPath = Join-Path $OutputPath $OutputFile

Write-Host "=== GENERATING SQL SCRIPT FOR COUNTRY TIMEZONES ===" -ForegroundColor Cyan
Write-Host "Source: $SourceFile" -ForegroundColor Gray
Write-Host "Output: $FullOutputPath" -ForegroundColor Gray
Write-Host "Mode: FILE-BASED (no database connection)" -ForegroundColor Green
Write-Host ""

# Check of source file bestaat
if (-not (Test-Path $SourceFile)) {
    Write-Host "ERROR: Source file not found: $SourceFile" -ForegroundColor Red
    exit 1
}

# Zorg dat output directory bestaat
if (-not (Test-Path $OutputPath)) {
    Write-Host "Creating output directory: $OutputPath" -ForegroundColor Yellow
    New-Item -ItemType Directory -Path $OutputPath -Force | Out-Null
}

Write-Host "Reading source file and extracting data..." -ForegroundColor Yellow

# Lees source file en extract INSERT statements
$sourceContent = Get-Content $SourceFile -Raw

# Extract INSERT statements tussen de VALUES ( ) en ; 
$insertPattern = "INSERT INTO DAT\.tbl_DAT_CTZ_CountryTimezones.*?VALUES\s+([\s\S]*?);"
if ($sourceContent -match $insertPattern) {
    $insertValues = $Matches[1]

    # Parse individuele VALUES regels
    $valueLines = $insertValues -split '\r?\n' | Where-Object { $_ -match "^\s*\(" }

    Write-Host "Found $($valueLines.Count) country timezone mappings" -ForegroundColor Green

    # Genereer SQL script header
    $sqlScript = @"
SET NOCOUNT ON;

-- =============================================================================
-- Table: DAT.tbl_DAT_CTZ_CountryTimezones
-- Description: Mapping tussen ISO2 landcodes en Windows Timezone namen
-- Generated: $(Get-Date -Format "yyyy-MM-dd HH:mm:ss")
-- Source: FIX_DST_Historical_Netherlands.sql (file-based, no database connection)
-- =============================================================================

USE [MCA_HOROSCOPE_CS]
GO

-- Drop tabel als die bestaat (voor clean install)
IF EXISTS (SELECT * FROM sys.tables WHERE name = 'tbl_DAT_CTZ_CountryTimezones' AND schema_id = SCHEMA_ID('DAT'))
BEGIN
    PRINT 'Dropping existing table DAT.tbl_DAT_CTZ_CountryTimezones';
    DROP TABLE DAT.tbl_DAT_CTZ_CountryTimezones;
END
GO

-- Maak tabel aan
CREATE TABLE DAT.tbl_DAT_CTZ_CountryTimezones
(
    CTZ_ID           INT IDENTITY(1,1) PRIMARY KEY NOT NULL,
    CTZ_ISO2         CHAR(2) NOT NULL UNIQUE,
    CTZ_TimezoneName NVARCHAR(100) NOT NULL,
    CTZ_Description  NVARCHAR(200) NULL
);
GO

PRINT 'Table DAT.tbl_DAT_CTZ_CountryTimezones created';
GO

-- Insert data
PRINT 'Inserting country timezone mappings...';
GO

"@

    # Genereer INSERT statements van elke VALUES regel
    foreach ($valueLine in $valueLines) {
        $cleanLine = $valueLine.Trim().TrimEnd(',')
        $insertStatement = "INSERT INTO DAT.tbl_DAT_CTZ_CountryTimezones (CTZ_ISO2, CTZ_TimezoneName, CTZ_Description) VALUES $cleanLine;"
        $sqlScript += "`n$insertStatement"
    }

    # Voeg footer toe
    $sqlScript += @"


GO

PRINT 'Country timezone mappings inserted successfully';
PRINT 'Total records: $($valueLines.Count)';
GO

-- Verificatie query
SELECT 
    COUNT(*) AS TotalRecords,
    COUNT(DISTINCT CTZ_ISO2) AS UniqueCountries
FROM DAT.tbl_DAT_CTZ_CountryTimezones;

-- Toon alle mappings
SELECT 
    CTZ_ID,
    CTZ_ISO2,
    CTZ_TimezoneName,
    CTZ_Description
FROM DAT.tbl_DAT_CTZ_CountryTimezones
ORDER BY CTZ_ISO2;
GO

"@

    # Schrijf naar bestand
    Write-Host "Writing SQL script to file..." -ForegroundColor Yellow
    $sqlScript | Out-File -FilePath $FullOutputPath -Encoding UTF8 -Force

    Write-Host ""
    Write-Host "✓ SQL SCRIPT GENERATED SUCCESSFULLY!" -ForegroundColor Green
    Write-Host ""
    Write-Host "Output file: $FullOutputPath" -ForegroundColor Cyan
    Write-Host "File size: $((Get-Item $FullOutputPath).Length) bytes" -ForegroundColor Gray
    Write-Host "Records: $($valueLines.Count) country timezone mappings" -ForegroundColor Gray
    Write-Host ""
    Write-Host "Dit bestand is klaar om:" -ForegroundColor Yellow
    Write-Host "  1. Te committen in GIT" -ForegroundColor White
    Write-Host "  2. Uit te voeren tegen MCA_HOROSCOPE_CS database" -ForegroundColor White
    Write-Host ""

    # Optioneel: Open het bestand in editor
    $openFile = Read-Host "Wil je het bestand openen in Notepad++? (Y/N)"
    if ($openFile -eq 'Y' -or $openFile -eq 'y') {
        if (Test-Path "C:\Program Files\Notepad++\notepad++.exe") {
            Start-Process "C:\Program Files\Notepad++\notepad++.exe" -ArgumentList "`"$FullOutputPath`""
        } else {
            Start-Process notepad.exe -ArgumentList "`"$FullOutputPath`""
        }
    }

} else {
    Write-Host ""
    Write-Host "✗ ERROR: Could not find INSERT statements in source file!" -ForegroundColor Red
    Write-Host "Make sure FIX_DST_Historical_Netherlands.sql contains the INSERT INTO statements." -ForegroundColor Yellow
    exit 1
}

Write-Host ""
Write-Host "Script completed - NO DATABASE CONNECTION WAS MADE" -ForegroundColor Green
