USE [MCA_HOROSCOPE_CS]
GO

/*******************************************************************************
Project         : MCA-ASTRO (MCA_HOROSCOPE_CS)
Version         : 01.01.001
Database        : MCA_HOROSCOPE_CS
Author          : Mike Cabolet (via Antigravity AI)
Date            : 2026-12-24
Description     : Version 01.01.001 - Removes URD_HTY_Number = @HTY_Number
                  filter from GET_RECORD_DATA in HOR.prc_HOR_RadixData so
                  progression radices (URD_HTY_Number = 2) can be retrieved by
                  their primary key URD_ID.
*******************************************************************************/
ALTER PROCEDURE [HOR].[prc_HOR_RadixData]
    @iMethod NVARCHAR(50) = 'SAVE_DATA'         ,       /*--  SAVE_DATA, GET_ALL_DATA, GET_RECORD_DATA, GET_LAST_USER_DATA, DELETE_RECORD, GET_HOUSE_SYSTEM,GET_USER_RADIX */
    @URD_ID                INT           = NULL ,
    @HTY_Number            INT           = 1    ,
    @URD_User              NVARCHAR(255) = NULL ,
    @URD_Name              NVARCHAR(100) = NULL ,
    @URD_MiddleName        NVARCHAR(100) = NULL ,
    @URD_LastName          NVARCHAR(100) = NULL ,
    @URD_BirthDay          DATE          = NULL ,
    @URD_BirthTime         TIME          = NULL ,
    @URD_GMT               TIME          = NULL ,
    @URD_EffectiveDate     DATE          = NULL ,
    @URD_WCC_ID            INT           = NULL ,
    @URD_ManualCoordinate  INT           = 0    ,
    @URD_BirthCity         NVARCHAR(255) = NULL ,
    @URD_Country           NVARCHAR(100) = NULL ,
    @URD_Region            NVARCHAR(100) = NULL ,
    @URD_Latitude_DMS      NVARCHAR(50)  = NULL ,
    @URD_Lat_NS            CHAR(1)       = NULL ,
    @URD_Longitude_DMS     NVARCHAR(50)  = NULL ,
    @URD_Long_EW           CHAR(1)       = NULL ,
    @URD_Latitude_Decimal  DECIMAL(10,8) = NULL ,
    @URD_Longitude_Decimal DECIMAL(11,8) = NULL ,
    @URD_TimeZone          DECIMAL(4,2)  = NULL ,
    @URD_IsDST             INT           = 0    ,
    @URD_DSTOffset         DECIMAL(4,2)  = NULL ,
    @URD_SiderealTime      DECIMAL(10,6) = NULL ,
    @URD_HouseSystem       INT           = NULL ,
    @LNG            INT           = NULL,
    @URD_WheelMode         INT           = NULL
AS
    /*
    -- EXAMPLES:

    exec [HOR].[prc_HOR_RadixData]
        @iMethod        =   'GET_HOUSE_SYSTEM'
    ,   @LNG     =  1

    exec [HOR].[prc_HOR_RadixData]
        @iMethod    =   'GET_RECORD_DATA'
    ,   @URD_ID     =  1

    exec [HOR].[prc_HOR_RadixData]
        @iMethod    =   'GET_ALL_DATA'
    ,   @URD_User   =   'mike@cabolet.com'
    

    exec [HOR].[prc_HOR_RadixData]
        @iMethod    =   'DELETE_RECORD'
    ,   @URD_ID     =   53

    */

    BEGIN
        DECLARE @CountRecords       INT =   0
        DECLARE @Return_URD_ID      INT =   0
        DECLARE @ReturnUsertName    NVARCHAR(255)   =   NULL
        SET NOCOUNT ON;

-- DEBUG: Log alle parameters
IF @iMethod = 'SAVE_DATA'
BEGIN
    PRINT '=== DEBUG prc_HOR_RadixData SAVE_DATA ==='
    PRINT '  @URD_WCC_ID: ' + ISNULL(CAST(@URD_WCC_ID AS VARCHAR), 'NULL')
    PRINT '  @URD_ManualCoordinate: ' + CAST(@URD_ManualCoordinate AS VARCHAR)
    PRINT '  @URD_SiderealTime: ' + ISNULL(CAST(@URD_SiderealTime AS VARCHAR), 'NULL')
