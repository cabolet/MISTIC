/*******************************************************************************
Project         : MCA MISTIC_HOROSCOPE_SQL
Version         : 1.0
Author          : Mike Cabolet (via Gemini AI)
Date            : 2025-01-07
Object Type     : TABLE FUNCTION
Object Name     : [HOR].[fun_HOR_FormatDecimal]
Description     : Convert decimal longitude to formatted coordinates with sign info
                  Returns complete table with all astronomical data
--------------------------------------------------------------------------------
PARAMETERS:
    @Longitude      FLOAT           -- Input: decimal longitude (e.g., 325.2280647224)
    @LNG            INT             -- Language ID (1=EN, 2=NL, etc.)
    
RETURNS:        TABLE with columns:
    - RawLongitude      FLOAT       -- Original input value
    - SignNumber        INT         -- Zodiac sign number (1-12)
    - SignName          NVARCHAR    -- Sign name in selected language
    - SignSymbol        NVARCHAR    -- Sign symbol (♈♉♊...)
    - Degrees           INT         -- Degrees within sign (0-29)
    - Minutes           INT         -- Minutes (0-59)
    - Seconds           INT         -- Seconds (0-59)
    - FormattedPosition NVARCHAR    -- Complete formatted string
--------------------------------------------------------------------------------
EXAMPLES:
    -- Get all data
    SELECT * FROM [HOR].[fun_HOR_FormatDecimal](325.2280647224, 1)
    
    -- Get only formatted string
    SELECT FormattedPosition FROM [HOR].[fun_HOR_FormatDecimal](325.2280647224, 2)
    
    -- Get sign name and degrees
    SELECT SignName, Degrees FROM [HOR].[fun_HOR_FormatDecimal](106.3001569879, 1)
--------------------------------------------------------------------------------
REVISION HISTORY:
Date        Author          Description
----------  --------------  ----------------------------------------------------
2025-01-07  Gemini AI       Initial creation
2025-01-07  Copilot         Integrated into project with documentation
*******************************************************************************/
USE [MCA_HOROSCOPE_CS]
GO

SET ANSI_NULLS ON;
GO
SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'[HOR].[fun_HOR_FormatDecimal]', N'TF') IS NOT NULL
BEGIN 
    DROP FUNCTION [HOR].[fun_HOR_FormatDecimal]
    PRINT '<<< - DROP FUNCTION [HOR].[fun_HOR_FormatDecimal] - >>>'
END
GO

CREATE FUNCTION [HOR].[fun_HOR_FormatDecimal]
(
    @Longitude  FLOAT,
    @LNG        INT         -- 1 = EN, 2 = NL, etc
)
RETURNS TABLE
AS
RETURN
(
    WITH CuspData AS
    (
        SELECT
              @Longitude AS RawLongitude
            , CAST(FLOOR(@Longitude / 30.0) AS INT) + 1 AS SignNumber
            , @Longitude - (FLOOR(@Longitude / 30.0) * 30.0) AS PositionInSign
    ),
    FormattedData AS
    (
        SELECT
              c.RawLongitude
            , c.SignNumber
            , s.ASI_Name AS SignName
            , s.ASI_Symbol AS SignSymbol

            -- Degrees (0–29)
            , CAST(FLOOR(c.PositionInSign) AS INT) AS Degrees

            -- Minutes (0–59)
            , CAST(FLOOR((c.PositionInSign - FLOOR(c.PositionInSign)) * 60.0) AS INT) AS Minutes

            -- Seconds (0–59)
            , CAST(
                FLOOR(
                    (
                        (c.PositionInSign - FLOOR(c.PositionInSign)) * 60.0
                        - FLOOR((c.PositionInSign - FLOOR(c.PositionInSign)) * 60.0)
                    ) * 60.0
                ) AS INT
              ) AS Seconds
        FROM CuspData c
        LEFT JOIN [HOR].[tbl_HOR_ASI_Astro_Sign] s 
            ON s.ASI_Number = c.SignNumber 
            AND s.ASI_LNG_Number = @LNG
    )
    SELECT
          RawLongitude
        , SignNumber
        , SignName
        , SignSymbol
        , Degrees
        , Minutes
        , Seconds
        , CONCAT(
              SignSymbol, ' ',
              FORMAT(Degrees, '0'),  N'° ',
              FORMAT(Minutes, '00'), N''' ',
              FORMAT(Seconds, '00'), N'"'
          ) AS FormattedPosition
    FROM FormattedData
)
GO

IF OBJECT_ID(N'[HOR].[fun_HOR_FormatDecimal]', N'TF') IS NOT NULL
BEGIN 
    PRINT '<<< - FUNCTION [HOR].[fun_HOR_FormatDecimal] CREATED - >>>'
END
GO

/*******************************************************************************
TEST FUNCTION:
*******************************************************************************/
-- Test with known values
SELECT * FROM [HOR].[fun_HOR_FormatDecimal](325.2280647224, 1) -- Sun in Aquarius
SELECT * FROM [HOR].[fun_HOR_FormatDecimal](106.3001569879, 2) -- Moon in Cancer (Dutch)
SELECT FormattedPosition FROM [HOR].[fun_HOR_FormatDecimal](343.3241569629, 1) -- Mercury

-- Test individual columns
SELECT RawLongitude FROM [HOR].[fun_HOR_FormatDecimal](325.2280647224, 1)
SELECT SignNumber FROM [HOR].[fun_HOR_FormatDecimal](325.2280647224, 1)
SELECT SignName FROM [HOR].[fun_HOR_FormatDecimal](325.2280647224, 1)
SELECT SignSymbol FROM [HOR].[fun_HOR_FormatDecimal](325.2280647224, 1)
SELECT Degrees FROM [HOR].[fun_HOR_FormatDecimal](325.2280647224, 1)
SELECT Minutes FROM [HOR].[fun_HOR_FormatDecimal](325.2280647224, 1)
SELECT Seconds FROM [HOR].[fun_HOR_FormatDecimal](325.2280647224, 1)
SELECT FormattedPosition FROM [HOR].[fun_HOR_FormatDecimal](325.2280647224, 1)
GO
