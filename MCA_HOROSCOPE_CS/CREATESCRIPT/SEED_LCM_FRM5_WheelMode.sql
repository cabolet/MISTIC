-- =============================================================================
-- LCM Migration: Form 5 (Chart_Wrapper), Card 17 (ChartWrapperHeader)
-- Labels 32..34: Wheel mode toggle (Equal 30° Houses vs Zodiac 30°)
-- =============================================================================
SET NOCOUNT ON;

DECLARE @PRJ_ID INT = 1;
DECLARE @FRM_ID INT = 5;
DECLARE @CRD_ID INT = 17;

;WITH Labels AS (
    SELECT 32 AS Nr, N'btn_WheelEqual' AS Descr, 1 AS LNG_ID, N'30' + NCHAR(176) + N' Houses' AS Txt
    UNION ALL SELECT 32, N'btn_WheelEqual', 2, N'30' + NCHAR(176) + N' Huizen'
    UNION ALL SELECT 32, N'btn_WheelEqual', 3, N'Maisons 30' + NCHAR(176)
    UNION ALL SELECT 32, N'btn_WheelEqual', 4, N'30' + NCHAR(176) + N' H' + NCHAR(228) + N'user'
    UNION ALL SELECT 33, N'btn_WheelZodiac', 1, N'30' + NCHAR(176) + N' Zodiac'
    UNION ALL SELECT 33, N'btn_WheelZodiac', 2, N'30' + NCHAR(176) + N' Dierenriem'
    UNION ALL SELECT 33, N'btn_WheelZodiac', 3, N'Zodiaque 30' + NCHAR(176)
    UNION ALL SELECT 33, N'btn_WheelZodiac', 4, N'30' + NCHAR(176) + N' Tierkreis'
    UNION ALL SELECT 34, N'tip_WheelModeToggle', 1, N'Switch wheel projection (30' + NCHAR(176) + N' Houses / 30' + NCHAR(176) + N' Zodiac)'
    UNION ALL SELECT 34, N'tip_WheelModeToggle', 2, N'Wissel wielweergave (30' + NCHAR(176) + N' Huizen / 30' + NCHAR(176) + N' Dierenriem)'
    UNION ALL SELECT 34, N'tip_WheelModeToggle', 3, N'Changer la projection (Maisons 30' + NCHAR(176) + N' / Zodiaque 30' + NCHAR(176) + N')'
    UNION ALL SELECT 34, N'tip_WheelModeToggle', 4, N'Radprojektion wechseln (30' + NCHAR(176) + N' H' + NCHAR(228) + N'user / 30' + NCHAR(176) + N' Tierkreis)'
)
MERGE dbo.tbl_TFL_TextFieldLables AS tgt
USING Labels AS src
   ON tgt.TFL_PRJ_ID = @PRJ_ID
  AND tgt.TFL_FRM_ID = @FRM_ID
  AND tgt.TFL_CRD_ID = @CRD_ID
  AND tgt.TFL_LableNumber = src.Nr
  AND tgt.TFL_LNG_ID = src.LNG_ID
WHEN MATCHED THEN
    UPDATE SET
        TFL_LableText = src.Txt,
        TFL_LabelDescription = src.Descr,
        TFL_LastUpdate = GETDATE()
WHEN NOT MATCHED THEN
    INSERT (TFL_PRJ_ID, TFL_FRM_ID, TFL_CRD_ID, TFL_LNG_ID, TFL_LableNumber,
            TFL_LableText, TFL_LabelDescription, TFL_CIT_ID, TFL_SDT_ID,
            TFL_FieldWidth, TFL_FieldMaxWidth, TFL_Requiredfield, TFL_IsVisiable,
            TFL_IsTranslated, TFL_LastUpdate)
    VALUES (@PRJ_ID, @FRM_ID, @CRD_ID, src.LNG_ID, src.Nr,
            src.Txt, src.Descr, 0, 231,
            20, 100, 0, 1, 1, GETDATE());
GO
