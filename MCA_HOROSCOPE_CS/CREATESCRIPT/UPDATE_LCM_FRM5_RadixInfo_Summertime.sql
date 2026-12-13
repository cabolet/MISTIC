-- =============================================================================
-- LCM Update: Form 5 (Chart_Wrapper), Card 17 (ChartWrapperHeader), Label 27
-- Update DST label to Summertime / Zomertijd / Heure d'été / Sommerzeit
-- =============================================================================
SET NOCOUNT ON;

UPDATE dbo.tbl_TFL_TextFieldLables
SET TFL_LableText = CASE TFL_LNG_ID
        WHEN 1 THEN N'Summertime'
        WHEN 2 THEN N'Zomertijd'
        WHEN 3 THEN N'Heure d''' + NCHAR(233) + N't' + NCHAR(233)
        WHEN 4 THEN N'Sommerzeit'
    END,
    TFL_LastUpdate = GETDATE()
WHERE TFL_PRJ_ID = 1
  AND TFL_FRM_ID = 5
  AND TFL_CRD_ID = 17
  AND TFL_LableNumber = 27
  AND TFL_LNG_ID IN (1, 2, 3, 4);
GO
