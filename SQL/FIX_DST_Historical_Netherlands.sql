-- =============================================================================
-- Fix voor DST (zomertijd) berekening - Gebruik SQL Server Timezone Database
-- =============================================================================
-- PROBLEEM: Handmatige DST berekening houdt geen rekening met historische regels
--           Nederland had GEEN zomertijd tussen 1945-1977
--           Andere landen hebben ook verschillende historische periodes
--
-- JUISTE OPLOSSING: Gebruik SQL Server's AT TIME ZONE functionaliteit
--           SQL Server kent ALLE historische DST regels via Windows timezone database
--           Dit is betrouwbaar, compleet en onderhoudbaar
--
-- VOORBEELD: Nederland (W. Europe Standard Time):
--   - 1956-06-06: Geen DST → UTC+1 (standard time)
--   - 1977-06-06: Wel DST  → UTC+2 (daylight time)
--   - 2025-01-15: Geen DST → UTC+1 (winter)
--   - 2025-07-15: Wel DST  → UTC+2 (zomer)
-- =============================================================================

USE [MCA_HOROSCOPE_CS]
GO

-- Stap 1: Maak mapping tabel tussen ISO2 codes en Windows Timezone IDs
-- Dit is de ENIGE handmatige mapping die nodig is
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'tbl_DAT_CTZ_CountryTimezones' AND schema_id = SCHEMA_ID('DAT'))
BEGIN
    CREATE TABLE DAT.tbl_DAT_CTZ_CountryTimezones
    (
        CTZ_ID           INT IDENTITY PRIMARY KEY NOT NULL,
        CTZ_ISO2         CHAR(2) NOT NULL UNIQUE,  -- UNIQUE constraint voor ISO2 code
        CTZ_TimezoneName NVARCHAR(100) NOT NULL,
        CTZ_Description  NVARCHAR(200) NULL
    );

    -- Vul met de belangrijkste Europese tijdzones
    -- SQL Server kent ALLE historische DST regels voor deze zones!
    INSERT INTO DAT.tbl_DAT_CTZ_CountryTimezones (CTZ_ISO2, CTZ_TimezoneName, CTZ_Description) VALUES
    ('NL', 'W. Europe Standard Time', 'Nederland - Kent geen DST 1945-1976'),
    ('BE', 'W. Europe Standard Time', 'België - Kent geen DST 1945-1976'),
    ('LU', 'W. Europe Standard Time', 'Luxemburg - Kent geen DST 1945-1976'),
    ('DE', 'W. Europe Standard Time', 'Duitsland - Kent geen DST 1945-1979'),
    ('FR', 'Romance Standard Time', 'Frankrijk - Kent geen DST 1945-1975'),
    ('GB', 'GMT Standard Time', 'Groot-Brittannië'),
    ('IE', 'GMT Standard Time', 'Ierland'),
    ('IT', 'W. Europe Standard Time', 'Italië'),
    ('ES', 'Romance Standard Time', 'Spanje'),
    ('PT', 'GMT Standard Time', 'Portugal'),
    ('CH', 'W. Europe Standard Time', 'Zwitserland'),
    ('AT', 'W. Europe Standard Time', 'Oostenrijk'),
    ('DK', 'W. Europe Standard Time', 'Denemarken'),
    ('NO', 'W. Europe Standard Time', 'Noorwegen'),
    ('SE', 'W. Europe Standard Time', 'Zweden'),
    ('FI', 'FLE Standard Time', 'Finland'),
    ('PL', 'Central European Standard Time', 'Polen'),
    ('CZ', 'Central Europe Standard Time', 'Tsjechië'),
    ('GR', 'GTB Standard Time', 'Griekenland'),
    ('TR', 'Turkey Standard Time', 'Turkije'),
    ('US', 'Eastern Standard Time', 'USA - Oost (fallback, heeft meerdere zones)'),
    ('CA', 'Eastern Standard Time', 'Canada - Oost (fallback, heeft meerdere zones)');

    PRINT 'Timezone mapping tabel aangemaakt en gevuld';
END
ELSE
BEGIN
    PRINT 'Timezone mapping tabel bestaat al';
END
GO

