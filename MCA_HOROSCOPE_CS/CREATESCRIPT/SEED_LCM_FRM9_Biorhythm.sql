USE [LCM_MISTIC]
GO

/*******************************************************************************
Project         : MCA MISTIC
Database        : LCM_MISTIC
Author          : Mike Cabolet
Date            : 2026-12-14
Description     : Seed LCM Form 9 (Biorhythm / Pages/BIORHYTHM/Biorhythm.cshtml)
                  PRJ_ID = 1 (Horoscope), FRM_ID = 9 (Biorhythm)
                  Cards  = 24 (BiorhythmHeader), 25 (BiorhythmChartAndTable)
                  Help   = HLP_FRM_ID = 9
*******************************************************************************/

SET NOCOUNT ON;

DECLARE @PRJ INT = 1;
DECLARE @FRM INT = 9;

DECLARE @e_acute   NVARCHAR(1) = NCHAR(233); -- é
DECLARE @e_grave   NVARCHAR(1) = NCHAR(232); -- è
DECLARE @e_uml     NVARCHAR(1) = NCHAR(235); -- ë
DECLARE @a_grave   NVARCHAR(1) = NCHAR(224); -- à
DECLARE @u_uml     NVARCHAR(1) = NCHAR(252); -- ü
DECLARE @o_uml     NVARCHAR(1) = NCHAR(246); -- ö
DECLARE @deg       NVARCHAR(1) = NCHAR(176); -- °

-- 1. Register Form 9
SET IDENTITY_INSERT [dbo].[tbl_FRM_FormName] ON;
IF NOT EXISTS (SELECT 1 FROM [dbo].[tbl_FRM_FormName] WHERE FRM_ID = @FRM)
    INSERT INTO [dbo].[tbl_FRM_FormName] (FRM_ID, FRM_PRJ_ID, FRM_FormName, FRM_TableName, FRM_Path, FRM_Description, FRM_LastUpdate, FRM_toTransLate)
    VALUES (@FRM, @PRJ, N'Biorhythm', N'LCM', N'/BIORHYTHM/Biorhythm', N'Biorhythm cycles linked to saved Radix data', GETDATE(), 1);
SET IDENTITY_INSERT [dbo].[tbl_FRM_FormName] OFF;

-- 2. Register Cards (24..25)
SET IDENTITY_INSERT [dbo].[tbl_CRD_CardData] ON;
IF NOT EXISTS (SELECT 1 FROM [dbo].[tbl_CRD_CardData] WHERE CRD_ID = 24)
    INSERT INTO [dbo].[tbl_CRD_CardData] (CRD_ID, CRD_PRJ_ID, CRD_FRM_ID, CRD_CardNumber, CRD_CardName, CRD_CardDescription, CRD_IsVisible, CRD_LastUpdate)
    VALUES (24, @PRJ, @FRM, 1, N'BiorhythmHeader', N'Form 9: Title, Radix selector, target date, navigation & print controls', 1, GETDATE());

IF NOT EXISTS (SELECT 1 FROM [dbo].[tbl_CRD_CardData] WHERE CRD_ID = 25)
    INSERT INTO [dbo].[tbl_CRD_CardData] (CRD_ID, CRD_PRJ_ID, CRD_FRM_ID, CRD_CardNumber, CRD_CardName, CRD_CardDescription, CRD_IsVisible, CRD_LastUpdate)
    VALUES (25, @PRJ, @FRM, 2, N'BiorhythmChartAndTable', N'Form 9: Biorhythm cycles summary cards, SVG chart & daily overview table', 1, GETDATE());
SET IDENTITY_INSERT [dbo].[tbl_CRD_CardData] OFF;

-- 3. Labels table
DECLARE @Labels TABLE (
    CRD_ID      INT,
    LableNumber INT,
    DescTxt     NVARCHAR(200),
    EN          NVARCHAR(MAX),
    NL          NVARCHAR(MAX),
    FR          NVARCHAR(MAX),
    DE          NVARCHAR(MAX)
);

