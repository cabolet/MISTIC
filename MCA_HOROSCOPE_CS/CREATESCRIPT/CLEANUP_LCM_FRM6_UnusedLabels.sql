USE [LCM_MISTIC]
GO

/*******************************************************************************
Project         : MCA-ASTRO (MCA_HOROSCOPE_CS)
Version         : 01.01.001
Database        : LCM_MISTIC
Author          : Mike Cabolet (via Antigravity AI)
Date            : 2026-12-23
Description     : Version 01.01.001 - Cleans up unused LCM labels on PRJ 1 /
                  FRM 6 / CRD 22 & CRD 23 and updates CRD 23 labels 9 (Houses)
                  and 10 (Planets) to their concise titles.
*******************************************************************************/

SET NOCOUNT ON;

DECLARE @PRJ INT = 1;
DECLARE @FRM INT = 6;

-- 1. Remove unused labels from CRD 22 (removed page header & Load Facts button)
DELETE FROM [dbo].[tbl_TFL_TextFieldLables]
WHERE TFL_PRJ_ID = @PRJ
  AND TFL_FRM_ID = @FRM
  AND TFL_CRD_ID = 22
  AND TFL_LableNumber IN (2, 5);

-- 2. Remove unused labels from CRD 23 (removed Gieles interpretation block,
--    key aspects header, unused saved versions header, and superseded col headers)
DELETE FROM [dbo].[tbl_TFL_TextFieldLables]
WHERE TFL_PRJ_ID = @PRJ
  AND TFL_FRM_ID = @FRM
  AND TFL_CRD_ID = 23
  AND TFL_LableNumber IN (2, 3, 4, 5, 6, 7, 8, 11, 14, 17, 18, 19);

-- 3. Update CRD 23 label 9 ('Houses' / 'Huizen') and label 10 ('Planets' / 'Planeten')
DECLARE @Updates TABLE (
    LableNumber INT,
    DescTxt     NVARCHAR(200),
    En          NVARCHAR(MAX),
    Nl          NVARCHAR(MAX),
    Fr          NVARCHAR(MAX),
    De          NVARCHAR(MAX)
);

INSERT INTO @Updates (LableNumber, DescTxt, En, Nl, Fr, De) VALUES
( 9, N'hdr_Houses',  N'Houses',  N'Huizen',   N'Maisons',                  N'H' + NCHAR(228) + N'user'),
(10, N'hdr_Planets', N'Planets', N'Planeten', N'Plan' + NCHAR(232) + N'tes', N'Planeten');

;WITH Expanded AS (
    SELECT LableNumber, DescTxt, 1 AS LNG_ID, En AS Txt FROM @Updates
    UNION ALL SELECT LableNumber, DescTxt, 2, Nl FROM @Updates
    UNION ALL SELECT LableNumber, DescTxt, 3, Fr FROM @Updates
    UNION ALL SELECT LableNumber, DescTxt, 4, De FROM @Updates
)
MERGE [dbo].[tbl_TFL_TextFieldLables] AS tgt
USING Expanded AS src
   ON tgt.TFL_PRJ_ID      = @PRJ
  AND tgt.TFL_CRD_ID      = 23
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
    VALUES (@PRJ, @FRM, 23, src.LNG_ID, src.LableNumber,
            src.Txt, src.DescTxt, 0, 231,
            20, 100, 0, 1, 1, GETDATE());

-- Verify remaining labels on CRD 22 and CRD 23 (Dutch preview)
SELECT TFL_CRD_ID, TFL_LableNumber, TFL_LabelDescription, TFL_LableText
FROM dbo.tbl_TFL_TextFieldLables
WHERE TFL_PRJ_ID = @PRJ AND TFL_FRM_ID = @FRM AND TFL_CRD_ID IN (22, 23) AND TFL_LNG_ID = 2
ORDER BY TFL_CRD_ID, TFL_LableNumber;
GO
