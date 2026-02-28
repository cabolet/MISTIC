-- =============================================================================
-- FORCE DROP en opnieuw aanmaken van prc_GetCityTimeDetails
-- =============================================================================
-- Dit script forceert het verwijderen van de oude procedure en maakt een
-- nieuwe aan met de correcte IANA timezone database kolomnamen
-- =============================================================================

USE [MCA_HOROSCOPE_CS]
GO

-- Stap 1: FORCE DROP - Verwijder alle versies van de procedure
PRINT '=== FORCE DROPPING OLD PROCEDURE ==='
GO

-- Drop met IF EXISTS
IF OBJECT_ID('DAT.prc_GetCityTimeDetails', 'P') IS NOT NULL
BEGIN
    DROP PROCEDURE DAT.prc_GetCityTimeDetails;
    PRINT '✓ Oude procedure verwijderd'
END
ELSE
BEGIN
    PRINT '⚠ Procedure bestaat niet (dit is OK)'
END
GO

-- Stap 2: Wacht even en check of het echt weg is
IF OBJECT_ID('DAT.prc_GetCityTimeDetails', 'P') IS NOT NULL
BEGIN
    RAISERROR('FOUT: Procedure bestaat nog steeds! Kan niet doorgaan.', 16, 1)
    RETURN
END
ELSE
BEGIN
    PRINT '✓ Verified: Procedure is echt verwijderd'
END
GO

-- Stap 3: Maak nieuwe procedure aan met CORRECTE kolomnamen
PRINT ''
PRINT '=== CREATING NEW PROCEDURE WITH CORRECT COLUMN NAMES ==='
GO

