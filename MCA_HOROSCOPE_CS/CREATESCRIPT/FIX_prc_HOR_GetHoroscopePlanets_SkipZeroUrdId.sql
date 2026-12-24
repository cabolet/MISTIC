USE [MCA_HOROSCOPE_CS]
GO

/*******************************************************************************
Project         : MCA-ASTRO (MCA_HOROSCOPE_CS)
Version         : 01.01.001
Database        : MCA_HOROSCOPE_CS
Author          : Mike Cabolet (via Antigravity AI)
Date            : 2026-12-23
Description     : Version 01.01.001 - Guards UHP INSERT/UPDATE with IF @URD_ID > 0
                  so in-memory calculations (e.g. LocalRadixNow) do not violate
                  FK_tbl_HOR_UHP_UserHoroscopePlanets_tbl_HOR_URD_UserRadixData.
*******************************************************************************/
ALTER PROCEDURE HOR.prc_HOR_GetHoroscopePlanets
    @iMethod        NVARCHAR(50)        =   'PLANETS_FULL'      --  PLANETS_FULL,   
                                                                --  PLANETS_SMALL,
                                                                --  PLANETS_LIST,
                                                                --  DELETE_PLANETSFROMDB, 
                                                                --  GET_PLANET_NAMES,
                                                                --  GET_PLANET_RADIX_NAMES, 
                                                                --  GET_SAVEDPLANETSCOUNT,
                                                                --  GET_SAVED_PLANETS,
                                                                --  GET_RADIX_HOUSES,
                                                                --  GET_SAVED_PLANETS_ONLY
                                                                --  GET_SVG_PLANET_LIST
                                                                --  GET_SVG_HOUSE_LIST
