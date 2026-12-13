-- =============================================================================
-- LCM Migration: Form 5 (Chart_Wrapper), Card 17 (ChartWrapperHeader)
-- Label 31: lbl_InfoHouseSystem (House System / Huizensysteem)
-- =============================================================================
SET NOCOUNT ON;

DECLARE @PRJ_ID INT = 1;
DECLARE @FRM_ID INT = 5;
DECLARE @CRD_ID INT = 17;

;WITH Labels AS (
    SELECT 1 AS LNG_ID, N'House System' AS Txt
    UNION ALL SELECT 2, N'Huizensysteem'
    UNION ALL SELECT 3, N'Syst' + NCHAR(232) + N'me de maisons'
    UNION ALL SELECT 4, N'H' + NCHAR(228) + N'usersystem'
)
MERGE dbo.tbl_TFL_TextFieldLables AS tgt
USING Labels AS src
   ON tgt.TFL_PRJ_ID = @PRJ_ID
  AND tgt.TFL_FRM_ID = @FRM_ID
  AND tgt.TFL_CRD_ID = @CRD_ID
  AND tgt.TFL_LableNumber = 31
  AND tgt.TFL_LNG_ID = src.LNG_ID
WHEN MATCHED THEN
    UPDATE SET
        TFL_LableText = src.Txt,
        TFL_LabelDescription = N'lbl_InfoHouseSystem',
        TFL_LastUpdate = GETDATE()
WHEN NOT MATCHED THEN
    INSERT (TFL_PRJ_ID, TFL_FRM_ID, TFL_CRD_ID, TFL_LNG_ID, TFL_LableNumber,
            TFL_LableText, TFL_LabelDescription, TFL_CIT_ID, TFL_SDT_ID,
            TFL_FieldWidth, TFL_FieldMaxWidth, TFL_Requiredfield, TFL_IsVisiable,
            TFL_IsTranslated, TFL_LastUpdate)
    VALUES (@PRJ_ID, @FRM_ID, @CRD_ID, src.LNG_ID, 31,
            src.Txt, N'lbl_InfoHouseSystem', 0, 231,
            20, 100, 0, 1, 1, GETDATE());
GO