-- Stap 2: Maak functie die automatisch DST berekent via SQL Server timezone database
CREATE OR ALTER FUNCTION DAT.fun_GetDSTOffsetFromTimezone
(
    @ISO2 CHAR(2),
    @BirthDate DATE,
    @BirthTime TIME,
    @StandardOffset DECIMAL(4,2)
)
RETURNS DECIMAL(4,2)
AS
BEGIN
    DECLARE @DSTOffset DECIMAL(4,2) = 0;
    DECLARE @TimezoneName NVARCHAR(100);

    -- Haal timezone naam op voor dit land
    SELECT @TimezoneName = CTZ_TimezoneName
    FROM DAT.tbl_DAT_CTZ_CountryTimezones
    WHERE CTZ_ISO2 = @ISO2;

    -- Als we geen timezone mapping hebben, return 0 (geen DST)
    IF @TimezoneName IS NULL
    BEGIN
        RETURN 0;
    END

    -- Combineer datum en tijd
    DECLARE @BirthDateTime DATETIME = CAST(@BirthDate AS DATETIME) + CAST(@BirthTime AS DATETIME);

    -- Gebruik AT TIME ZONE om automatisch DST te berekenen
    -- SQL Server kent ALLE historische DST regels!
    DECLARE @LocalTime DATETIMEOFFSET = @BirthDateTime AT TIME ZONE @TimezoneName;
    DECLARE @UtcTime DATETIMEOFFSET = @LocalTime AT TIME ZONE 'UTC';

    -- Bereken het verschil tussen local time en UTC
    -- Dit bevat automatisch DST offset als die actief was op die datum!
    DECLARE @TotalOffset INT = DATEPART(TZOFFSET, @LocalTime); -- in minuten

    -- Standaard offset in minuten
    DECLARE @StandardOffsetMinutes INT = CAST(@StandardOffset * 60 AS INT);

    -- DST offset = totaal offset - standaard offset
    -- Voorbeeld: Nederland zomer 2025 → +120 min (totaal) - 60 min (standard) = +60 min DST
    -- Voorbeeld: Nederland 1956 → +60 min (totaal) - 60 min (standard) = 0 min DST
    SET @DSTOffset = CAST((@TotalOffset - @StandardOffsetMinutes) / 60.0 AS DECIMAL(4,2));

    RETURN @DSTOffset;
END
GO

PRINT ''
PRINT '=== TIMEZONE-BASED DST CALCULATION INSTALLED ==='
PRINT ''
PRINT 'Voordelen van deze aanpak:'
PRINT '  ✓ SQL Server kent ALLE historische DST regels automatisch'
PRINT '  ✓ Werkt voor ALLE landen waarvoor je een timezone mapping hebt'
PRINT '  ✓ Geen handmatige regels per land/jaar nodig'
PRINT '  ✓ Automatisch correct bij nieuwe DST wijzigingen (Windows updates)'
PRINT '  ✓ Betrouwbaar en onderhoudbaar'
PRINT ''
PRINT 'NEXT STEP: Update DAT.prc_GetCityTimeDetails:'
PRINT ''
PRINT '  -- Vervang huidige DST berekening met:'
PRINT '  SET @DSTOffsetOut = DAT.fun_GetDSTOffsetFromTimezone('
PRINT '      @ISO2Out,              -- Land code'
PRINT '      @BirthDate,            -- Geboorte datum'
PRINT '      @BirthTime,            -- Geboorte tijd (local)'
PRINT '      @StandardOffsetOut     -- Standaard timezone offset'
PRINT '  );'
PRINT ''
GO

-- Stap 3: Test de timezone-based DST berekening
PRINT ''
PRINT '=== TESTING TIMEZONE-BASED DST CALCULATION ==='
PRINT ''

DECLARE @TestResults TABLE (
    TestCase NVARCHAR(150),
    Country CHAR(2),
    TestDate DATE,
    TestTime TIME,
    StandardOffset DECIMAL(4,2),
    CalculatedDST DECIMAL(4,2),
    ExpectedDST DECIMAL(4,2),
    Pass BIT
);

-- Test 1: Nederland 1956-06-06 12:00 (GEEN DST periode)
INSERT INTO @TestResults
SELECT 
    'NL 1956-06-06 12:00 (No DST period)',
    'NL',
    '1956-06-06',
    '12:00:00',
    1.0,  -- UTC+1 standard
    DAT.fun_GetDSTOffsetFromTimezone('NL', '1956-06-06', '12:00:00', 1.0),
    0.0,  -- Verwacht: GEEN DST
    CASE WHEN DAT.fun_GetDSTOffsetFromTimezone('NL', '1956-06-06', '12:00:00', 1.0) = 0.0 THEN 1 ELSE 0 END;

-- Test 2: Nederland 1976-07-01 (Laatste jaar GEEN DST)
INSERT INTO @TestResults
SELECT 
    'NL 1976-07-01 12:00 (Last No DST year)',
    'NL',
    '1976-07-01',
    '12:00:00',
    1.0,
    DAT.fun_GetDSTOffsetFromTimezone('NL', '1976-07-01', '12:00:00', 1.0),
    0.0,
    CASE WHEN DAT.fun_GetDSTOffsetFromTimezone('NL', '1976-07-01', '12:00:00', 1.0) = 0.0 THEN 1 ELSE 0 END;

-- Test 3: Nederland 1977-07-01 (Eerste jaar MET DST)
INSERT INTO @TestResults
SELECT 
    'NL 1977-07-01 12:00 (First DST year)',
    'NL',
    '1977-07-01',
    '12:00:00',
    1.0,
    DAT.fun_GetDSTOffsetFromTimezone('NL', '1977-07-01', '12:00:00', 1.0),
    1.0,  -- Verwacht: WEL DST
    CASE WHEN DAT.fun_GetDSTOffsetFromTimezone('NL', '1977-07-01', '12:00:00', 1.0) = 1.0 THEN 1 ELSE 0 END;