END

        IF @iMethod = 'SAVE_DATA'
            -- =============================================================================
            -- 1. SAVE/UPDATE USER RADIX DATA
            -- Uses MERGE for UPSERT logic
            -- Returns: URD_ID of affected row
            -- =============================================================================
            BEGIN
                -- Auto-calculate URD_EffectiveDate (and URD_GMT if NULL) when BirthDay is provided
                IF @URD_BirthDay IS NOT NULL AND (@URD_EffectiveDate IS NULL OR @URD_GMT IS NULL)
                BEGIN
                    DECLARE @vCalcTime      TIME(0)   = ISNULL(@URD_BirthTime, CAST('12:00:00' AS TIME(0)));
                    DECLARE @vCalcLocalDT   DATETIME2 = DATETIME2FROMPARTS(
                                                            YEAR(@URD_BirthDay), MONTH(@URD_BirthDay), DAY(@URD_BirthDay),
                                                            DATEPART(HOUR, @vCalcTime), DATEPART(MINUTE, @vCalcTime), DATEPART(SECOND, @vCalcTime), 0, 0
                                                        );
                    DECLARE @vCalcDSTOff    DECIMAL(5,2) = CASE
                                                               WHEN ISNULL(@URD_IsDST, 0) = 1
                                                               THEN -ABS(CASE WHEN ISNULL(@URD_DSTOffset, 0) > 0 THEN @URD_DSTOffset ELSE 1.00 END)
                                                               ELSE 0.00
                                                           END;
                    DECLARE @vCalcTotalSec  INT       = CAST(ROUND((ISNULL(@URD_TimeZone, 0.00) + @vCalcDSTOff) * 3600.0, 0) AS INT);
                    DECLARE @vCalcGmtDT     DATETIME2 = DATEADD(SECOND, @vCalcTotalSec, @vCalcLocalDT);

                    IF @URD_EffectiveDate IS NULL
                        SET @URD_EffectiveDate = CAST(@vCalcGmtDT AS DATE);
                    IF @URD_GMT IS NULL
                        SET @URD_GMT = CAST(@vCalcGmtDT AS TIME(0));
                END
                SELECT @CountRecords = COUNT(*) FROM [HOR].[tbl_HOR_URD_UserRadixData] WHERE URD_ID = @URD_ID
                IF @CountRecords > 0
                    BEGIN
                        -- =============================================================================
                        --  UPDATE
                        -- =============================================================================
                        --  SELECT URD_BirthDay = @URD_BirthDay
                        --  SELECT CountRecords = @CountRecords

                        UPDATE urd
                        SET
                            urd.URD_HTY_Number          = @HTY_Number               ,
                            urd.URD_Name                = @URD_Name                 ,
                            urd.URD_MiddleName          = @URD_MiddleName           ,
                            urd.URD_LastName            = @URD_LastName             ,
                            urd.URD_BirthDay            = @URD_BirthDay             ,
                            urd.URD_BirthTime           = @URD_BirthTime            ,
                            urd.URD_GMT                 = @URD_GMT                  ,
                            urd.URD_EffectiveDate       = @URD_EffectiveDate        ,
                            urd.URD_BirthCity           = @URD_BirthCity            ,
                            urd.URD_Country             = @URD_Country              ,
                            urd.URD_Region              = @URD_Region               ,
                            urd.URD_Latitude_DMS        = @URD_Latitude_DMS         ,
                            urd.URD_Lat_NS              = @URD_Lat_NS               ,
                            urd.URD_Longitude_DMS       = @URD_Longitude_DMS        ,
                            urd.URD_Long_EW             = @URD_Long_EW              ,
                            urd.URD_Latitude_Decimal    = @URD_Latitude_Decimal     ,
                            urd.URD_Longitude_Decimal   = @URD_Longitude_Decimal    ,
                            urd.URD_TimeZone            = @URD_TimeZone             ,
                            urd.URD_IsDST               = @URD_IsDST                ,
                            urd.URD_DSTOffset           = @URD_DSTOffset            ,
                            urd.URD_HouseSystem         = @URD_HouseSystem          ,
                            urd.URD_WCC_ID              = @URD_WCC_ID               ,
                            urd.URD_ManualCoordinate    = @URD_ManualCoordinate     ,
                            urd.URD_SiderealTime        = @URD_SiderealTime         ,
                            urd.URD_LNG_ID              = @LNG                      ,
                            urd.URD_WheelMode           = ISNULL(@URD_WheelMode, urd.URD_WheelMode),
                            urd.URD_Modified_Date       = GETDATE()
                        FROM
                            [HOR].[tbl_HOR_URD_UserRadixData] urd
                        WHERE
                            URD_ID              =   @URD_ID
                        AND
                            urd.URD_HTY_Number  =   @HTY_Number

                        SELECT URD_ID  =   @URD_ID
                    END
                ELSE
                    -- =============================================================================
                    --  INSERT
                    -- =============================================================================
                    BEGIN
                        INSERT INTO [HOR].[tbl_HOR_URD_UserRadixData]
                            (
                                URD_HTY_Number
                              , URD_User
                              , URD_Name
                              , URD_MiddleName
                              , URD_LastName
                              , URD_BirthDay
                              , URD_BirthTime
                              , URD_GMT
                              , URD_EffectiveDate
                              , URD_BirthCity
                              , URD_Country
                              , URD_Region
                              , URD_Latitude_DMS
                              , URD_Lat_NS
                              , URD_Longitude_DMS
                              , URD_Long_EW
                              , URD_Latitude_Decimal
                              , URD_Longitude_Decimal
                              , URD_TimeZone
                              , URD_IsDST
                              , URD_DSTOffset
                              , URD_HouseSystem
                              , URD_WCC_ID
                              , URD_ManualCoordinate
                              , URD_SiderealTime
                              , URD_LNG_ID
                              , URD_WheelMode
                              , URD_Created_Date
                              , URD_Modified_Date
                            )
                        VALUES
                            (
                                @HTY_Number
                              , @URD_User
                              , @URD_Name
                              , @URD_MiddleName
                              , @URD_LastName
                              , @URD_BirthDay
                              , @URD_BirthTime
                              , @URD_GMT
                              , @URD_EffectiveDate
                              , @URD_BirthCity
                              , @URD_Country
                              , @URD_Region
                              , @URD_Latitude_DMS
                              , @URD_Lat_NS
                              , @URD_Longitude_DMS
                              , @URD_Long_EW
                              , @URD_Latitude_Decimal
                              , @URD_Longitude_Decimal
                              , @URD_TimeZone
                              , @URD_IsDST
                              , @URD_DSTOffset
                              , @URD_HouseSystem
                              , @URD_WCC_ID
                              , @URD_ManualCoordinate
                              , @URD_SiderealTime
                              , @LNG
                              , ISNULL(@URD_WheelMode, 1)
                              , GETDATE()
                              , GETDATE()
                            );

                         SELECT @URD_ID =  SCOPE_IDENTITY();

                    --===============================================================================================
                    -- New user get his own User Aspect Type  in where he can change the ORBs and the Aspectt names
                    --===============================================================================================

                    INSERT INTO [HOR].[TBL_HOR_UAT_USERASPECTTYPE]
                        (
                            UTA_URD_ID       ,
                            UAT_Number       ,
                            UAT_Name         ,
                            UAT_Symbol       ,
                            UAT_Angle        ,
                            UAT_Orbdefault   ,
                            UAT_Active       ,
                            UAT_Lng_Number   ,
                            UAT_AspectType   ,
                            UAT_OrbRadixMajor,
                            UAT_OrbRadixMinor
                        )
                        SELECT
                            @URD_ID                ,
                            ATD_Number       ,
                            ATD_Name         ,
                            ATD_Symbol       ,
                            ATD_Angle        ,
                            ATD_Orbdefault   ,
                            ATD_Active       ,
                            ATD_LNG_Number   ,
                            ATD_AspectType   ,
                            ATD_OrbRadixMajor,
                            ATD_OrbRadixMinor

                        FROM
                            [HOR].[tbl_HOR_ATD_AspectTypeDefault]


                        SELECT URD_ID = @URD_ID
                END
            END
        IF @iMethod = 'GET_ALL_DATA'
            BEGIN
                -- =============================================================================
                -- 2a.  CHECK if [URD_Created_Date] and [URD_Modified_Date] are the same
                --      This meens the record is never updated and empty
                -- =============================================================================

                --DELETE HOR.tbl_HOR_URD_UserRadixData
                --WHERE [URD_Created_Date] = [URD_Modified_Date]

                -- =============================================================================
                -- 2b. GET USER RADIX DATA BY URD_USER (Name or eMail)
                -- =============================================================================
                SET NOCOUNT ON;
                SELECT
                    [URD_ID]
                ,   [URD_HTY_Number]
                ,   [URD_User]
                ,   [URD_Name]
                ,   [URD_MiddleName]
                ,   [URD_LastName]
                ,   [URD_BirthDay]
                ,   [URD_BirthTime]
                ,   [URD_GMT]
                ,   [URD_EffectiveDate]
                ,   [URD_BirthCity]
                ,   [URD_Country]
                ,   [URD_Region]
                ,   [URD_Latitude_DMS]
                ,   [URD_Lat_NS]
                ,   [URD_Longitude_DMS]
                ,   [URD_Long_EW]
                ,   [URD_Latitude_Decimal]
                ,   [URD_Longitude_Decimal]
                ,   [URD_TimeZone]
                ,   [URD_IsDST]
                ,   [URD_DSTOffset]
                ,   [URD_HouseSystem]
                ,   URD_WCC_ID
                ,   URD_ManualCoordinate
                ,   URD_SiderealTime
                ,   [URD_LNG_ID]
                ,   [URD_WheelMode]
                ,   [URD_Created_Date]
                ,   [URD_Modified_Date]
                FROM
                    HOR.tbl_HOR_URD_UserRadixData
                WHERE
                    [URD_User]          =   @URD_USER
                AND
                    [URD_HTY_Number]    =   @HTY_Number
            END
        IF @iMethod = 'GET_RECORD_DATA'
            BEGIN
                -- =============================================================================
                -- 3. GET USER RADIX DATA BY URD_ID
                -- =============================================================================
                SET NOCOUNT ON;

                SELECT
                    [URD_ID]
                ,   [URD_HTY_Number]
                ,   [URD_User]
                ,   [URD_Name]
                ,   [URD_MiddleName]
                ,   [URD_LastName]
                ,   [URD_BirthDay]
                ,   [URD_BirthTime]
                ,   [URD_GMT]
                ,   [URD_EffectiveDate]
                ,   [URD_BirthCity]
                ,   [URD_Country]
                ,   [URD_Region]
                ,   [URD_Latitude_DMS]
                ,   [URD_Lat_NS]
                ,   [URD_Longitude_DMS]
                ,   [URD_Long_EW]
                ,   [URD_Latitude_Decimal]
                ,   [URD_Longitude_Decimal]
                ,   [URD_TimeZone]
                ,   [URD_IsDST]
                ,   [URD_DSTOffset]
                ,   [URD_HouseSystem]
                ,   URD_WCC_ID
                ,   URD_ManualCoordinate
                ,   URD_SiderealTime
                ,   [URD_LNG_ID]
                ,   [URD_WheelMode]
                ,   [URD_Created_Date]
                ,   [URD_Modified_Date]
                FROM
                    HOR.tbl_HOR_URD_UserRadixData
                WHERE
                    URD_ID = @URD_ID
                ORDER BY
                    [URD_Name]
                ,   [URD_MiddleName]
                ,   [URD_LastName]
                ,   [URD_BirthDay]
            END

        IF @iMethod = 'GET_LAST_USER_DATA'
            -- =============================================================================
            -- 4. GET LATEST USER RADIX DATA
            -- =============================================================================
            BEGIN
                SET NOCOUNT ON;
                    -- select URD_User = @URD_User
                    SELECT TOP 1 
                        [URD_ID]
                      , [URD_HTY_Number]
                      , [URD_User]
                      , [URD_Name]
                      , [URD_MiddleName]
                      , [URD_LastName]
                      , [URD_BirthDay]
                      , [URD_BirthTime]
                      , [URD_GMT]
                      , [URD_EffectiveDate]
                      , [URD_BirthCity]
                      , [URD_Country]
                      , [URD_Region]
                      , [URD_Latitude_DMS]
                      , [URD_Lat_NS]
                      , [URD_Longitude_DMS]
                      , [URD_Long_EW]
                      , [URD_Latitude_Decimal]
                      , [URD_Longitude_Decimal]
                      , [URD_TimeZone]
                      , [URD_IsDST]
                      , [URD_DSTOffset]
                      , [URD_HouseSystem]
                      , URD_WCC_ID
                      , URD_ManualCoordinate
                      , URD_SiderealTime
                      , [URD_LNG_ID]
                ,   [URD_WheelMode]
                ,   [URD_Created_Date]
                      , [URD_Modified_Date]
                    FROM
                        HOR.tbl_HOR_URD_UserRadixData
                    WHERE
                        URD_User = @URD_User
                    AND
                        [URD_HTY_Number]    =   @HTY_Number
                    ORDER BY
                        URD_Modified_Date DESC;
            END

        IF @iMethod = 'DELETE_RECORD'
            -- =============================================================================
            -- 5. DELETE USER RADIX DATA BY ID
            -- Returns: Number of rows affected
            -- =============================================================================
            BEGIN
                -- =============================================================================
                -- 5a. Get the user name from URD_ID
                -- =============================================================================                
                SELECT
                    @ReturnUsertName =  [URD_User]
                FROM
                    [HOR].[tbl_HOR_URD_UserRadixData]
                WHERE
                    URD_ID = @URD_ID
                IF @ReturnUsertName IS NOT NULL
                    BEGIN
                        BEGIN TRY
                            DELETE
                            FROM
                                HOR.tbl_HOR_URD_UserRadixData
                            WHERE
                                URD_ID = @URD_ID
                            AND
                                [URD_HTY_Number]    =   @HTY_Number
                            -- =============================================================================
                            -- 5b. Get the last URD_ID based on the [URD_User]
                            -- =============================================================================    
                            SELECT TOP 1
                                Return_URD_ID = URD_ID
                            FROM
                                [HOR].[tbl_HOR_URD_UserRadixData]
                            WHERE
                                [URD_User] = @ReturnUsertName
                            AND
                                [URD_HTY_Number]    =   @HTY_Number
                            ORDER BY 
                                [URD_Modified_Date] DESC
                        END TRY

                        BEGIN CATCH
                            SELECT Return_URD_ID = 0
                        END CATCH
                    END
                ELSE
                    BEGIN
                        SELECT Return_URD_ID = -2
                    END
            END

        IF @iMethod = 'GET_HOUSE_SYSTEM'
            -- =============================================================================
            -- 6. Get the active available house systems
            -- =============================================================================
            BEGIN
            
                SELECT
                    *
                FROM
                    HOR.tbl_HOR_HSY_HouseSystems
                WHERE
                    HSY_IsActive   = 1
                AND HSY_LNG_Number = @LNG
                ORDER BY
                    [HSY_Name]

            END
        IF @iMethod = 'GET_USER_RADIX'
            -- =============================================================================
            -- 6. Get the user radix  house Cusps
            -- =============================================================================
            BEGIN
                SELECT
                    uhr.UHR_HTY_Number              ,
                    uhr.UHR_House_Number            ,
                    uhr.UHR_Longitude_Decimal       ,
                    uhr.UHR_str_PlanetCoordinate    ,
                    uhr.UHR_ASI_Number              ,
                    asi.ASI_Symbol                  ,
                    asi.ASI_Name
                FROM
                    [HOR].[tbl_HOR_UHR_UserHoroscopeRadix] uhr
                LEFT JOIN [HOR].[tbl_HOR_ASI_Astro_Sign] asi ON asi.ASI_Number = uhr.UHR_ASI_Number AND asi.ASI_LNG_Number = @LNG
                WHERE
                    uhr.UHR_URD_ID = @URD_ID
                --AND
                --    uhr.[UHR_HTY_Number]    =   @HTY_Number
                ORDER BY uhr.UHR_House_Number
            END
        IF @iMethod = 'GET_WHEEL_TYPES'
            BEGIN
                SET NOCOUNT ON;
                SELECT
                    [WTY_ID],
                    [WTY_Number],
                    [WTY_LNG_Number],
                    [WTY_Name],
                    [WTY_Description]
                FROM [HOR].[tbl_WTY_WheelType]
                WHERE [WTY_IsActive] = 1
                  AND [WTY_LNG_Number] = ISNULL(@LNG, 1)
                ORDER BY [WTY_Number];
            END
        IF @iMethod = 'SAVE_WHEEL_MODE'
            BEGIN
                SET NOCOUNT ON;
                UPDATE [HOR].[tbl_HOR_URD_UserRadixData]
                SET [URD_WheelMode] = ISNULL(@URD_WheelMode, 1),
                    [URD_Modified_Date] = GETDATE()
                WHERE [URD_ID] = @URD_ID;
                SELECT URD_ID = @URD_ID;
            END
    END
GO
