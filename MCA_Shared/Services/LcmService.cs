using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using MCA_Shared.HELPERS;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace MCA_Shared.Services
{
    /// <summary>
    /// Central Language Content Management (LCM) service for loading labels from LCM_MISTIC.
    /// Implements strict Fail Fast behavior (no silent fallback strings).
    /// </summary>
    public class LcmService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<LcmService> _logger;

        public LcmService(IConfiguration configuration, ILogger<LcmService> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        /// <summary>
        /// Loads all labels for a specific Card (CRD_ID) and Language (LNG_ID).
        /// </summary>
        public async Task<Dictionary<int, string>> GetLabelsForCardAsync(int projectId, int formId, int cardId, int languageId)
        {
            var labels = new Dictionary<int, string>();
            var connStr = ConnectionHelper.GetConnectionString(_configuration, "LCM_MISTIC", _logger);

            await using var connection = new SqlConnection(connStr);
            await connection.OpenAsync();

            const string sql = @"
                SELECT TFL_LableNumber, TFL_LableText
                FROM dbo.tbl_TFL_TextFieldLables
                WHERE TFL_PRJ_ID = @PRJ_ID
                  AND TFL_FRM_ID = @FRM_ID
                  AND TFL_CRD_ID = @CRD_ID
                  AND TFL_LNG_ID = @LNG_ID
                  AND TFL_IsVisiable = 1
                ORDER BY TFL_LableNumber;";

            await using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@PRJ_ID", projectId);
            command.Parameters.AddWithValue("@FRM_ID", formId);
            command.Parameters.AddWithValue("@CRD_ID", cardId);
            command.Parameters.AddWithValue("@LNG_ID", languageId);

            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                int labelNr = reader.GetInt32(0);
                string text = reader.IsDBNull(1) ? string.Empty : reader.GetString(1);
                labels[labelNr] = text;
            }

            return labels;
        }

        /// <summary>
        /// Loads all labels for a Form (FRM_ID) grouped by (CRD_ID, TFL_LableNumber).
        /// </summary>
        public async Task<Dictionary<(int CardId, int LabelNumber), string>> GetLabelsForFormAsync(int projectId, int formId, int languageId)
        {
            var labels = new Dictionary<(int CardId, int LabelNumber), string>();
            var connStr = ConnectionHelper.GetConnectionString(_configuration, "LCM_MISTIC", _logger);

            await using var connection = new SqlConnection(connStr);
            await connection.OpenAsync();

            const string sql = @"
                SELECT ISNULL(TFL_CRD_ID, 0) AS CRD_ID, TFL_LableNumber, TFL_LableText
                FROM dbo.tbl_TFL_TextFieldLables
                WHERE TFL_PRJ_ID = @PRJ_ID
                  AND TFL_FRM_ID = @FRM_ID
                  AND TFL_LNG_ID = @LNG_ID
                  AND TFL_IsVisiable = 1
                ORDER BY TFL_CRD_ID, TFL_LableNumber;";

            await using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@PRJ_ID", projectId);
            command.Parameters.AddWithValue("@FRM_ID", formId);
            command.Parameters.AddWithValue("@LNG_ID", languageId);

            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                int cardId = reader.GetInt32(0);
                int labelNr = reader.GetInt32(1);
                string text = reader.IsDBNull(2) ? string.Empty : reader.GetString(2);
                labels[(cardId, labelNr)] = text;
            }

            return labels;
        }

        /// <summary>
        /// Fail Fast helper: returns explicit error marker when a label is missing or empty.
        /// </summary>
        public static string GetLabel(IReadOnlyDictionary<(int CardId, int LabelNumber), string> labels, int cardId, int labelNumber)
        {
            if (labels != null && labels.TryGetValue((cardId, labelNumber), out var text) && !string.IsNullOrWhiteSpace(text))
            {
                return text;
            }
            return $"[Label #{labelNumber} ontbreekt in LCM voor Card {cardId}]";
        }

        /// <summary>
        /// Fail Fast helper for single-card label dictionaries.
        /// </summary>
        public static string GetLabel(IReadOnlyDictionary<int, string> labels, int cardId, int labelNumber)
        {
            if (labels != null && labels.TryGetValue(labelNumber, out var text) && !string.IsNullOrWhiteSpace(text))
            {
                return text;
            }
            return $"[Label #{labelNumber} ontbreekt in LCM voor Card {cardId}]";
        }

        /// <summary>
        /// Single source of truth for resolving the active language ID from cookie 'MCA_Language'.
        /// </summary>
        public static int ResolveLanguageId(HttpContext? httpContext, int? overrideLng = null)
        {
            if (overrideLng.HasValue && overrideLng.Value > 0)
                return overrideLng.Value;

            if (httpContext?.Request?.Cookies != null
                && httpContext.Request.Cookies.TryGetValue("MCA_Language", out var cookieVal)
                && int.TryParse(cookieVal, out var parsedCookie)
                && parsedCookie > 0)
            {
                return parsedCookie;
            }

            var sessionLng = httpContext?.Session?.GetInt32("LanguageNumber");
            if (sessionLng.HasValue && sessionLng.Value > 0)
                return sessionLng.Value;

            return 1;
        }

        /// <summary>
        /// Loads help text from [dbo].[tbl_HLP_Helptext] for the requested language, falling back to English (1) if not yet translated.
        /// </summary>
        public async Task<(string Title, string Html)> GetHelpTextAsync(int projectId, int formId, int languageId, int labelId = 0)
        {
            try
            {
                var connStr = ConnectionHelper.GetConnectionString(_configuration, "LCM_MISTIC", _logger);
                await using var connection = new SqlConnection(connStr);
                await connection.OpenAsync();

                const string sql = @"
                    SELECT TOP 1 HLP_Title, HLP_Text
                    FROM [dbo].[tbl_HLP_Helptext]
                    WHERE HLP_PRJ_ID = @PrjId
                      AND HLP_FRM_ID = @FrmId
                      AND ISNULL(HLP_LAB_ID, 0) = @LabId
                      AND HLP_LNG_ID IN (@LngId, 1)
                    ORDER BY CASE WHEN HLP_LNG_ID = @LngId THEN 0 ELSE 1 END, HLP_ID DESC";

                await using var cmd = new SqlCommand(sql, connection);
                cmd.Parameters.AddWithValue("@PrjId", projectId);
                cmd.Parameters.AddWithValue("@FrmId", formId);
                cmd.Parameters.AddWithValue("@LabId", labelId);
                cmd.Parameters.AddWithValue("@LngId", languageId);

                await using var reader = await cmd.ExecuteReaderAsync();
                if (await reader.ReadAsync())
                {
                    var title = reader.IsDBNull(0) ? string.Empty : reader.GetString(0);
                    var text = reader.IsDBNull(1) ? string.Empty : reader.GetString(1);
                    return (title, text);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading LCM help text for PRJ={PrjId}, FRM={FrmId}, LNG={LngId}", projectId, formId, languageId);
            }

            return ($"[Help #{formId} missing in LCM]", $"<p>[Help text for Form {formId} is missing in tbl_HLP_Helptext]</p>");
        }
    }
}
