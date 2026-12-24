USE [LCM_MISTIC]
GO

/*******************************************************************************
Project         : MCA-ASTRO (MCA_HOROSCOPE_CS)
Version         : 01.01.005
Database        : LCM_MISTIC
Author          : Mike Cabolet (via Antigravity AI)
Date            : 2026-12-24
Description     : Version 01.01.005 - Registers label 48 (Progress Chart) on
                  PRJ 1 / FRM 6 / CRD 22.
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
(48, N'btn_ProgressChart', N'Progress Chart',
                           N'Progressie Horoscoop',
                           N'Carte de Progression',
                           N'Progressions-Horoskop');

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

SELECT TFL_LableNumber, TFL_LNG_ID, TFL_LableText
FROM dbo.tbl_TFL_TextFieldLables
WHERE TFL_PRJ_ID = @PRJ AND TFL_CRD_ID = @CRD AND TFL_LableNumber = 48
ORDER BY TFL_LNG_ID;
GO