,   @URD_ID         INT                 =   0
,   @HTY_Number     INT                 =   1
,   @B_Date         DATE                =   '20000101'
,   @B_Time         TIME(7)             =   '00:00'           
,   @LNG            INT                 =   1
,   @iECHO          INT                 =   0
AS
/*

EXEC HOR.prc_HOR_GetHoroscopePlanets
        @iMethod    =   'PLANETS_FULL'
    ,   @URD_ID     =   2
    ,   @B_Date     =   '1954-02-14'
    ,   @B_Time     =   '14:48'
    ,   @LNG    =   1

*/
    BEGIN

        DECLARE @LongDecimal		DECIMAL(18,10)  
        DECLARE @LatDecimal		    DECIMAL(18,10) 
        DECLARE @SignNumber			INT
        DECLARE @Degrees			INT
        DECLARE @Minutes			INT
        DECLARE @Seconds			INT
        DECLARE @SignSymbol         NVARCHAR(20)
        DECLARE @DateTimeResult     DECIMAL(38,18)
        DECLARE @FormattedPosition	NVARCHAR(20)

        DECLARE @JulianDay      DECIMAL(18,10)          --  =   2434787.5000000000
        DECLARE @SideralTime    TIME(7)                 --  =   '09:33:54.8000000'
        DECLARE @SunLong        DECIMAL(18,10)          --  =   325.3870845910
        DECLARE @MoonLong       DECIMAL(18,10)          --  =   108.3391570000
        DECLARE @AscLong        DECIMAL(18,10)          --  =   125.6457000000
        DECLARE @NNodeLong      DECIMAL(18,10)          --  =
        DECLARE @NNodeLat       DECIMAL(18,10)          --  =
        DECLARE @SNode          DECIMAL(18,10)          --  =
        DECLARE @NNodeSpeed     DECIMAL(18,10)          --  =
        DECLARE @NNodeDirection CHAR(1)                 --  =  

        DECLARE @PlanetsExists  INT =   0

        IF @iMethod = 'PLANETS_FULL' OR @iMethod    = 'PLANETS_SMALL' OR  @iMethod = 'PLANETS_LIST' 
            BEGIN
                DECLARE @PlanetResult TABLE
                (
                    URD_ID                  INT                 NULL
                  , HTY_Number              INT                 NULL
                  , [Date]                  DATE                NULL
                  , [Time]                  TIME(7)             NULL
                  , [JulianDay]             DECIMAL(18,10)      NULL
                  , [SideralTime]           TIME(7)             NULL
                  , [Longitude_Decimal]     DECIMAL(18,10)      NULL
                  , [SignSymbol]            NVARCHAR(20)        NULL
                  , [str_PlanetCoordinate]  VARCHAR(50)         NULL
                  , [APN_Number]            INT                 NULL
                  , [ASI_Number]            INT                 NULL
                  , [Direction]             CHAR(1)             NULL
                  , [Speed_Decimal]         DECIMAL(18,10)      NULL
                  , [Coordiname_Degree]     INT                 NULL
                  , [Coordiname_Minute]     INT                 NULL
                  , [Coordiname_Second]     INT                 NULL
                  , [Latitude_Decimal]      DECIMAL(18,10)      NULL
                  , [LNG_ID]                INT            DEFAULT 1
                )
                INSERT INTO @PlanetResult
                (
                    URD_ID
                  , HTY_Number
                  , [Date] 
                  , [Time]
                  , [JulianDay]             
                  , [SideralTime]           
                  , [Longitude_Decimal] 
                  , [SignSymbol]
                  , [str_PlanetCoordinate]  
                  , [APN_Number]            
                  , [ASI_Number]            
                  , [Direction]             
                  , [Speed_Decimal]         
                  , [Coordiname_Degree]     
                  , [Coordiname_Minute]     
                  , [Coordiname_Second]     
                  , [Latitude_Decimal]  
                  , [LNG_ID]
                )
                SELECT
                    @URD_ID                                                                                                                    ,
                    @HTY_Number                                                                                                                ,
                    @B_Date                                                                                                                    ,
                    @B_Time                                                                                                                    ,
                    [AED_JulianDay]                                                                                                            ,
                    [AED_SideralTime]                                                                                                          ,
                    [Longitude_Decimal] = HOR.fun_Time2Seconds(@B_Time)*([AED_Speed_Decimal] /86400)+ [AED_Longitude_Decimal]                  ,
                    (
                        SELECT
                            SignSymbol
                        FROM
                            HOR.fun_HOR_FormatDecimal(HOR.fun_Time2Seconds(@B_Time)*([AED_Speed_Decimal] /86400)+ [AED_Longitude_Decimal] ,1)) ,
                    (
                        SELECT
                            FormattedPosition
                        FROM
                            HOR.fun_HOR_FormatDecimal(HOR.fun_Time2Seconds(@B_Time)*([AED_Speed_Decimal] /86400)+ [AED_Longitude_Decimal] ,1)) ,
                    [AED_APN_Number]                                                                                                           ,
                    (
                        SELECT
                            SignNumber
                        FROM
                            HOR.fun_HOR_FormatDecimal(HOR.fun_Time2Seconds(@B_Time)*([AED_Speed_Decimal] /86400)+ [AED_Longitude_Decimal] ,1)) ,
                    [AED_Direction]                                                                                                            ,
                    [AED_Speed_Decimal]                                                                                                        ,
                    (
                        SELECT
                            [Degrees]
                        FROM
                            HOR.fun_HOR_FormatDecimal(HOR.fun_Time2Seconds(@B_Time)*([AED_Speed_Decimal] /86400)+ [AED_Longitude_Decimal] ,1)) ,
                    (
                        SELECT
                            [Minutes]
                        FROM
                            HOR.fun_HOR_FormatDecimal(HOR.fun_Time2Seconds(@B_Time)*([AED_Speed_Decimal] /86400)+ [AED_Longitude_Decimal] ,1)) ,
                    (
                        SELECT
                            [Seconds]
                        FROM
                            HOR.fun_HOR_FormatDecimal(HOR.fun_Time2Seconds(@B_Time)*([AED_Speed_Decimal] /86400)+ [AED_Longitude_Decimal] ,1)) ,
                    [AED_Latitude_Decimal]                                                                                                     ,
                    @LNG
                FROM
                    [DAT].[tbl_DAT_AED_EphemerisData_ZeroHour]
                    -- [DAT].[tbl_DAT_AED_EphemerisData_ZeroHour_NodeCorrecion]
                WHERE
                    [AED_Date] = @B_Date
                ORDER BY
                    [AED_APN_Number]
