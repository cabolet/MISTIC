-- =============================================================================
-- Fix voor prc_HOR_RadixData - GEBRUIK URD_ID voor UPDATE/INSERT beslissing
-- =============================================================================
-- PROBLEEM: De stored procedure negeert @URD_ID en probeert altijd een INSERT
--           Dit veroorzaakt duplicate key errors op de unique index:
--           UQ_HOR_URD_User_BirthDate_Location (User, BirthDate, Location)
--
-- OPLOSSING: Check @URD_ID parameter:
--            - Als @URD_ID IS NULL OF = 0 → INSERT nieuw record
--            - Als @URD_ID > 0 → UPDATE bestaand record
-- =============================================================================

USE [MCA_HOROSCOPE]
GO

ALTER PROCEDURE [HOR].[prc_HOR_RadixData]
    @iMethod VARCHAR(50),
    @URD_ID INT = NULL,
    @URD_User VARCHAR(255) = NULL,
    @URD_Name NVARCHAR(30) = NULL,
    @URD_MiddleName NVARCHAR(30) = NULL,
    @URD_LastName NVARCHAR(40) = NULL,
    @URD_BirthDay DATE = NULL,
    @URD_BirthTime TIME = NULL,
    @URD_GMT TIME = NULL,
    @URD_BirthCity NVARCHAR(100) = NULL,
    @URD_Country NVARCHAR(100) = NULL,
    @URD_Region NVARCHAR(100) = NULL,
    @URD_Latitude_DMS NVARCHAR(50) = NULL,
    @URD_Lat_NS CHAR(1) = NULL,
    @URD_Longitude_DMS NVARCHAR(50) = NULL,
    @URD_Long_EW CHAR(1) = NULL,
    @URD_Latitude_Decimal DECIMAL(10, 8) = NULL,
    @URD_Longitude_Decimal DECIMAL(11, 8) = NULL,
    @URD_TimeZone DECIMAL(4, 2) = NULL,
    @URD_IsDST BIT = 0,
    @URD_DSTOffset DECIMAL(4, 2) = NULL,
    @URD_HouseSystem INT = NULL,
    @URD_LNG_ID INT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    -- =========================================================================
    -- SAVE_DATA: INSERT OF UPDATE op basis van @URD_ID
    -- =========================================================================
    IF @iMethod = 'SAVE_DATA'
    BEGIN
        -- BELANGRIJK: Check of @URD_ID is opgegeven
        -- NULL of 0 = INSERT (nieuw record)
        -- > 0 = UPDATE (bestaand record)
        
        IF @URD_ID IS NULL OR @URD_ID = 0
        BEGIN
            -- INSERT NIEUW RECORD
            INSERT INTO HOR.tbl_HOR_URD_UserRadixData
            (
                URD_User,
                URD_Name,
                URD_MiddleName,
                URD_LastName,
                URD_BirthDay,
                URD_BirthTime,
                URD_GMT,
                URD_BirthCity,
                URD_Country,
                URD_Region,
                URD_Latitude_DMS,
                URD_Lat_NS,
                URD_Longitude_DMS,
                URD_Long_EW,
                URD_Latitude_Decimal,
                URD_Longitude_Decimal,
                URD_TimeZone,
                URD_IsDST,
                URD_DSTOffset,
                URD_HouseSystem,
                URD_LNG_ID,
                URD_Created,
                URD_Modified
            )
            VALUES
            (
                @URD_User,
                @URD_Name,
                @URD_MiddleName,
                @URD_LastName,
                @URD_BirthDay,
                @URD_BirthTime,
                @URD_GMT,
                @URD_BirthCity,
                @URD_Country,
                @URD_Region,
                @URD_Latitude_DMS,
                @URD_Lat_NS,
                @URD_Longitude_DMS,
                @URD_Long_EW,
                @URD_Latitude_Decimal,
                @URD_Longitude_Decimal,
                @URD_TimeZone,
                @URD_IsDST,
                @URD_DSTOffset,
                @URD_HouseSystem,
                @URD_LNG_ID,
                GETDATE(),
                GETDATE()
            );
            
            -- Return de nieuwe URD_ID
            SELECT SCOPE_IDENTITY() AS URD_ID;
        END
        ELSE
        BEGIN
            -- UPDATE BESTAAND RECORD
            UPDATE HOR.tbl_HOR_URD_UserRadixData
            SET
                URD_Name = @URD_Name,
                URD_MiddleName = @URD_MiddleName,
                URD_LastName = @URD_LastName,
                URD_BirthDay = @URD_BirthDay,
                URD_BirthTime = @URD_BirthTime,
                URD_GMT = @URD_GMT,
                URD_BirthCity = @URD_BirthCity,
                URD_Country = @URD_Country,
                URD_Region = @URD_Region,
                URD_Latitude_DMS = @URD_Latitude_DMS,
                URD_Lat_NS = @URD_Lat_NS,
                URD_Longitude_DMS = @URD_Longitude_DMS,
                URD_Long_EW = @URD_Long_EW,
                URD_Latitude_Decimal = @URD_Latitude_Decimal,
                URD_Longitude_Decimal = @URD_Longitude_Decimal,
                URD_TimeZone = @URD_TimeZone,
                URD_IsDST = @URD_IsDST,
                URD_DSTOffset = @URD_DSTOffset,
                URD_HouseSystem = @URD_HouseSystem,
                URD_LNG_ID = @URD_LNG_ID,
                URD_Modified = GETDATE()
            WHERE URD_ID = @URD_ID
              AND URD_User = @URD_User; -- Zeker weten dat user zijn eigen record update
            
            -- Return de bestaande URD_ID
            SELECT @URD_ID AS URD_ID;
        END
        
        RETURN;
    END

    -- =========================================================================
    -- GET_LAST_USER_DATA: Haal meest recente radix voor user
    -- =========================================================================
    IF @iMethod = 'GET_LAST_USER_DATA'
    BEGIN
        SELECT TOP 1 *
        FROM HOR.tbl_HOR_URD_UserRadixData
        WHERE URD_User = @URD_User
        ORDER BY URD_Modified DESC, URD_ID DESC;
        
        RETURN;
    END

    -- =========================================================================
    -- GET_ALL_DATA: Haal alle radixen voor user
    -- =========================================================================
    IF @iMethod = 'GET_ALL_DATA'
    BEGIN
        SELECT *
        FROM HOR.tbl_HOR_URD_UserRadixData
        WHERE URD_User = @URD_User
        ORDER BY URD_Modified DESC, URD_ID DESC;
        
        RETURN;
    END

    -- =========================================================================
    -- GET_RECORD_DATA: Haal specifiek record op URD_ID
    -- =========================================================================
    IF @iMethod = 'GET_RECORD_DATA'
    BEGIN
        SELECT *
        FROM HOR.tbl_HOR_URD_UserRadixData
        WHERE URD_ID = @URD_ID;
        
        RETURN;
    END

    -- =========================================================================
    -- DELETE_RECORD: Verwijder record op URD_ID
    -- =========================================================================
    IF @iMethod = 'DELETE_RECORD'
    BEGIN
        DELETE FROM HOR.tbl_HOR_URD_UserRadixData
        WHERE URD_ID = @URD_ID
          AND URD_User = @URD_User; -- Zeker weten dat user zijn eigen record verwijdert
        
        RETURN;
    END
