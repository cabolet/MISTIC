/*
 * Project : MCA-ASTRO (MCA_HOROSCOPE_CS)
 * File    : FIX_UQ_HOR_URD_FilterBirthRadix.sql
 * Version : 01.01.030
 * Purpose : Filter UQ_HOR_URD_User_BirthDate_Location to Birth Radixes (URD_HTY_Number = 1)
 *           so Progression Horoscopes (e.g., Year 2026 Gieles=0 vs Year 2027 Gieles=1) can share the same calculated progression date.
 */
USE [MCA_HOROSCOPE_CS];
GO
SET ANSI_NULLS ON;
GO
SET QUOTED_IDENTIFIER ON;
GO

IF EXISTS (
    SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'HOR.tbl_HOR_URD_UserRadixData')
      AND name = N'UQ_HOR_URD_User_BirthDate_Location'
)
BEGIN
    DROP INDEX [UQ_HOR_URD_User_BirthDate_Location] ON [HOR].[tbl_HOR_URD_UserRadixData];
END
GO

CREATE UNIQUE NONCLUSTERED INDEX [UQ_HOR_URD_User_BirthDate_Location]
ON [HOR].[tbl_HOR_URD_UserRadixData] ([URD_User], [URD_BirthDay], [URD_BirthCity])
WHERE ([URD_HTY_Number] = 1);
GO
