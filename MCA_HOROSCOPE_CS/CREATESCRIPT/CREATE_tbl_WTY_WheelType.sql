-- =============================================================================
-- Table: [HOR].[tbl_WTY_WheelType]
-- Purpose: Multilingual wheel projection types (LCM standard, EN/NL/FR/DE)
--   WTY_Number = 1 : Equal 30° Houses
--   WTY_Number = 2 : Zodiac 30° (Ecliptical / Unequal Houses)
-- =============================================================================
SET NOCOUNT ON;

IF OBJECT_ID(N'[HOR].[tbl_WTY_WheelType]', N'U') IS NULL
BEGIN
    CREATE TABLE [HOR].[tbl_WTY_WheelType]
    (
        [WTY_ID]          INT            IDENTITY(1,1) NOT NULL CONSTRAINT [PK_tbl_WTY_WheelType] PRIMARY KEY,
        [WTY_Number]      INT            NOT NULL,
        [WTY_LNG_Number]  INT            NOT NULL,
        [WTY_Name]        NVARCHAR(100)  NOT NULL,
        [WTY_Description] NVARCHAR(255)  NULL,
        [WTY_IsActive]    BIT            NOT NULL CONSTRAINT [DF_WTY_IsActive] DEFAULT (1),
        [WTY_Created]     DATETIME2(7)   NOT NULL CONSTRAINT [DF_WTY_Created]  DEFAULT (GETDATE())
    );

    CREATE UNIQUE INDEX [UX_tbl_WTY_WheelType_Number_Lng]
        ON [HOR].[tbl_WTY_WheelType] ([WTY_Number], [WTY_LNG_Number]);
END
GO

;WITH SeedData AS (
    -- 1: Equal 30° Houses
    SELECT 1 AS WTY_Number, 1 AS WTY_LNG_Number,
           N'30' + NCHAR(176) + N' Houses' AS WTY_Name,
           N'Equal 30' + NCHAR(176) + N' houses wheel (signs and planets projected per house)' AS WTY_Description
    UNION ALL SELECT 1, 2,
           N'30' + NCHAR(176) + N' Huizen',
           N'Gelijke 30' + NCHAR(176) + N' huizenwiel (tekens en planeten geprojecteerd per huis)'
    UNION ALL SELECT 1, 3,
           N'Maisons 30' + NCHAR(176),
           N'Roue ' + NCHAR(224) + N' maisons ' + NCHAR(233) + N'gales de 30' + NCHAR(176)
    UNION ALL SELECT 1, 4,
           N'30' + NCHAR(176) + N' H' + NCHAR(228) + N'user',
           N'Gleiches 30' + NCHAR(176) + N'-H' + NCHAR(228) + N'userrad'

    -- 2: Zodiac 30° (Ecliptical)
    UNION ALL SELECT 2, 1,
           N'30' + NCHAR(176) + N' Zodiac',
           N'Equal 30' + NCHAR(176) + N' zodiac signs wheel with true unequal house cusps'
    UNION ALL SELECT 2, 2,
           N'30' + NCHAR(176) + N' Dierenriem',
           N'Gelijke 30' + NCHAR(176) + N' dierenriemtekens met ongelijke huisspaken'
    UNION ALL SELECT 2, 3,
           N'Zodiaque 30' + NCHAR(176),
           N'Signes du zodiaque ' + NCHAR(233) + N'gaux de 30' + NCHAR(176) + N' avec maisons in' + NCHAR(233) + N'gales'
    UNION ALL SELECT 2, 4,
           N'30' + NCHAR(176) + N' Tierkreis',
           N'Gleiche 30' + NCHAR(176) + N'-Tierkreiszeichen mit ungleichen H' + NCHAR(228) + N'usern'
)
MERGE [HOR].[tbl_WTY_WheelType] AS tgt
USING SeedData AS src
   ON tgt.[WTY_Number] = src.[WTY_Number]
  AND tgt.[WTY_LNG_Number] = src.[WTY_LNG_Number]
WHEN MATCHED THEN
    UPDATE SET
        tgt.[WTY_Name]        = src.[WTY_Name],
        tgt.[WTY_Description] = src.[WTY_Description],
        tgt.[WTY_IsActive]    = 1
WHEN NOT MATCHED THEN
    INSERT ([WTY_Number], [WTY_LNG_Number], [WTY_Name], [WTY_Description], [WTY_IsActive])
    VALUES (src.[WTY_Number], src.[WTY_LNG_Number], src.[WTY_Name], src.[WTY_Description], 1);
GO