END
GO

-- =============================================================================
-- TEST SCENARIO'S
-- =============================================================================

-- TEST 1: INSERT nieuw record (@URD_ID = NULL)
DECLARE @NewID INT;
EXEC [HOR].[prc_HOR_RadixData]
    @iMethod = 'SAVE_DATA',
    @URD_ID = NULL,  -- NULL = INSERT
    @URD_User = 'test@example.com',
    @URD_Name = 'Test',
    @URD_LastName = 'Person',
    @URD_BirthDay = '2000-01-01',
    @URD_BirthCity = 'Amsterdam',
    @URD_Latitude_Decimal = 52.3676,
    @URD_Longitude_Decimal = 4.9041;
    
-- TEST 2: UPDATE bestaand record (@URD_ID = bekende ID)
-- (vervang 123 met een echte URD_ID uit de database)
EXEC [HOR].[prc_HOR_RadixData]
    @iMethod = 'SAVE_DATA',
    @URD_ID = 123,  -- Bestaande ID = UPDATE
    @URD_User = 'test@example.com',
    @URD_Name = 'Updated Test',
    @URD_LastName = 'Person',
    @URD_BirthDay = '2000-01-01',
    @URD_BirthCity = 'Rotterdam',  -- Gewijzigd
    @URD_Latitude_Decimal = 51.9225,
    @URD_Longitude_Decimal = 4.4792;

-- =============================================================================
-- VERIFICATIE
-- =============================================================================

-- Check of de unique constraint nog steeds werkt
-- Dit zou MOETEN SLAGEN als het UPDATE scenario wordt gebruikt
-- Dit zou MOETEN FALEN als het INSERT scenario wordt gebruikt (duplicate)

/*
    UNIQUE INDEX: UQ_HOR_URD_User_BirthDate_Location
    Columns: (URD_User, URD_BirthDay, URD_BirthCity)
    
    Betekenis: Eén user kan niet twee keer dezelfde geboortedatum + locatie hebben
               TENZIJ het een UPDATE is van een bestaand record
*/
