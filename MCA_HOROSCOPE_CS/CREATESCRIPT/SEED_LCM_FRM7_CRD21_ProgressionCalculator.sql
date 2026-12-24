USE [LCM_MISTIC]
GO

/*******************************************************************************
Project         : MCA-ASTRO (MCA_HOROSCOPE_CS)
Version         : 01.01.001
Database        : LCM_MISTIC
Author          : Mike Cabolet (via Antigravity AI)
Date            : 2026-12-23
Description     : Version 01.01.001 - Adds LCM labels 12..14 on PRJ 1 / FRM 7 /
                  CRD 21 for ProgressionCalculator (Create Progress Horoscope,
                  Birth Time, Active Radix).
*******************************************************************************/

SET NOCOUNT ON;

DECLARE @PRJ INT = 1;
DECLARE @FRM INT = 7;
DECLARE @CRD INT = 21;

DECLARE @Labels TABLE (
    LableNumber INT,
    DescTxt     NVARCHAR(200),
    En          NVARCHAR(MAX),
    Nl          NVARCHAR(MAX),
    Fr          NVARCHAR(MAX),
    De          NVARCHAR(MAX)
);

DELETE FROM [dbo].[tbl_TFL_TextFieldLables]
WHERE TFL_PRJ_ID = @PRJ
  AND TFL_FRM_ID = @FRM
  AND TFL_CRD_ID = @CRD
  AND TFL_LableNumber = 15;

INSERT INTO @Labels (LableNumber, DescTxt, En, Nl, Fr, De) VALUES
(12, N'btn_CreateProgressHoroscope', N'Create Progress Horoscope', N'Maak Progressie Horoscoop', N'Cr' + NCHAR(233) + N'er Horoscope Progress' + NCHAR(233), N'Progressionshoroskop erstellen'),
(13, N'lbl_BirthTime',               N'Birth Time',                N'Geboortetijd',              N'Heure de naissance',                                            N'Geburtszeit'),
(14, N'lbl_ActiveRadix',             N'Active Radix',              N'Actieve Radix',             N'Th' + NCHAR(232) + N'me natal actif',                           N'Aktiver Radix'),
(16, N'lbl_Gieles',                  N'Gieles',                    N'Gieles',                    N'Gieles',                                                        N'Gieles'),
(17, N'lbl_Yes',                     N'Yes',                       N'Ja',                        N'Oui',                                                           N'Ja'),
(18, N'lbl_No',                      N'No',                        N'Nee',                       N'Non',                                                           N'Nein'),
(19, N'lbl_Age',                     N'Age',                       N'Leeftijd',                  NCHAR(194) + N'ge',                                               N'Alter'),
(20, N'lbl_GmtTime',                 N'GMT',                       N'GMT',                       N'GMT',                                                           N'GMT'),
(21, N'btn_Delete',                  N'Delete',                    N'Verwijderen',               N'Supprimer',                                                     N'L' + NCHAR(246) + N'schen'),
(22, N'msg_ConfirmDelete',           N'Are you sure you want to delete this progression horoscope?',
                                     N'Weet u zeker dat u deze progressiehoroscoop wilt verwijderen?',
                                     NCHAR(202) + N'tes-vous s' + NCHAR(251) + N'r de vouloir supprimer cet horoscope progress' + NCHAR(233) + N' ?',
                                     N'Sind Sie sicher, dass Sie dieses Progressionshoroskop l' + NCHAR(246) + N'schen m' + NCHAR(246) + N'chten?');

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

SELECT TFL_PRJ_ID, TFL_FRM_ID, TFL_CRD_ID, TFL_LNG_ID, TFL_LableNumber, TFL_LableText
FROM dbo.tbl_TFL_TextFieldLables
WHERE TFL_PRJ_ID = @PRJ AND TFL_CRD_ID = @CRD AND TFL_LableNumber BETWEEN 12 AND 22
ORDER BY TFL_LableNumber, TFL_LNG_ID;
GO