CREATE PROCEDURE DAT.prc_GetCityTimeDetails
    @iMethod         VARCHAR(20)    = NULL,
    @WCC_ID          INT            = NULL,
    @CityName        NVARCHAR(100)  = NULL,
    @BirthDate       DATE           = NULL,
    @BirthTime       TIME           = NULL,
    -- Output parameters voor GET_CITY_DETAILS (namen moeten exact matchen met C# code!)
    @WCC_ID_Out      INT            = NULL OUTPUT,
    @IsoCode2Out     CHAR(2)        = NULL OUTPUT,
    @IsoCode3Out     CHAR(3)        = NULL OUTPUT,
    @CountryOut      NVARCHAR(100)  = NULL OUTPUT,
    @CityOut         NVARCHAR(100)  = NULL OUTPUT,
    @RegionOut       NVARCHAR(100)  = NULL OUTPUT,
    @LatNSOut        CHAR(1)        = NULL OUTPUT,
    @LatDMSOut       NVARCHAR(50)   = NULL OUTPUT,
    @LatOut          DECIMAL(10,8)  = NULL OUTPUT,  -- Decimal latitude
    @LongEWOut       CHAR(1)        = NULL OUTPUT,
    @LongDMSOut      NVARCHAR(50)   = NULL OUTPUT,
    @LongOut         DECIMAL(11,8)  = NULL OUTPUT,  -- Decimal longitude
    @UTGMTOut        DATETIME       = NULL OUTPUT,
    @SiderealHrsOut  DECIMAL(18,2)  = NULL OUTPUT,
    @StandardOffOut  DECIMAL(10,2)  = NULL OUTPUT,
    @DSTOffsetOut    DECIMAL(10,2)  = NULL OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    -- -------------------------------------------------------------------------
    -- METHOD: GET_CITY_LIST
    -- Zoekt steden op naam en geeft lijst terug
    -- -------------------------------------------------------------------------
    IF @iMethod = 'GET_CITY_LIST'
    BEGIN
        SELECT 
            wcc.WCC_ID,
            wcc.WCC_ISO2 AS ISO2,
            wcc.WCC_ISO3 AS ISO3,
            ISNULL(cou.COU_CountryName, wcc.WCC_ISO2) AS Country,
            wcc.WCC_City AS City,
            wcc.WCC_RegionName AS RegionName,
            CASE WHEN wcc.WCC_Latitude >= 0 THEN 'N' ELSE 'S' END AS Lat_NS,
            wcc.WCC_Latitude AS Lat,
            CASE WHEN wcc.WCC_Longitude >= 0 THEN 'E' ELSE 'W' END AS Long_EW,
            wcc.WCC_Longitude AS Long
        FROM DAT.tbl_DAT_WCC_WorldCities_Coordinates AS wcc
        LEFT JOIN [MCA_COUNTRY_DATA].[dbo].[tbl_COU_CountryList] AS cou 
            ON wcc.WCC_ISO2 = cou.COU_ISO2 
            AND cou.COU_LNG_ID = 2  -- Engels (2) als default, later parameter maken
        WHERE wcc.WCC_City LIKE '%' + @CityName + '%'
        ORDER BY wcc.WCC_City;

        RETURN;
    END

    -- -------------------------------------------------------------------------
    -- METHOD: GET_CITY_DETAILS
    -- Haalt details op voor specifieke stad + IANA timezone berekening
    -- -------------------------------------------------------------------------
    IF @iMethod = 'GET_CITY_DETAILS'
    BEGIN
        DECLARE @ISO2            CHAR(2);
        DECLARE @ISO3            CHAR(3);
        DECLARE @Country         NVARCHAR(100);
        DECLARE @City            NVARCHAR(100);
        DECLARE @Region          NVARCHAR(100);
        DECLARE @Lat             DECIMAL(10,8);
        DECLARE @Long            DECIMAL(11,8);
        DECLARE @Lat_NS          CHAR(1);
        DECLARE @Long_EW         CHAR(1);
        DECLARE @LatDegrees      INT;
        DECLARE @LatMinutes      INT;
        DECLARE @LatSeconds      DECIMAL(6,3);
        DECLARE @LongDegrees     INT;
        DECLARE @LongMinutes     INT;
        DECLARE @LongSeconds     DECIMAL(6,3);
        
        -- IANA timezone variabelen
        DECLARE @TimezoneId      VARCHAR(64);
        DECLARE @StandardOffMinutes DECIMAL(10,2);
        DECLARE @DSTOffsetMinutes   DECIMAL(10,2);
        DECLARE @DataFound       BIT;
        DECLARE @Warning         VARCHAR(256);

        -- 1. Haal basisgegevens stad op
        SELECT 
            @ISO2      = wcc.WCC_ISO2,
            @ISO3      = wcc.WCC_ISO3,
            @Country   = ISNULL(cou.COU_CountryName, wcc.WCC_ISO2),
            @City      = wcc.WCC_City,
            @Region    = wcc.WCC_RegionName,
            @Lat       = wcc.WCC_Latitude,
            @Long      = wcc.WCC_Longitude,
            @Lat_NS    = CASE WHEN wcc.WCC_Latitude >= 0 THEN 'N' ELSE 'S' END,
            @Long_EW   = CASE WHEN wcc.WCC_Longitude >= 0 THEN 'E' ELSE 'W' END,
            @WCC_ID_Out = wcc.WCC_ID
        FROM DAT.tbl_DAT_WCC_WorldCities_Coordinates AS wcc
        LEFT JOIN [MCA_COUNTRY_DATA].[dbo].[tbl_COU_CountryList] AS cou 
            ON wcc.WCC_ISO2 = cou.COU_ISO2 
            AND cou.COU_LNG_ID = 2  -- Engels (2) als default, later parameter maken
        WHERE wcc.WCC_ID = @WCC_ID;

        IF @@ROWCOUNT = 0
        BEGIN
            RAISERROR('City with WCC_ID=%d not found', 16, 1, @WCC_ID);
            RETURN;
        END

        -- 2. Converteer Lat/Long naar DMS
        -- Latitude DMS
        SET @LatDegrees  = ABS(FLOOR(@Lat));
        SET @LatMinutes  = FLOOR((ABS(@Lat) - @LatDegrees) * 60);
        SET @LatSeconds  = ((ABS(@Lat) - @LatDegrees) * 60 - @LatMinutes) * 60;

        -- Longitude DMS
        SET @LongDegrees = ABS(FLOOR(@Long));
        SET @LongMinutes = FLOOR((ABS(@Long) - @LongDegrees) * 60);
        SET @LongSeconds = ((ABS(@Long) - @LongDegrees) * 60 - @LongMinutes) * 60;

        -- 3. Haal IANA Timezone ID op voor dit land
        -- CORRECTE KOLOMNAMEN: TZM_ISO2 en TZM_IanaTimeZone
        SELECT TOP 1 @TimezoneId = TZM_IanaTimeZone
        FROM DAT.tbl_DAT_TZM_TimeZoneMapping
        WHERE TZM_ISO2 = @ISO2;

        IF @TimezoneId IS NULL
        BEGIN
            -- Geen timezone mapping gevonden - fallback naar Local Time
            PRINT '⚠ WARNING: No IANA timezone found for ISO2=' + @ISO2 + ', using Local Time (offset=0)';
            SET @StandardOffMinutes = 0;
            SET @DSTOffsetMinutes = 0;
        END
        ELSE
        BEGIN
            -- 4. Roep IANA timezone SP aan om historisch correcte offsets te krijgen
            DECLARE @TzResult TABLE (
                TimezoneId              VARCHAR(64),
                [Year]                  INT,
                [Date]                  DATE,
                [Time]                  TIME,
                DstStartUtc             DATETIME2,
                DstEndUtc               DATETIME2,
                StandardOffsetMinutes   DECIMAL(10,2),
                DstOffsetMinutes        DECIMAL(10,2),
                DataFound               BIT,
                Warning                 VARCHAR(256)
            );

            INSERT INTO @TzResult
            EXEC DAT.prc_DAT_GetTzDstByZoneAndYear
                @iTimezoneId = @TimezoneId,
                @iDate       = @BirthDate,
                @iTime       = @BirthTime;

            -- Haal resultaten op
            SELECT 
                @StandardOffMinutes = StandardOffsetMinutes,
                @DSTOffsetMinutes   = DstOffsetMinutes,
                @DataFound          = DataFound,
                @Warning            = Warning
            FROM @TzResult;

            -- Log warning als die er is
            IF @Warning IS NOT NULL
            BEGIN
                PRINT '⚠ TIMEZONE WARNING: ' + @Warning;
            END
        END

        -- 5. Bereken GMT/UTC tijd
        -- GMT = Lokale tijd - Standard offset - DST offset (in minuten)
        DECLARE @BirthDateTime DATETIME = CAST(CAST(@BirthDate AS VARCHAR(10)) + ' ' + CAST(@BirthTime AS VARCHAR(8)) AS DATETIME);
        DECLARE @UT_GMT DATETIME = DATEADD(MINUTE, -(@StandardOffMinutes + @DSTOffsetMinutes), @BirthDateTime);

        -- 6. Bereken Sidereal Time (vereenvoudigde berekening)
        -- TODO: Implementeer correcte Sidereal Time berekening
        DECLARE @SiderealHrs DECIMAL(18,2) = 0;

        -- 7. Zet output parameters
        SET @IsoCode2Out    = @ISO2;
        SET @IsoCode3Out    = @ISO3;
        SET @CountryOut     = @Country;
        SET @CityOut        = @City;
        SET @RegionOut      = @Region;
        SET @LatNSOut       = @Lat_NS;
        SET @LatDMSOut      = CAST(@LatDegrees AS VARCHAR) + '° ' + 
                              CAST(@LatMinutes AS VARCHAR) + ''' ' + 
                              CAST(CAST(@LatSeconds AS INT) AS VARCHAR) + '"';
        SET @LatOut         = @Lat;  -- Decimal latitude
        SET @LongEWOut      = @Long_EW;
        SET @LongDMSOut     = CAST(@LongDegrees AS VARCHAR) + '° ' + 
                              CAST(@LongMinutes AS VARCHAR) + ''' ' + 
                              CAST(CAST(@LongSeconds AS INT) AS VARCHAR) + '"';
        SET @LongOut        = @Long;  -- Decimal longitude
        SET @UTGMTOut       = @UT_GMT;
        SET @SiderealHrsOut = @SiderealHrs;
        
        -- Converteer minuten naar uren (decimaal)
        SET @StandardOffOut = @StandardOffMinutes / 60.0;
        SET @DSTOffsetOut   = @DSTOffsetMinutes / 60.0;

        PRINT '';
        PRINT '=== TIMEZONE CALCULATION RESULTS ===';
        PRINT 'City: ' + @City + ', ' + @Country + ' (' + @ISO2 + ')';
        PRINT 'IANA Timezone: ' + ISNULL(@TimezoneId, 'NOT FOUND');
        PRINT 'Birth Date/Time (local): ' + CONVERT(VARCHAR(20), @BirthDateTime, 120);
        PRINT 'Standard Offset: ' + CAST(@StandardOffMinutes AS VARCHAR) + ' min (' + CAST(@StandardOffOut AS VARCHAR) + ' hrs)';
        PRINT 'DST Offset: ' + CAST(@DSTOffsetMinutes AS VARCHAR) + ' min (' + CAST(@DSTOffsetOut AS VARCHAR) + ' hrs)';
        PRINT 'GMT/UTC Time: ' + CONVERT(VARCHAR(20), @UT_GMT, 120);
        PRINT '====================================';
        PRINT '';

        RETURN;
    END

    -- Onbekende method
    RAISERROR('Unknown method: %s', 16, 1, @iMethod);
END
GO

-- Stap 4: Verificatie
PRINT ''
PRINT '=== VERIFICATION ==='
IF OBJECT_ID('DAT.prc_GetCityTimeDetails', 'P') IS NOT NULL
BEGIN
    PRINT '✓ Procedure succesvol aangemaakt!'
    PRINT ''
    PRINT '=== TEST QUERY ==='
    PRINT 'Voer deze query uit om te testen:'
    PRINT ''
    PRINT 'EXEC DAT.prc_GetCityTimeDetails '
    PRINT '    @iMethod = ''GET_CITY_LIST'','
    PRINT '    @CityName = ''Amsterdam'','
    PRINT '    @BirthDate = ''2025-01-01'';'
    PRINT ''
END
ELSE
BEGIN
    PRINT '✗ FOUT: Procedure kon niet worden aangemaakt!'
END
GO


EXEC DAT.prc_GetCityTimeDetails 
    @iMethod = 'GET_CITY_LIST',
    @CityName = 'Amsterdam',
    @BirthDate = '2025-01-01';


    -- Check of de parameters bestaan
SELECT 
    p.name AS ParameterName,
    t.name AS DataType
FROM sys.parameters p
JOIN sys.types t ON p.system_type_id = t.system_type_id
WHERE object_id = OBJECT_ID('DAT.prc_GetCityTimeDetails')
  AND p.name IN ('@LatOut', '@LongOut')
ORDER BY p.name;



-- Voer dit uit in SSMS
SELECT p.name AS ParameterName, p.parameter_id, t.name AS DataType
FROM sys.parameters p
JOIN sys.types t ON p.system_type_id = t.system_type_id
WHERE object_id = OBJECT_ID('DAT.prc_GetCityTimeDetails')
ORDER BY p.parameter_id;