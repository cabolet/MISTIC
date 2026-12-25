USE [LCM_MISTIC];
GO

/*******************************************************************************
Project         : MCA-ASTRO (MCA_HOROSCOPE_CS)
Version         : 01.01.048
Database        : LCM_MISTIC
Author          : Mike Cabolet (via Antigravity AI)
Date            : 2026-12-25
Description     : Version 01.01.048 - Registers labels 35 (Birth-Progression)
                  and 36 (Progression Day) on PRJ 1 / FRM 5 / CRD 17.
*******************************************************************************/

SET NOCOUNT ON;

DECLARE @PRJ INT = 1;
DECLARE @FRM INT = 5;
DECLARE @CRD INT = 17;

DECLARE @Labels TABLE (
    LableNumber INT,
    DescTxt     NVARCHAR(200),
    En          NVARCHAR(MAX),
    Nl          NVARCHAR(MAX),
    Fr          NVARCHAR(MAX),
    De          NVARCHAR(MAX)
);

INSERT INTO @Labels (LableNumber, DescTxt, En, Nl, Fr, De)
VALUES
(35, N'Chart Type Badge - Birth-Progression', N'Birth-Progression', N'Geboorte-Progressie', N'Natal-Progression', N'Geburt-Progression'),
(36, N'Chart Type Badge - Progression Day',   N'Progression Day',   N'Progressiedag',       N'Jour de progression', N'Progressionstag');

;WITH Expanded AS (
    SELECT LableNumber, DescTxt, 1 AS LNG_ID, En AS Txt FROM @Labels
    UNION ALL
    SELECT LableNumber, DescTxt, 2 AS LNG_ID, Nl AS Txt FROM @Labels
    UNION ALL
    SELECT LableNumber, DescTxt, 3 AS LNG_ID, Fr AS Txt FROM @Labels
    UNION ALL
    SELECT LableNumber, DescTxt, 4 AS LNG_ID, De AS Txt FROM @Labels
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

SELECT TFL_LableNumber, TFL_LNG_ID, TFL_LableText
FROM dbo.tbl_TFL_TextFieldLables
WHERE TFL_PRJ_ID = @PRJ AND TFL_CRD_ID = @CRD AND TFL_LableNumber IN (35, 36)
ORDER BY TFL_LableNumber, TFL_LNG_ID;
GO
