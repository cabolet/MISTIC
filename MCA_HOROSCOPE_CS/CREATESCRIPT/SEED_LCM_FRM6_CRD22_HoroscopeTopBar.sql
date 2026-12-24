USE [LCM_MISTIC]
GO

/*******************************************************************************
Project         : MCA-ASTRO (MCA_HOROSCOPE_CS)
Version         : 01.01.001
Database        : LCM_MISTIC
Author          : Mike Cabolet (via Antigravity AI)
Date            : 2026-12-23
Description     : Version 01.01.001 - Registers labels 17..23 on PRJ 1 / FRM 6 /
                  CRD 22 for the fixed Horoscope top button bar and LEFT_NAV
                  sections (Radix, Progress Year, Progress Day, Explanation).
*******************************************************************************/

SET NOCOUNT ON;

DECLARE @PRJ INT = 1;
DECLARE @FRM INT = 6;
DECLARE @CRD INT = 22;

DECLARE @Labels TABLE (
    LableNumber INT,
    DescTxt     NVARCHAR(200),
    En          NVARCHAR(MAX),
    Nl          NVARCHAR(MAX),
    Fr          NVARCHAR(MAX),
    De          NVARCHAR(MAX)
);

INSERT INTO @Labels (LableNumber, DescTxt, En, Nl, Fr, De) VALUES
(17, N'top_Radix',           N'Radix',          N'Radix',           N'Th' + NCHAR(232) + N'me natal',              N'Radix'),
(18, N'top_ProgressYear',    N'Progress Year',  N'Progressie Jaar', N'Progression Ann' + NCHAR(233) + N'e',      N'Progression Jahr'),
(19, N'top_ProgressDay',     N'Progress Day',   N'Progressie Dag',  N'Progression Jour',                       N'Progression Tag'),
(20, N'top_Explanation',     N'Explanation',    N'Verklaring',      N'Explication',                            N'Erkl' + NCHAR(228) + N'rung'),
(21, N'nav_SolarYear',       N'Solar / Year',   N'Solaar / Jaar',   N'Solaire / Ann' + NCHAR(233) + N'e',      N'Solar / Jahr'),
(22, N'nav_TransitDay',      N'Transit / Day',  N'Transits / Dag',  N'Transits / Jour',                        N'Transite / Tag'),
(23, N'nav_HoroscopeAi',     N'Horoscope AI',   N'Horoscoop AI',    N'Horoscope IA',                           N'Horoskop KI'),
(24, N'nav_Return',          N'Return',         N'Terug',           N'Retour',                                 N'Zur' + NCHAR(252) + N'ck');

;WITH Expanded AS (
    SELECT LableNumber, DescTxt, 1 AS LNG_ID, En AS Txt FROM @Labels
    UNION ALL SELECT LableNumber, DescTxt, 2, Nl FROM @Labels
    UNION ALL SELECT LableNumber, DescTxt, 3, Fr FROM @Labels
    UNION ALL SELECT LableNumber, DescTxt, 4, De FROM @Labels
)
MERGE [dbo].[tbl_TFL_TextFieldLables] AS tgt
USING Expanded AS src
   ON tgt.TFL_PRJ_ID      = @PRJ
  AND tgt.TFL_CRD_ID      = @CRD
  AND tgt.TFL_LableNumber = src.LableNumber
  AND tgt.TFL_LNG_ID      = src.LNG_ID
WHEN MATCHED THEN
    UPDATE SET
        TFL_FRM_ID           = @FRM,
        TFL_LableText        = src.Txt,
        TFL_LabelDescription = src.DescTxt,
        TFL_IsVisiable       = 1,
        TFL_IsTranslated     = 1,
        TFL_LastUpdate       = GETDATE()
WHEN NOT MATCHED THEN
    INSERT (TFL_PRJ_ID, TFL_FRM_ID, TFL_CRD_ID, TFL_LNG_ID, TFL_LableNumber,
            TFL_LableText, TFL_LabelDescription, TFL_CIT_ID, TFL_SDT_ID,
            TFL_FieldWidth, TFL_FieldMaxWidth, TFL_Requiredfield, TFL_IsVisiable,
            TFL_IsTranslated, TFL_LastUpdate)
    VALUES (@PRJ, @FRM, @CRD, src.LNG_ID, src.LableNumber,
            src.Txt, src.DescTxt, 0, 231,
            20, 100, 0, 1, 1, GETDATE());

SELECT TFL_PRJ_ID, TFL_FRM_ID, TFL_CRD_ID, TFL_LNG_ID, TFL_LableNumber, TFL_LableText, TFL_IsVisiable
FROM dbo.tbl_TFL_TextFieldLables
WHERE TFL_PRJ_ID = @PRJ AND TFL_CRD_ID = @CRD AND TFL_LableNumber BETWEEN 17 AND 24
ORDER BY TFL_LableNumber, TFL_LNG_ID;
GO