--  SELECT '@PlanetResult -01',* FROM @PlanetResult   

                SELECT @JulianDay=[JulianDay],@SideralTime=[SideralTime],@SunLong=[Longitude_Decimal] FROM @PlanetResult WHERE [APN_Number] = 1
                SELECT @MoonLong=[Longitude_Decimal] FROM @PlanetResult WHERE [APN_Number] = 2
                SELECT @AscLong=[UHR_Longitude_Decimal] from [HOR].[tbl_HOR_UHR_UserHoroscopeRadix] WHERE [UHR_URD_ID] = @URD_ID AND [UHR_House_Number] = 1

                SELECT @DateTimeResult = [DAT].[fun_GetInterpolatedMoonLongitude](@B_Date,@B_Time)
                SELECT 
	                @LongDecimal		=	[RawLongitude]
                ,	@FormattedPosition	=	[FormattedPosition]
                ,	@SignNumber			=	[SignNumber]
                ,   @SignSymbol         =   [SignSymbol]
                ,	@Degrees			=	[Degrees] 
                ,	@Minutes			=	[Minutes]
                ,	@Seconds			=	[Seconds] 
                FROM
	               HOR.fun_HOR_FormatDecimal(@DateTimeResult ,@LNG)

                UPDATE pln
                SET [Longitude_Decimal]     =   @LongDecimal
                ,   [str_PlanetCoordinate]  =   @FormattedPosition
                ,   [ASI_Number]            =   @SignNumber
                ,   [SignSymbol]            =   @SignSymbol
                ,   [Coordiname_Degree]     =   @Degrees   
                ,   [Coordiname_Minute]     =   @Minutes   
                ,   [Coordiname_Second]     =   @Seconds

                FROM
                    @PlanetResult pln
                WHERE
                    APN_Number = 2  --  the moon based on Hour
--  SELECT '@PlanetResult -02',* FROM @PlanetResult  

-- SNODE

                SELECT 
                    @NNodeLong      =   [Longitude_Decimal]   
                ,   @NNodeLat       =   [Latitude_Decimal]
                ,   @NNodeSpeed     =   [Speed_Decimal]
                ,   @NNodeDirection =   [Direction]
                FROM 
                    @PlanetResult
                WHERE
                    [APN_Number]    =   11

                INSERT INTO @PlanetResult
                    (
                        HTY_Number             ,
                        [Date]                 ,
                        [Time]                 ,
                        [JulianDay]            ,
                        [SideralTime]          ,
                        [Longitude_Decimal]    ,
                        [SignSymbol]           ,
                        [str_PlanetCoordinate] ,
                        [APN_Number]           ,
                        [ASI_Number]           ,
                        [Direction]            ,
                        [Speed_Decimal]        ,
                        [Coordiname_Degree]    ,
                        [Coordiname_Minute]    ,
                        [Coordiname_Second]    ,
                        [Latitude_Decimal]     ,
                        [LNG_ID]
                    )
                SELECT @HTY_Number,* FROM [HOR].[fun_HOR_GetSouthNode]
                (
                    @B_Date, @B_Time, @JulianDay, @SideralTime,@LNG,@NNodeLong,@NNodeSpeed,@NNodeDirection,@NNodeLat
                )

                --SELECT * FROM [HOR].[fun_HOR_GetSouthNode]
                --(
                --    @B_Date, @B_Time, @JulianDay, @SideralTime,@LNG,@NNodeLong,@NNodeSpeed,@NNodeDirection,@NNodeLat
                --)

                SELECT @MoonLong=[Longitude_Decimal] FROM @PlanetResult WHERE [APN_Number] = 2

                -- Pars Fortunue = 15
                INSERT INTO @PlanetResult
                    (
                        HTY_Number             ,
                        [Date]                 ,
                        [Time]                 ,
                        [JulianDay]            ,
                        [SideralTime]          ,
                        [Longitude_Decimal]    ,
                        [SignSymbol]           ,
                        [str_PlanetCoordinate] ,
                        [APN_Number]           ,
                        [ASI_Number]           ,
                        [Direction]            ,
                        [Speed_Decimal]        ,
                        [Coordiname_Degree]    ,
                        [Coordiname_Minute]    ,
                        [Coordiname_Second]    ,
                        [Latitude_Decimal]     ,
                        [LNG_ID]
                    )
                    SELECT @HTY_Number, * FROM [HOR].fun_HOR_GetParsFortunae( @B_Date, @B_Time, @JulianDay, @SideralTime,@SunLong,@MoonLong,@AscLong,@LNG);


                    -- ASC, 2th, 3th,MC,11th and 12th house cusp
                    INSERT INTO @PlanetResult
                    (
                        HTY_Number             ,
                        [Date]                 ,
                        [Time]                 ,
                        [JulianDay]            ,
                        [SideralTime]          ,
                        [Longitude_Decimal]    ,
                        [SignSymbol]           ,
                        [str_PlanetCoordinate] ,
                        [APN_Number]           ,
                        [ASI_Number]           ,
                        [Direction]            ,
                        [Speed_Decimal]        ,
                        [Coordiname_Degree]    ,
                        [Coordiname_Minute]    ,
                        [Coordiname_Second]    ,
                        [Latitude_Decimal]     ,
                        [LNG_ID]
                    )
                    SELECT @HTY_Number, * FROM [HOR].[fun_HOR_GetAllRadixCusp](@URD_ID,@B_Date,@B_Time, @JulianDay, @SideralTime,@LNG)
                    
         --SELECT * FROM @PlanetResult    