INSERT INTO @Labels (CRD_ID, LableNumber, DescTxt, EN, NL, FR, DE) VALUES
-- Card 24: Header & Controls
(24,  1, N'page_Title',       N'Biorhythm',                N'Bioritme',                N'Biorythme',                 N'Biorhythmus'),
(24,  2, N'lbl_Radix',        N'Charts',                   N'Charts',                  N'Th' + @e_grave + 'mes',     N'Horoskope'),
(24,  3, N'lbl_SelectRadix',  N'-- Select Radix --',       N'-- Selecteer Radix --',   N'-- Choisir un th' + @e_grave + 'me --', N'-- Radix w' + NCHAR(228) + N'hlen --'),
(24,  4, N'lbl_Unknown',      N'Unknown',                  N'Onbekend',                N'Inconnu',                   N'Unbekannt'),
(24,  5, N'lbl_TargetDate',   N'Target Date',              N'Doeldatum',               N'Date cible',                N'Zieldatum'),
(24,  6, N'btn_Today',        N'Today',                    N'Vandaag',                 N'Aujourd''hui',              N'Heute'),
(24,  7, N'btn_PrevPeriod',   N'-15d',                     N'-15d',                    N'-15j',                      N'-15T'),
(24,  8, N'btn_NextPeriod',   N'+15d',                     N'+15d',                    N'+15j',                      N'+15T'),
(24,  9, N'btn_Calculate',    N'Calculate',                N'Bereken',                 N'Calculer',                  N'Berechnen'),
(24, 10, N'btn_Print',        N'Print',                    N'Afdrukken',               N'Imprimer',                  N'Drucken'),
(24, 11, N'err_NoRadixTitle', N'No Radix Found',           N'Geen Radix Gevonden',     N'Aucun th' + @e_grave + 'me trouv' + @e_acute, N'Kein Radix gefunden'),
(24, 12, N'err_NoRadixMsg',   N'Create or select a radix first:', N'Maak eerst een radix aan of selecteer er een:', N'Cr' + @e_acute + 'ez ou s' + @e_acute + 'lectionnez d''abord un th' + @e_grave + 'me :', N'Erstellen oder w' + NCHAR(228) + N'hlen Sie zuerst ein Radix:'),
(24, 13, N'lnk_GoCalculate',  N'Calculate Radix',          N'Radix Berekenen',         N'Calculer Radix',            N'Radix berechnen'),
(24, 14, N'lbl_DaysWindow',   N'Days',                     N'Dagen',                   N'Jours',                     N'Tage'),

-- Card 25: Cycles, Chart & Table
(25,  1, N'hdr_ChartTitle',   N'Biorhythm Cycles (31-Day Window)', N'Bioritmecycli (31-dagen venster)', N'Cycles biorythmiques (fen' + NCHAR(234) + N'tre de 31 jours)', N'Biorhythmus-Zyklen (31-Tage-Fenster)'),
(25,  2, N'cyc_Physical',     N'Physical (23d)',           N'Fysiek (23d)',            N'Physique (23j)',            N'Physisch (23T)'),
(25,  3, N'cyc_Emotional',    N'Emotional (28d)',          N'Emotioneel (28d)',        N'Emotionnel (28j)',          N'Emotional (28T)'),
(25,  4, N'cyc_Intellectual', N'Intellectual (33d)',       N'Intellectueel (33d)',     N'Intellectuel (33j)',        N'Intellektuell (33T)'),
(25,  5, N'cyc_Intuitive',    N'Intuitive (38d)',          N'Intu' + @e_uml + 'tief (38d)', N'Intuitif (38j)',       N'Intuitiv (38T)'),
(25,  6, N'lbl_DaysLived',    N'Days Lived',               N'Dagen geleefd',           N'Jours v' + @e_acute + 'cus', N'Gelebte Tage'),
(25,  7, N'lbl_BirthDate',    N'Birth Date',               N'Geboortedatum',           N'Date de naissance',         N'Geburtsdatum'),
(25,  8, N'st_Rising',        N'Rising',                   N'Stijgend',                N'Ascendant',                 N'Steigend'),
(25,  9, N'st_Falling',       N'Falling',                  N'Dalend',                  N'Descendant',                N'Fallend'),
(25, 10, N'st_Critical',      N'Critical Day',             N'Kritieke dag',            N'Jour critique',             N'Kritischer Tag'),
(25, 11, N'st_High',          N'High Phase',               N'Hoge fase',               N'Phase haute',               N'Hochphase'),
(25, 12, N'st_Low',           N'Low Phase',                N'Lage fase',               N'Phase basse',               N'Tiefphase'),
(25, 13, N'hdr_DailyTable',   N'Daily Biorhythm Overview', N'Dagelijks Bioritme-overzicht', N'Aper' + NCHAR(231) + N'u quotidien du biorythme', N'T' + NCHAR(228) + N'gliche Biorhythmus-' + NCHAR(220) + N'bersicht'),
(25, 14, N'col_Date',         N'Date',                     N'Datum',                   N'Date',                      N'Datum'),
(25, 15, N'col_Status',       N'Status / Notes',           N'Status / Opmerking',      N'Statut / Remarques',        N'Status / Hinweis'),
(25, 16, N'lbl_Crossing',     N'Crossing',                 N'Kruising',                N'Croisement',                N'Kreuzung'),
(25, 17, N'lbl_DefaultNoon',  N'12:00 (no birth time)',    N'12:00 (geen geboortetijd)', N'12:00 (sans heure)',      N'12:00 (ohne Geburtszeit)');

