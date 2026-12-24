USE [LCM_MISTIC]
GO

/*******************************************************************************
Project         : MCA-ASTRO (MCA_HOROSCOPE_CS)
Version         : 01.01.005
Database        : LCM_MISTIC
Author          : Mike Cabolet (via Antigravity AI)
Date            : 2026-12-24
Description     : Version 01.01.005 - Registers labels 49..54 on PRJ 1 / FRM 6 /
                  CRD 22 for the 1-1+G / 1-1 / G filter buttons, panel resize
                  tooltip, and loading/empty messages in Chart_Wrapper.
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
(49, N'btn_FilterBoth',     N'1-1 + G',
                            N'1-1 + G',
                            N'1-1 + G',
                            N'1-1 + G'),
(50, N'btn_FilterStd',      N'1-1',
                            N'1-1',
                            N'1-1',
                            N'1-1'),
(51, N'btn_FilterGieles',   N'G',
                            N'G',
                            N'G',
                            N'G'),
(52, N'tip_ResizePanel',    N'Drag to resize width',
                            N'Sleep om breedte aan te passen',
                            N'Glisser pour redimensionner',
                            N'Ziehen zum ' + NCHAR(196) + N'ndern der Breite'),
(53, N'msg_LoadingAspects', N'Loading...',
                            N'Laden...',
                            N'Chargement...',
                            N'Laden...'),
(54, N'msg_NoProgData',     N'No progression data received.',
                            N'Geen progressiedata ontvangen.',
                            N'Aucune donn' + NCHAR(233) + N'e de progression re' + NCHAR(231) + N'ue.',
                            N'Keine Progressionsdaten erhalten.');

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
WHERE TFL_PRJ_ID = @PRJ AND TFL_CRD_ID = @CRD AND TFL_LableNumber BETWEEN 49 AND 54
ORDER BY TFL_LableNumber, TFL_LNG_ID;
GO