-- Test 4: Nederland 2025-01-15 (Modern - winter - GEEN DST)
INSERT INTO @TestResults
SELECT 
    'NL 2025-01-15 12:00 (Modern winter)',
    'NL',
    '2025-01-15',
    '12:00:00',
    1.0,
    DAT.fun_GetDSTOffsetFromTimezone('NL', '2025-01-15', '12:00:00', 1.0),
    0.0,
    CASE WHEN DAT.fun_GetDSTOffsetFromTimezone('NL', '2025-01-15', '12:00:00', 1.0) = 0.0 THEN 1 ELSE 0 END;

-- Test 5: Nederland 2025-07-15 (Modern - zomer - WEL DST)
INSERT INTO @TestResults
SELECT 
    'NL 2025-07-15 12:00 (Modern summer)',
    'NL',
    '2025-07-15',
    '12:00:00',
    1.0,
    DAT.fun_GetDSTOffsetFromTimezone('NL', '2025-07-15', '12:00:00', 1.0),
    1.0,
    CASE WHEN DAT.fun_GetDSTOffsetFromTimezone('NL', '2025-07-15', '12:00:00', 1.0) = 1.0 THEN 1 ELSE 0 END;

-- Test 6: Duitsland 1950 (GEEN DST periode)
INSERT INTO @TestResults
SELECT 
    'DE 1950-06-15 12:00 (No DST period)',
    'DE',
    '1950-06-15',
    '12:00:00',
    1.0,
    DAT.fun_GetDSTOffsetFromTimezone('DE', '1950-06-15', '12:00:00', 1.0),
    0.0,
    CASE WHEN DAT.fun_GetDSTOffsetFromTimezone('DE', '1950-06-15', '12:00:00', 1.0) = 0.0 THEN 1 ELSE 0 END;

-- Test 7: Duitsland 1980 (WEL DST - na 1979)
INSERT INTO @TestResults
SELECT 
    'DE 1980-06-15 12:00 (DST active)',
    'DE',
    '1980-06-15',
    '12:00:00',
    1.0,
    DAT.fun_GetDSTOffsetFromTimezone('DE', '1980-06-15', '12:00:00', 1.0),
    1.0,
    CASE WHEN DAT.fun_GetDSTOffsetFromTimezone('DE', '1980-06-15', '12:00:00', 1.0) = 1.0 THEN 1 ELSE 0 END;

-- Toon resultaten
SELECT 
    TestCase,
    Country,
    FORMAT(TestDate, 'yyyy-MM-dd') AS [Date],
    CONVERT(VARCHAR(8), TestTime, 108) AS [Time],
    StandardOffset AS [Std Off],
    CalculatedDST AS [Calc DST],
    ExpectedDST AS [Expected],
    CASE WHEN Pass = 1 THEN '✓ PASS' ELSE '✗ FAIL' END AS Result
FROM @TestResults
ORDER BY TestDate, TestTime;

-- Summary
PRINT ''
DECLARE @TotalTests INT, @Passed INT, @Failed INT;
SELECT 
    @TotalTests = COUNT(*),
    @Passed = SUM(CAST(Pass AS INT)),
    @Failed = SUM(CAST((1-Pass) AS INT))
FROM @TestResults;

PRINT 'Test Results:';
PRINT '  Total Tests: ' + CAST(@TotalTests AS VARCHAR);
PRINT '  Passed: ' + CAST(@Passed AS VARCHAR);
PRINT '  Failed: ' + CAST(@Failed AS VARCHAR);

IF @Failed = 0
BEGIN
    PRINT ''
    PRINT '✓ ALL TESTS PASSED!'
    PRINT ''
    PRINT 'Nu prc_GetCityTimeDetails aanpassen om deze functie te gebruiken.'
    PRINT 'Dit lost automatisch DST problemen op voor ALLE landen!'
END
ELSE
BEGIN
    PRINT ''
    PRINT '✗ SOME TESTS FAILED - Check de resultaten'
END

PRINT ''
PRINT '=== TIMEZONE MAPPING INFO ==='
PRINT 'Bekijk beschikbare timezone mappings:'
PRINT '  SELECT * FROM DAT.tbl_DAT_CTZ_CountryTimezones ORDER BY CTZ_ISO2;'
PRINT ''
PRINT 'Voeg nieuwe landen toe:'
PRINT '  INSERT INTO DAT.tbl_DAT_CTZ_CountryTimezones (CTZ_ISO2, CTZ_TimezoneName, CTZ_Description)'
PRINT '  VALUES (''XX'', ''Timezone Name'', ''Description'');'
PRINT ''
PRINT 'Bekijk alle Windows timezones:'
PRINT '  SELECT name FROM sys.time_zone_info ORDER BY name;'
PRINT ''