/*                
                
                SELECT
                  B_Date      =   @B_Date
                , B_Time      =   @B_Time
                , JulianDay   =   @JulianDay
                , SideralTime =   @SideralTime
                , SunLong     =   @SunLong
                , MoonLong    =   @MoonLong
                , AscLong     =   @AscLong
                , LNG         =   @LNG
*/
                IF @URD_ID > 0
                BEGIN
                SELECT
                    @PlanetsExists = COUNT(*)
                FROM
                    [HOR].[tbl_HOR_UHP_UserHoroscopePlanets]
                WHERE
                    [UHP_URD_ID] = @URD_ID
                AND
                    UHP_HTY_Number =   @HTY_Number

                IF @PlanetsExists = 0
                    BEGIN
                        INSERT INTO [HOR].[tbl_HOR_UHP_UserHoroscopePlanets]
                        (
                            [UHP_URD_ID]
                        ,   [UHP_HTY_Number]
                        ,   [UHP_ASI_Number]
                        ,   [UHP_APN_Number]
                        ,   [UHP_Longitude_Decimal]
                        ,   [UHP_Latitude_Decimal]
                        ,   [UHP_str_PlanetCoordinate]
                        ,   [UHP_Direction]
                        ,   [UHP_Speed_Decimal]
                        ,   [UHP_Coordiname_Minute]
                        ,   [UHP_Coordiname_Degree]
                        ,   [UHP_Coordiname_Second]
                        )
                        SELECT
                            @URD_ID
                        ,   @HTY_Number
                        ,   [ASI_Number]            
                        ,   [APN_Number]            
                        ,   [Longitude_Decimal] 
                        ,   [Latitude_Decimal]  
                        ,   [str_PlanetCoordinate]  
                        ,   [Direction]             
                        ,   [Speed_Decimal]         
                        ,   [Coordiname_Degree]     
                        ,   [Coordiname_Minute]     
                        ,   [Coordiname_Second]     
                        FROM
                            @PlanetResult
                    END
                ELSE
                    BEGIN
                        UPDATE uhp
                        SET uhp.[UHP_ASI_Number]            =   [ASI_Number]               
                        ,   uhp.[UHP_APN_Number]            =   [APN_Number]            
                        ,   uhp.[UHP_Longitude_Decimal]     =   [Longitude_Decimal] 
                        ,   uhp.[UHP_Latitude_Decimal]      =   [Latitude_Decimal]  
                        ,   uhp.[UHP_str_PlanetCoordinate]  =   [str_PlanetCoordinate]  
                        ,   uhp.[UHP_Direction]             =   [Direction]             
                        ,   uhp.[UHP_Speed_Decimal]         =   [Speed_Decimal]         
                        ,   uhp.[UHP_Coordiname_Minute]     =   [Coordiname_Degree]     
                        ,   uhp.[UHP_Coordiname_Degree]     =   [Coordiname_Minute]     
                        ,   uhp.[UHP_Coordiname_Second]     =   [Coordiname_Second]                        
                        FROM
                            [HOR].[tbl_HOR_UHP_UserHoroscopePlanets] uhp
                        INNER JOIN @PlanetResult    pln ON  uhp.[UHP_URD_ID] =  pln.URD_ID  --  AND uhp.[UHP_HTY_Number]    =   pln.HTY_Number
                    END
                END
            END

        IF @iMethod = 'PLANETS_CHART_v4' 
            BEGIN
                SELECT
                    uhp.[UHP_APN_Number]      ,
                    apn.APN_Name              ,
                    uhp.UHP_Longitude_Decimal ,
                    uhp.UHP_Speed_Decimal
                FROM
                    hor.tbl_HOR_UHP_UserHoroscopePlanets uhp
                INNER JOIN [HOR].[tbl_APN_PlanetNames] apn ON uhp.[UHP_APN_Number] = apn.APN_Number AND apn.APN_LNG_ID = @LNG
                WHERE
                    uhp.[UHP_URD_ID]    =    @URD_ID
                AND
                    uhp.UHP_HTY_Number      =   @HTY_Number
                ORDER BY
                    uhp.[UHP_APN_Number]

            END
        IF @iMethod = 'PLANETS_FULL' 
            BEGIN
                SELECT 
                    pla.[Date] 
                  , pla.[Time]
                  , pla.[JulianDay]             
                  , pla.[SideralTime]           
                  , pla.[Longitude_Decimal] 
                  , pla.[SignSymbol]
                  , pla.[str_PlanetCoordinate]  
                  , apn.APN_Symbol
                  , apn.APN_Name
                  , pla.[APN_Number] 
                  , asi.ASI_Symbol
                  , asi.ASI_Name
                  , pla.[ASI_Number]            
                  , pla.[Direction]             
                  , pla.[Speed_Decimal]         
                  , pla.[Coordiname_Degree]     
                  , pla.[Coordiname_Minute]     
                  , pla.[Coordiname_Second]     
                  , pla.[Latitude_Decimal]  
                  FROM @PlanetResult pla
                  INNER JOIN [HOR].[tbl_APN_PlanetNames]    apn     ON pla.[APN_Number] = apn.APN_Number    AND apn.APN_LNG_ID      =   @LNG
                  INNER JOIN [HOR].[tbl_HOR_ASI_Astro_Sign] asi     ON pla.ASI_Number   = asi.ASI_Number    AND asi.ASI_LNG_Number  =   @LNG
                  WHERE
                    pla.LNG_ID = @LNG
                  ORDER BY
                    pla.[APN_Number]
            END
            
        IF @iMethod    = 'GET_RADIX_HOUSES'
            BEGIN
                SELECT
                    uhr.UHR_House_Number         ,
                    uhr.UHR_Longitude_Decimal    ,
                    uhr.UHR_str_PlanetCoordinate ,
                    uhr.UHR_ASI_Number           ,
                    asi.ASI_Symbol               ,
                    asi.ASI_Name
                FROM
                    [HOR].[tbl_HOR_UHR_UserHoroscopeRadix] uhr
                LEFT JOIN [HOR].[tbl_HOR_ASI_Astro_Sign] asi ON asi.ASI_Number = uhr.UHR_ASI_Number AND asi.ASI_LNG_Number = @LNG
                WHERE
                    uhr.UHR_URD_ID          =   @URD_ID
                AND
                    uhr.UHR_HTY_Number      =   @HTY_Number
                ORDER BY uhr.UHR_House_Number

            END
        IF @iMethod    = 'PLANETS_SMALL'
            BEGIN
                SELECT 
                    pla.[Date] 
                  , pla.[Time]
                  , pla.[Longitude_Decimal] 
                  , pla.[str_PlanetCoordinate]  
                  , apn.APN_Symbol
                  , apn.APN_Name
                  , asi.ASI_Symbol
                  , asi.ASI_Name
                  , pla.[Direction]             
                  , pla.[Coordiname_Degree]     
                  , pla.[Coordiname_Minute]     
                  , pla.[Coordiname_Second]     
                  FROM @PlanetResult pla
                  INNER JOIN [HOR].[tbl_APN_PlanetNames]    apn     ON pla.[APN_Number] = apn.APN_Number    AND apn.APN_LNG_ID      =   @LNG
                  INNER JOIN [HOR].[tbl_HOR_ASI_Astro_Sign] asi     ON pla.ASI_Number   = asi.ASI_Number    AND asi.ASI_LNG_Number  =   @LNG
                  WHERE
                    pla.LNG_ID = @LNG
                  ORDER BY
                    pla.[APN_Number]
            END

        IF @iMethod = 'PLANETS_LIST' 
            BEGIN
                SELECT 
                    apn.APN_Symbol
                  , apn.APN_Name
                  , asi.ASI_Symbol
                  , pla.[str_PlanetCoordinate]  
                  , asi.ASI_Name
                  , pla.[Direction]             
  
                  FROM @PlanetResult pla
                  INNER JOIN [HOR].[tbl_APN_PlanetNames]    apn     ON pla.[APN_Number] = apn.APN_Number    AND apn.APN_LNG_ID      =   @LNG
                  INNER JOIN [HOR].[tbl_HOR_ASI_Astro_Sign] asi     ON pla.ASI_Number   = asi.ASI_Number    AND asi.ASI_LNG_Number  =   @LNG
                  WHERE
                    pla.LNG_ID = @LNG
                  ORDER BY
                    pla.[APN_Number]
            END

        -- ✅ NIEUW: ASC/MC (101, 102)
        IF @iMethod = 'GET_PLANET_NAMES'
            BEGIN
                SELECT
                    APN_Number ,
                    APN_Symbol ,
                    APN_Name
                FROM
                    [HOR].[tbl_APN_PlanetNames]
                WHERE
                    APN_LNG_ID = @LNG
                AND 
                    [APN_IsActive] = 1
                ORDER BY
                    APN_Number;
                RETURN;
        END
        IF @iMethod = 'GET_PLANET_RADIX_NAMES'
            BEGIN
                SELECT
                    APN_Number ,
                    APN_Symbol ,
                    APN_Name
                FROM
                    [HOR].[tbl_APN_PlanetNames]
                WHERE
                    APN_LNG_ID = @LNG
                ORDER BY
                    APN_Number;
                RETURN;
        END
        IF @iMethod = 'GET_RADIX_NAMES'
            BEGIN
                SELECT
                    APN_Number ,
                    APN_Symbol ,
                    APN_Name
                FROM
                    [HOR].[tbl_APN_PlanetNames]
                WHERE
                    APN_LNG_ID = @LNG
                AND
                    (
                        APN_Number > 100
                    )
                ORDER BY
                    APN_Number;
                RETURN;
        END

        -- ========================================================================
        -- ✅ NIEUW: GET_SAVED_PLANETS
        -- Haal opgeslagen planeet posities op uit UHP tabel
        -- ========================================================================
        IF @iMethod = 'GET_SAVED_PLANETS'
            BEGIN
                --DECLARE @URD_ID INT     =   2
                --DECLARE @LNG    INT     =   1
                SELECT
                    uhp.UHP_APN_Number           ,
                    uhp.UHP_ASI_Number           ,
                    pn.APN_Symbol                ,
                    pn.APN_Name                  ,
                    asi.ASI_Symbol               ,
                    asi.ASI_Name                 ,
                    CAST(N'' AS NVARCHAR(MAX)) AS ASI_SVG_XML ,
                    uhp.UHP_str_PlanetCoordinate ,
                    uhp.UHP_Direction            ,
                    uhp.UHP_Longitude_Decimal    ,
                    uhp.UHP_Latitude_Decimal     ,
                    -- ✅ Snelheid alleen voor Planeten (1-13) en Ascendant (101)
                    CASE 
                        WHEN uhp.UHP_APN_Number <= 25 OR uhp.UHP_APN_Number > 100
                        THEN uhp.UHP_Speed_Decimal 
                        ELSE NULL 
                    END AS UHP_Speed_Decimal,
    
                    -- Zoek het huisnummer op per object
                    (
                        SELECT TOP 1 r.UHR_House_Number
                        FROM [HOR].[tbl_HOR_UHR_UserHoroscopeRadix] r
                        WHERE r.UHR_URD_ID = uhp.UHP_URD_ID
                            AND (
                                (r.UHR_Longitude_Decimal <= uhp.UHP_Longitude_Decimal 
                                    AND uhp.UHP_Longitude_Decimal < (SELECT TOP 1 n.UHR_Longitude_Decimal 
                                                                    FROM [HOR].[tbl_HOR_UHR_UserHoroscopeRadix] n 
                                                                    WHERE n.UHR_URD_ID = r.UHR_URD_ID 
                                                                    AND n.UHR_House_Number = CASE WHEN r.UHR_House_Number = 12 THEN 1 ELSE r.UHR_House_Number + 1 END))
                            OR
                                (r.UHR_Longitude_Decimal > (SELECT TOP 1 n.UHR_Longitude_Decimal 
                                                            FROM [HOR].[tbl_HOR_UHR_UserHoroscopeRadix] n 
                                                            WHERE n.UHR_URD_ID = r.UHR_URD_ID 
                                                                AND n.UHR_House_Number = CASE WHEN r.UHR_House_Number = 12 THEN 1 ELSE r.UHR_House_Number + 1 END)
                                    AND (uhp.UHP_Longitude_Decimal >= r.UHR_Longitude_Decimal OR uhp.UHP_Longitude_Decimal < (SELECT TOP 1 n.UHR_Longitude_Decimal 
                                                                                                                        FROM [HOR].[tbl_HOR_UHR_UserHoroscopeRadix] n 
                                                                                                                        WHERE n.UHR_URD_ID = r.UHR_URD_ID 
                                                                                                                            AND n.UHR_House_Number = CASE WHEN r.UHR_House_Number = 12 THEN 1 ELSE r.UHR_House_Number + 1 END)))
                            )
                    ) AS House_Number

                FROM [HOR].[tbl_HOR_UHP_UserHoroscopePlanets] uhp
                LEFT JOIN [HOR].[tbl_APN_PlanetNames] pn           ON uhp.UHP_APN_Number = pn.APN_Number AND pn.APN_LNG_ID = @LNG
                LEFT JOIN [HOR].[tbl_HOR_ASI_Astro_Sign] asi       ON uhp.UHP_ASI_Number = asi.ASI_Number AND asi.ASI_LNG_Number = @LNG

                WHERE uhp.UHP_URD_ID        =   @URD_ID
                --AND
                --    uhp.UHP_HTY_Number      =   @HTY_Number

                ORDER BY 
                    CASE WHEN uhp.UHP_APN_Number > 100 THEN 1 ELSE 0 END, 
                    uhp.UHP_APN_Number;
        END

        IF @iMethod = 'GET_SAVED_PLANETS_ONLY'
            BEGIN
                --DECLARE @URD_ID INT     =   2
                --DECLARE @LNG    INT     =   1
                SELECT
                    uhp.UHP_APN_Number           ,
                    uhp.UHP_ASI_Number           ,
                    pn.APN_Symbol                ,
                    pn.APN_Name                  ,
                    asi.ASI_Symbol               ,
                    asi.ASI_Name                 ,
                    CAST(N'' AS NVARCHAR(MAX)) AS ASI_SVG_XML ,
                    uhp.UHP_str_PlanetCoordinate ,
                    uhp.UHP_Direction            ,
                    uhp.UHP_Longitude_Decimal    ,
                    uhp.UHP_Latitude_Decimal     ,
                    -- Zoek het huisnummer op per object
                    (
                        SELECT TOP 1 r.UHR_House_Number
                        FROM [HOR].[tbl_HOR_UHR_UserHoroscopeRadix] r
                        WHERE r.UHR_URD_ID = uhp.UHP_URD_ID
                            AND (
                                (r.UHR_Longitude_Decimal <= uhp.UHP_Longitude_Decimal 
                                    AND uhp.UHP_Longitude_Decimal < (SELECT TOP 1 n.UHR_Longitude_Decimal 
                                                                    FROM [HOR].[tbl_HOR_UHR_UserHoroscopeRadix] n 
                                                                    WHERE n.UHR_URD_ID = r.UHR_URD_ID 
                                                                    AND n.UHR_House_Number = CASE WHEN r.UHR_House_Number = 12 THEN 1 ELSE r.UHR_House_Number + 1 END))
                            OR
                                (r.UHR_Longitude_Decimal > (SELECT TOP 1 n.UHR_Longitude_Decimal 
                                                            FROM [HOR].[tbl_HOR_UHR_UserHoroscopeRadix] n 
                                                            WHERE n.UHR_URD_ID = r.UHR_URD_ID 
                                                                AND n.UHR_House_Number = CASE WHEN r.UHR_House_Number = 12 THEN 1 ELSE r.UHR_House_Number + 1 END)
                                    AND (uhp.UHP_Longitude_Decimal >= r.UHR_Longitude_Decimal OR uhp.UHP_Longitude_Decimal < (SELECT TOP 1 n.UHR_Longitude_Decimal 
                                                                                                                        FROM [HOR].[tbl_HOR_UHR_UserHoroscopeRadix] n 
                                                                                                                        WHERE n.UHR_URD_ID = r.UHR_URD_ID 
                                                                                                                            AND n.UHR_House_Number = CASE WHEN r.UHR_House_Number = 12 THEN 1 ELSE r.UHR_House_Number + 1 END)))
                            )
                    ) AS House_Number

                FROM [HOR].[tbl_HOR_UHP_UserHoroscopePlanets] uhp
                LEFT JOIN [HOR].[tbl_APN_PlanetNames] pn           ON uhp.UHP_APN_Number = pn.APN_Number AND pn.APN_LNG_ID = @LNG
                LEFT JOIN [HOR].[tbl_HOR_ASI_Astro_Sign] asi       ON uhp.UHP_ASI_Number = asi.ASI_Number AND asi.ASI_LNG_Number = @LNG

                WHERE uhp.UHP_URD_ID        =   @URD_ID
                AND
                    uhp.UHP_HTY_Number      =   @HTY_Number
                AND 
                    uhp.UHP_APN_Number      <   100

                --ORDER BY 
                --    uhp.UHP_APN_Number;
                    ORDER BY House_Number, UHP_Longitude_Decimal
        END

        
        IF @iMethod = 'GET_SAVEDPLANETSCOUNT'
            BEGIN
                SELECT
                    COUNT(*) AS PlanetCount
                FROM
                    [HOR].[tbl_HOR_UHP_UserHoroscopePlanets]
                WHERE
                    UHP_URD_ID          =    @URD_ID
                AND
                    UHP_HTY_Number      =   @HTY_Number
                RETURN;
            END

        IF @iMethod = 'DELETE_PLANETSFROMDB'
            BEGIN
                DELETE
                FROM
                    [HOR].[tbl_HOR_UHP_UserHoroscopePlanets]
                WHERE
                    UHP_URD_ID          =   @URD_ID 
                AND
                    UHP_HTY_Number      =   @HTY_Number
            END

        IF @iMethod = 'GET_SVG_PLANET_LIST'
            BEGIN
                SELECT
                    pli.[PLI_Number] ,
                    pln.PLN_Name     ,
                    pli.[PLI_SVG_XML]
                FROM
                    [MCA_HOROSCOPE_CS].[HOR].[tbl_HOR_PLI_PlanetList_v3] pli
                INNER JOIN [HOR].[tbl_HOR_PLN_PlanetNames] pln ON pli.PLI_Number = pln.PLN_Number
                WHERE
                    [PLN_LNG_Number] = @LNG
            END

        IF @iMethod = 'GET_SVG_HOUSE_LIST'
            BEGIN
                SELECT 
                    asi.ASI_Number
                ,   asi.[ASI_Name]
                ,   hli.[HLI_SVG_XML]
                  FROM [MCA_HOROSCOPE_CS].[HOR].[tbl_HOR_ASI_Astro_Sign] asi
                  INNER JOIN [HOR].[tbl_HOR_HLI_HouseList] hli ON asi.ASI_Number = hli.[HLI_Number]
                  WHERE
                    asi.[ASI_LNG_Number]    =   @LNG
            END

    END
GO