;WITH Expanded AS (
    SELECT CRD_ID, LableNumber, DescTxt, 1 AS LNG_ID, EN AS Txt FROM @Labels
    UNION ALL SELECT CRD_ID, LableNumber, DescTxt, 2, NL FROM @Labels
    UNION ALL SELECT CRD_ID, LableNumber, DescTxt, 3, FR FROM @Labels
    UNION ALL SELECT CRD_ID, LableNumber, DescTxt, 4, DE FROM @Labels
)
MERGE [dbo].[tbl_TFL_TextFieldLables] AS tgt
USING Expanded AS src
   ON tgt.TFL_PRJ_ID = @PRJ
  AND tgt.TFL_FRM_ID = @FRM
  AND tgt.TFL_CRD_ID = src.CRD_ID
  AND tgt.TFL_LableNumber = src.LableNumber
  AND tgt.TFL_LNG_ID = src.LNG_ID
WHEN MATCHED THEN
    UPDATE SET
        TFL_LableText        = src.Txt,
        TFL_LabelDescription = src.DescTxt,
        TFL_LastUpdate       = GETDATE()
WHEN NOT MATCHED THEN
    INSERT (TFL_PRJ_ID, TFL_FRM_ID, TFL_CRD_ID, TFL_LNG_ID, TFL_LableNumber,
            TFL_LableText, TFL_LabelDescription, TFL_CIT_ID, TFL_SDT_ID,
            TFL_FieldWidth, TFL_FieldMaxWidth, TFL_Requiredfield, TFL_IsVisiable,
            TFL_IsTranslated, TFL_LastUpdate)
    VALUES (@PRJ, @FRM, src.CRD_ID, src.LNG_ID, src.LableNumber,
            src.Txt, src.DescTxt, 0, 231,
            20, 100, 0, 1, 1, GETDATE());

-- 4. Help text for Form 9
IF NOT EXISTS (SELECT 1 FROM [dbo].[tbl_HLP_Helptext] WHERE HLP_PRJ_ID = @PRJ AND HLP_FRM_ID = @FRM AND HLP_LNG_ID = 1)
    INSERT INTO [dbo].[tbl_HLP_Helptext] (HLP_PRJ_ID, HLP_LNG_ID, HLP_FRM_ID, HLP_LAB_ID, HLP_Title, HLP_Text, HLP_LastUpdate)
    VALUES (
        @PRJ, 1, @FRM, 0,
        N'Biorhythm Help',
        N'<h6>Biorhythm Cycles &amp; Radix Link</h6><p>This page calculates biorhythm curves directly from the birth date (and time) of the selected Radix chart.</p><ul><li><b>Physical (23 days):</b> Energy, stamina, physical coordination.</li><li><b>Emotional (28 days):</b> Mood, sensitivity, creativity, relationships.</li><li><b>Intellectual (33 days):</b> Focus, analytical thinking, memory.</li><li><b>Intuitive (38 days):</b> Subconscious awareness and inner perception.</li></ul><p><b>Critical Days:</b> Days where a curve crosses the 0% baseline mark transitional moments worth noting alongside progressive astrological aspects.</p>',
        GETDATE()
    );
GO
