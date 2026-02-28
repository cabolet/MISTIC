-- =============================================================================
-- Update prc_GetCityTimeDetails om IANA Timezone Database te gebruiken
-- =============================================================================
-- DOEL: Gebruik DAT.prc_DAT_GetTzDstByZoneAndYear voor historisch correcte
--       timezone en DST berekeningen in plaats van vaste offsets
--
-- VOORDELEN:
--   ✓ Correcte historical timezone offsets (bijv. NL: UTC+0:19:32 vóór 1892)
--   ✓ Correcte DST periodes per jaar en land
--   ✓ Automatische handling van overgangsjaren
--   ✓ Fallback naar dichtstbijzijnde jaar bij ontbrekende data
-- =============================================================================

USE [MCA_HOROSCOPE_CS]
GO

-- Drop bestaande procedure
IF EXISTS (SELECT 1 FROM sys.procedures WHERE object_id = OBJECT_ID(N'DAT.prc_GetCityTimeDetails'))
    DROP PROCEDURE DAT.prc_GetCityTimeDetails;
GO

CREATE PROCEDURE DAT.prc_GetCityTimeDetails
    @iMethod         VARCHAR(20)    = NULL,
    @WCC_ID          INT            = NULL,
    @CityName        NVARCHAR(100)  = NULL,
    @BirthDate       DATE           = NULL,
    @BirthTime       TIME           = NULL,
    -- Output parameters voor GET_CITY_DETAILS
    @WCC_ID_Out      INT            = NULL OUTPUT,
    @IsoCode2Out     CHAR(2)        = NULL OUTPUT,
    @IsoCode3Out     CHAR(3)        = NULL OUTPUT,
    @CountryOut      NVARCHAR(100)  = NULL OUTPUT,
    @CityOut         NVARCHAR(100)  = NULL OUTPUT,
    @RegionOut       NVARCHAR(100)  = NULL OUTPUT,
    @LatNSOut        CHAR(1)        = NULL OUTPUT,
    @LatDMSOut       NVARCHAR(50)   = NULL OUTPUT,
    @LongEWOut       CHAR(1)        = NULL OUTPUT,
    @LongDMSOut      NVARCHAR(50)   = NULL OUTPUT,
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
            wcc.WCC_Country AS Country,
            wcc.WCC_City AS City,
            wcc.WCC_RegionName AS RegionName,
            wcc.WCC_Lat_NS AS Lat_NS,
            wcc.WCC_Lat AS Lat,
            wcc.WCC_Long_EW AS Long_EW,
            wcc.WCC_Long AS Long
        FROM DAT.tbl_DAT_WCC_WorldCities_Coordinates AS wcc
        WHERE wcc.WCC_City LIKE '%' + @CityName + '%'
        ORDER BY wcc.WCC_Country, wcc.WCC_City;
        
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
            @ISO2      = WCC_ISO2,
            @ISO3      = WCC_ISO3,
            @Country   = WCC_Country,
            @City      = WCC_City,
            @Region    = WCC_RegionName,
            @Lat       = WCC_Lat,
            @Long      = WCC_Long,
            @Lat_NS    = WCC_Lat_NS,
            @Long_EW   = WCC_Long_EW,
            @WCC_ID_Out = WCC_ID
        FROM DAT.tbl_DAT_WCC_WorldCities_Coordinates
        WHERE WCC_ID = @WCC_ID;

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
        SET @LongEWOut      = @Long_EW;
        SET @LongDMSOut     = CAST(@LongDegrees AS VARCHAR) + '° ' + 
                              CAST(@LongMinutes AS VARCHAR) + ''' ' + 
                              CAST(CAST(@LongSeconds AS INT) AS VARCHAR) + '"';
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

PRINT '✓ DAT.prc_GetCityTimeDetails updated to use IANA timezone database';
PRINT '';
PRINT '=== TEST EXAMPLES ===';
PRINT '';
PRINT '-- Test 1: Amsterdam 1937 (voor overgang naar +20 min)';
PRINT 'DECLARE @StandardOff DECIMAL(10,2), @DSTOff DECIMAL(10,2);';
PRINT 'EXEC DAT.prc_GetCityTimeDetails';
PRINT '    @iMethod = ''GET_CITY_DETAILS'',';
PRINT '    @WCC_ID = 2759794,  -- Amsterdam';
PRINT '    @BirthDate = ''1937-05-22'',';
PRINT '    @BirthTime = ''14:30:00'',';
PRINT '    @StandardOffOut = @StandardOff OUTPUT,';
PRINT '    @DSTOffsetOut = @DSTOff OUTPUT;';
PRINT 'SELECT @StandardOff AS StandardOffset_Hours, @DSTOff AS DSTOffset_Hours;';
PRINT '-- Verwacht: StandardOffset ≈ 0.3255 uur (19.53 min)';
PRINT '';
PRINT '-- Test 2: Amsterdam 2025 (moderne tijd)';
PRINT 'DECLARE @StandardOff2 DECIMAL(10,2), @DSTOff2 DECIMAL(10,2);';
PRINT 'EXEC DAT.prc_GetCityTimeDetails';
PRINT '    @iMethod = ''GET_CITY_DETAILS'',';
PRINT '    @WCC_ID = 2759794,';
PRINT '    @BirthDate = ''2025-07-15'',';
PRINT '    @BirthTime = ''15:00:00'',';
PRINT '    @StandardOffOut = @StandardOff2 OUTPUT,';
PRINT '    @DSTOffsetOut = @DSTOff2 OUTPUT;';
PRINT 'SELECT @StandardOff2 AS StandardOffset_Hours, @DSTOff2 AS DSTOffset_Hours;';
PRINT '-- Verwacht: StandardOffset = 1.0 uur, DSTOffset = 1.0 uur (zomer)';
PRINT '';
GO
