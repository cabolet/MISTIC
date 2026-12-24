USE [LCM_MISTIC]
GO

/*******************************************************************************
Project         : MCA-ASTRO (MCA_HOROSCOPE_CS)
Version         : 01.01.001
Database        : LCM_MISTIC
Author          : Mike Cabolet (via Antigravity AI)
Date            : 2026-12-24
Description     : Version 01.01.001 - Registers labels 32..43 on PRJ 1 / FRM 6 /
                  CRD 22 for Progression Birth / Progression Year buttons and
                  the 3-category Progression Birth aspect popup.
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
(32, N'btn_ProgressionBirth', N'Progression Birth',
                                N'Progressie Geboorte',
                                N'Progression Naissance',
                                N'Progression Geburt'),
(33, N'btn_ProgressionYear',  N'Progression Year',
                                N'Progressie Jaar',
                                N'Progression Ann' + NCHAR(233) + N'e',
                                N'Progression Jahr'),
(34, N'hdr_ProgCat1Full',     N'Full Aspects This Year',
                                N'Volle aspecten dit jaar',
                                N'Aspects exacts cette ann' + NCHAR(233) + N'e',
                                N'Exakte Aspekte dieses Jahr'),
(35, N'hdr_ProgCat2Emerging', N'Emerging Aspects (3' + NCHAR(8211) + N'5 Years)',
                                N'Opkomende aspecten (3' + NCHAR(8211) + N'5 jaar)',
                                N'Aspects ' + NCHAR(233) + N'mergents (3' + NCHAR(8211) + N'5 ans)',
                                N'Aufkommende Aspekte (3' + NCHAR(8211) + N'5 Jahre)'),
(36, N'hdr_ProgCat3Slow',     N'Slow Planets (Jupiter' + NCHAR(8211) + N'Chiron ' + NCHAR(8804) + N' 1.5' + NCHAR(176) + N')',
                                N'Langzame planeten (Jupiter' + NCHAR(8211) + N'Chiron ' + NCHAR(8804) + N' 1,5' + NCHAR(176) + N')',
                                N'Plan' + NCHAR(232) + N'tes lentes (Jupiter' + NCHAR(8211) + N'Chiron ' + NCHAR(8804) + N' 1,5' + NCHAR(176) + N')',
                                N'Langsame Planeten (Jupiter' + NCHAR(8211) + N'Chiron ' + NCHAR(8804) + N' 1,5' + NCHAR(176) + N')'),
(37, N'col_ProgObject',       N'Progression',
                                N'Progressie',
                                N'Progression',
                                N'Progression'),
(38, N'col_Aspect',           N'Aspect',
                                N'Aspect',
                                N'Aspect',
                                N'Aspekt'),
(39, N'col_RadixObject',      N'Radix',
                                N'Radix',
                                N'Radix',
                                N'Radix'),
(40, N'col_ExactDate',        N'Exact Date',
                                N'Exacte datum',
                                N'Date exacte',
                                N'Exaktes Datum'),
(41, N'col_Orb',              N'Orb',
                                N'Orb',
                                N'Orbe',
                                N'Orbis'),
(42, N'msg_NoProgAspects',    N'No aspects found in this category.',
                                N'Geen aspecten gevonden in deze categorie.',
                                N'Aucun aspect trouv' + NCHAR(233) + N' dans cette cat' + NCHAR(233) + N'gorie.',
                                N'Keine Aspekte in dieser Kategorie gefunden.'),
(43, N'msg_SelectProgFirst',  N'Please select one or more progressions first via Progressions.',
                                N'Selecteer eerst ' + NCHAR(233) + NCHAR(233) + N'n of meer progressies via Progressies.',
                                N'Veuillez d''abord s' + NCHAR(233) + N'lectionner une ou plusieurs progressions.',
                                N'Bitte w' + NCHAR(228) + N'hlen Sie zuerst eine oder mehrere Progressionen aus.'),
(44, N'btn_ModeCalendarYear', N'Year (Jan 1 ' + NCHAR(8211) + ' Dec 31)',
                                N'Jaar (1 jan ' + NCHAR(8211) + ' 31 dec)',
                                N'Ann' + NCHAR(233) + N'e (1 janv. ' + NCHAR(8211) + ' 31 d' + NCHAR(233) + N'c.)',
                                N'Jahr (1. Jan. ' + NCHAR(8211) + ' 31. Dez.)'),
(45, N'btn_ModeBirthday',     N'Birthday ' + NCHAR(8211) + ' Birthday',
                                N'Verjaardag ' + NCHAR(8211) + ' Verjaardag',
                                N'Anniversaire ' + NCHAR(8211) + ' Anniversaire',
                                N'Geburtstag ' + NCHAR(8211) + ' Geburtstag');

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
WHERE TFL_PRJ_ID = @PRJ AND TFL_CRD_ID = @CRD AND TFL_LableNumber BETWEEN 32 AND 45
ORDER BY TFL_LableNumber, TFL_LNG_ID;
GO
