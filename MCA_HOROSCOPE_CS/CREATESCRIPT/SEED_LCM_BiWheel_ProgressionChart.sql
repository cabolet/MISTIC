USE [LCM_MISTIC]
GO

/*******************************************************************************
Project         : MCA-ASTRO (MCA_HOROSCOPE_CS)
Version         : 01.01.001
Database        : LCM_MISTIC
Author          : Mike Cabolet (via Antigravity AI)
Date            : 2026-12-24
Description     : Version 01.01.001 - Registers LCM labels for Bi-Wheel progression
                  overlay on Chart_v5 (PRJ 1 / FRM 5001 / CRD 19, labels 5..9)
                  and interactive chart aspect toggles on ProgressionBirthPopup
                  (PRJ 1 / FRM 6 / CRD 22, labels 46..47).
*******************************************************************************/

SET NOCOUNT ON;

DECLARE @PRJ INT = 1;

DECLARE @Labels TABLE (
    FRM_ID      INT,
    CRD_ID      INT,
    LableNumber INT,
    DescTxt     NVARCHAR(200),
    En          NVARCHAR(MAX),
    Nl          NVARCHAR(MAX),
    Fr          NVARCHAR(MAX),
    De          NVARCHAR(MAX)
);

INSERT INTO @Labels (FRM_ID, CRD_ID, LableNumber, DescTxt, En, Nl, Fr, De) VALUES
-- Chart_v5 (FRM 5001 / CRD 19)
(5001, 19, 5, N'lbl_Progression',       N'Progression',
                                        N'Progressie',
                                        N'Progression',
                                        N'Progression'),
(5001, 19, 6, N'lbl_HideBirthAspects',  N'Hide birth aspects',
                                        N'Verberg geboorte-aspecten',
                                        N'Masquer aspects natals',
                                        N'Geburtsaspekte ausblenden'),
(5001, 19, 7, N'lbl_ResetProgDate',     N'Reset date',
                                        N'Herstel datum',
                                        N'R' + NCHAR(233) + N'initialiser date',
                                        N'Datum zur' + NCHAR(252) + N'cksetzen'),
(5001, 19, 8, N'lbl_ProgAspectClear',   N'Clear aspects',
                                        N'Wis aspecten',
                                        N'Effacer aspects',
                                        N'Aspekte l' + NCHAR(246) + N'schen'),
(5001, 19, 9, N'lbl_ProgSelectYear',    N'Progression Year',
                                        N'Progressiejaar',
                                        N'Ann' + NCHAR(233) + N'e de progression',
                                        N'Progressionsjahr'),

-- ProgressionBirthPopup (FRM 6 / CRD 22)
(6, 22, 46, N'btn_ClearChartAspects',   N'Clear Chart',
                                        N'Wis tekening',
                                        N'Effacer carte',
                                        N'Horoskop leeren'),
(6, 22, 47, N'tip_ToggleAspectInChart', N'Click row to show/hide aspect in chart',
                                        N'Klik op een regel om het aspect in de tekening te tonen/verbergen',
                                        N'Cliquez sur une ligne pour afficher/masquer l''aspect',
                                        N'Klicken Sie auf eine Zeile, um den Aspekt anzuzeigen/auszublenden');

;WITH Expanded AS (
    SELECT FRM_ID, CRD_ID, LableNumber, DescTxt, 1 AS LNG_ID, En AS Txt FROM @Labels
    UNION ALL SELECT FRM_ID, CRD_ID, LableNumber, DescTxt, 2, Nl FROM @Labels
    UNION ALL SELECT FRM_ID, CRD_ID, LableNumber, DescTxt, 3, Fr FROM @Labels
    UNION ALL SELECT FRM_ID, CRD_ID, LableNumber, DescTxt, 4, De FROM @Labels
)
MERGE [dbo].[tbl_TFL_TextFieldLables] AS tgt
USING Expanded AS src
   ON tgt.TFL_PRJ_ID      = @PRJ
  AND tgt.TFL_CRD_ID      = src.CRD_ID
  AND tgt.TFL_LableNumber = src.LableNumber
  AND tgt.TFL_LNG_ID      = src.LNG_ID
WHEN MATCHED THEN
    UPDATE SET
        TFL_FRM_ID           = src.FRM_ID,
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
    VALUES (@PRJ, src.FRM_ID, src.CRD_ID, src.LNG_ID, src.LableNumber,
            src.Txt, src.DescTxt, 0, 231,
            20, 100, 0, 1, 1, GETDATE());

SELECT TFL_FRM_ID, TFL_CRD_ID, TFL_LableNumber, TFL_LNG_ID, TFL_LableText
FROM dbo.tbl_TFL_TextFieldLables
WHERE TFL_PRJ_ID = @PRJ
  AND ((TFL_CRD_ID = 19 AND TFL_LableNumber BETWEEN 5 AND 9)
    OR (TFL_CRD_ID = 22 AND TFL_LableNumber BETWEEN 46 AND 47))
ORDER BY TFL_CRD_ID, TFL_LableNumber, TFL_LNG_ID;
GO
