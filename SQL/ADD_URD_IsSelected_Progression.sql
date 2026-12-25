/*
 * Project : MCA-ASTRO (MCA_HOROSCOPE_CS)
 * File    : ADD_URD_IsSelected_Progression.sql
 * Version : 01.01.030
 * Purpose : Add URD_IsSelected column to HOR.tbl_HOR_URD_UserRadixData so selected progression years
 *           are persisted in SQL Server across devices and sessions.
 */
USE [MCA_HOROSCOPE_CS];
GO

IF COL_LENGTH(N'HOR.tbl_HOR_URD_UserRadixData', N'URD_IsSelected') IS NULL
BEGIN
    ALTER TABLE [HOR].[tbl_HOR_URD_UserRadixData]
    ADD [URD_IsSelected] BIT NOT NULL CONSTRAINT [DF_HOR_URD_IsSelected] DEFAULT (0);
END
GO
