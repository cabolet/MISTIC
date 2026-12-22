using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using MCA_HOROSCOPE_CS.Services;
using MCA_Shared.Services;

namespace MCA_HOROSCOPE_CS.Pages.AI
{
    [Authorize(Roles = "Admin")]
    public class IndexModel : PageModel
    {
        private readonly LcmService _lcmService;
        private readonly string _connectionString;
        private const string LlmDataSharePath = @"\\localhost\LLM_Data";
        private static readonly HttpClient _httpClient = new() { Timeout = TimeSpan.FromSeconds(60) };

        public IndexModel(LcmService lcmService, UserRadixDataService userRadixDataService)
        {
            _lcmService = lcmService;
            _connectionString = userRadixDataService.ConnectionString;
        }

        [BindProperty(SupportsGet = true)]
        public string Step { get; set; } = "input";

        [BindProperty]
        public IFormFile? SourceFile { get; set; }

        [BindProperty]
        public string DbServer { get; set; } = @"win2022\sql25";

        [BindProperty]
        public string DbName { get; set; } = "MCA_ICHING_CS";

        [BindProperty]
        public string DbObject { get; set; } = "ICH.tbl_ICH_HXT_HexagramText";

        [BindProperty]
        public string InstructionColumn { get; set; } = "HXT_Title";

        [BindProperty]
        public string OutputColumn { get; set; } = "HXT_JudgmentText";

        [BindProperty]
        public string? DbWhereClause { get; set; } = "HXT_LNG_ID = 2";

        [BindProperty]
        public string? DbUser { get; set; }

        [BindProperty]
        public string? DbPassword { get; set; }

        [BindProperty(SupportsGet = true)]
        public int? SelectedSourceId { get; set; }

        [BindProperty]
        public string ExportFileName { get; set; } = "Export_Dataset.jsonl";

        [BindProperty]
        public string? SelectedJsonlFile { get; set; }

        [BindProperty]
        public string BaseModel { get; set; } = "Qwen/Qwen2.5-7B-Instruct";

        [BindProperty]
        public string SelectedDataset { get; set; } = string.Empty;

        [BindProperty]
        public string RunName { get; set; } = "mca_astro_iching";

        [BindProperty]
        public int Epochs { get; set; } = 3;

        [BindProperty]
        public string SelectedAdapter { get; set; } = string.Empty;

        [BindProperty]
        public string SelectedMergedModel { get; set; } = string.Empty;

        [BindProperty]
        public string OllamaTag { get; set; } = "mca-astro:latest";

        public List<string> AvailableJsonlFiles { get; set; } = new();
        public List<string> RemoteDatasets { get; set; } = new();
        public List<string> RemoteAdapters { get; set; } = new();
        public List<string> RemoteMerged { get; set; } = new();
        public string RemoteJobStatus { get; set; } = "IDLE";
        public string? RemoteJobStep { get; set; }
        public double? RemoteJobDurationSec { get; set; }
        public string RemoteLog { get; set; } = string.Empty;
        public int ProgressPercent { get; set; }
        public string ProgressText { get; set; } = string.Empty;

        public Dictionary<(int CardId, int LabelNumber), string> LcmLabels { get; set; } = new();
        public int ActiveCardId { get; set; } = 27;
        public string? StatusMessage { get; set; }
        public List<DatasetPairItem> DatasetPairs { get; set; } = new();
        public List<SourceItem> AvailableSources { get; set; } = new();
        public int TotalPairCount { get; set; }

        public class SourceItem
        {
            public int Id { get; set; }
            public string Name { get; set; } = string.Empty;
            public int Count { get; set; }
        }

        public class DatasetPairItem
        {
            public int Id { get; set; }
            public string Instruction { get; set; } = string.Empty;
            public string Input { get; set; } = string.Empty;
            public string Output { get; set; } = string.Empty;
            public bool IsApproved { get; set; }
        }

        public async Task OnGetAsync()
        {
            Step = string.IsNullOrWhiteSpace(Step) ? "input" : Step.ToLowerInvariant();
            ViewData["HeaderActive"] = "AI";
            ViewData["LeftNavPartial"] = "/Pages/FRAMESET/LEFT_NAV/LN_AI.cshtml";

            var languageId = LcmService.ResolveLanguageId(HttpContext);
            ActiveCardId = Step switch
            {
                "finetune" => 28,
                "merge"    => 29,
                "export"   => 30,
                _          => 27
            };
            LcmLabels = await _lcmService.GetLabelsForFormAsync(1, 10, languageId);

            if (Step == "input")
            {
                if (!SelectedSourceId.HasValue && (string.IsNullOrWhiteSpace(ExportFileName) || ExportFileName == "Export_Dataset.jsonl"))
                {
                    ExportFileName = SanitizeFileName($"Export_{DbName}_{DbObject}_{InstructionColumn}_{OutputColumn}.jsonl");
                }
                LoadAvailableJsonlFiles();
                if (!string.IsNullOrWhiteSpace(_connectionString))
                {
                    await LoadDatasetPreviewAsync(50);
                }
            }
            else
            {
                await LoadRemoteStatusAsync();
            }
        }

        public string GetLabel(int labelNr) => LcmService.GetLabel(LcmLabels, ActiveCardId, labelNr);

        public async Task<IActionResult> OnPostProcessFileAsync()
        {
            Step = "input";
            if (SourceFile == null || SourceFile.Length == 0)
            {
                StatusMessage = "No file selected.";
                await OnGetAsync();
                return Page();
            }
            StatusMessage = $"Uploaded: {SourceFile.FileName} ({SourceFile.Length} bytes)";
            await OnGetAsync();
            return Page();
        }

        public async Task<IActionResult> OnPostImportDatabaseAsync()
        {
            Step = "input";
            if (!IsSafeIdentifier(DbObject) || !IsSafeIdentifier(InstructionColumn) || !IsSafeIdentifier(OutputColumn))
            {
                StatusMessage = "Invalid table/view or column name.";
                await OnGetAsync();
                return Page();
            }

            try
            {
                var srcBuilder = new SqlConnectionStringBuilder(_connectionString);
                if (!string.IsNullOrWhiteSpace(DbServer)) srcBuilder.DataSource = DbServer.Trim();
                if (!string.IsNullOrWhiteSpace(DbName)) srcBuilder.InitialCatalog = DbName.Trim();
                if (!string.IsNullOrWhiteSpace(DbUser))
                {
                    srcBuilder.IntegratedSecurity = false;
                    srcBuilder.UserID = DbUser.Trim();
                    srcBuilder.Password = DbPassword ?? string.Empty;
                }

                var whereSql = string.IsNullOrWhiteSpace(DbWhereClause) ? string.Empty : $" WHERE {DbWhereClause}";
                var selectSql = $"SELECT CAST({InstructionColumn} AS NVARCHAR(MAX)), CAST({OutputColumn} AS NVARCHAR(MAX)) FROM {DbObject}{whereSql}";

                var imported = new List<(string Instruction, string Output)>();
                var skipped = 0;
                using (var srcConn = new SqlConnection(srcBuilder.ConnectionString))
                {
                    await srcConn.OpenAsync();
                    using var cmd = new SqlCommand(selectSql, srcConn);
                    using var reader = await cmd.ExecuteReaderAsync();
                    while (await reader.ReadAsync())
                    {
                        var instr = reader.IsDBNull(0) ? string.Empty : CleanHtml(reader.GetString(0));
                        var outp = reader.IsDBNull(1) ? string.Empty : CleanHtml(reader.GetString(1));
                        if (!string.IsNullOrWhiteSpace(instr) && !string.IsNullOrWhiteSpace(outp))
                        {
                            imported.Add((instr, outp));
                        }
                        else
                        {
                            skipped++;
                        }
                    }
                }

                if (imported.Count > 0)
                {
                    using var dstConn = new SqlConnection(_connectionString);
                    await dstConn.OpenAsync();

                    var srcName = $"{DbName}.{DbObject}";
                    using var srcCmd = new SqlCommand(@"
                        INSERT INTO [HOR].[tbl_HOR_LLM_SRC_Sources] (SRC_Name, SRC_Type, SRC_FilePath, SRC_Status, SRC_ChunkCount, SRC_ProcessedAt)
                        OUTPUT INSERTED.SRC_ID
                        VALUES (@Name, N'SQL', @Path, N'PROCESSED', @Count, GETDATE());", dstConn);
                    srcCmd.Parameters.AddWithValue("@Name", srcName);
                    srcCmd.Parameters.AddWithValue("@Path", $"{DbServer} | {DbName} | {DbObject}");
                    srcCmd.Parameters.AddWithValue("@Count", imported.Count);
                    var sourceId = Convert.ToInt32(await srcCmd.ExecuteScalarAsync());

                    foreach (var row in imported)
                    {
                        using var insCmd = new SqlCommand(@"
                            INSERT INTO [HOR].[tbl_HOR_LLM_DSP_DatasetPairs] (DSP_SRC_ID, DSP_Instruction, DSP_Input, DSP_Output, DSP_IsApproved)
                            VALUES (@SrcId, @Instr, @Input, @Output, 0);", dstConn);
                        insCmd.Parameters.AddWithValue("@SrcId", sourceId);
                        insCmd.Parameters.AddWithValue("@Instr", row.Instruction);
                        insCmd.Parameters.AddWithValue("@Input", $"Bron: {srcName}");
                        insCmd.Parameters.AddWithValue("@Output", row.Output);
                        await insCmd.ExecuteNonQueryAsync();
                    }
                }

                ExportFileName = SanitizeFileName($"Export_{DbName}_{DbObject}_{InstructionColumn}_{OutputColumn}.jsonl");
                StatusMessage = $"Imported {imported.Count} pairs from {DbServer} / {DbName} / {DbObject}" +
                    (skipped > 0 ? $" ({skipped} skipped: empty column)." : ".");
            }
            catch (Exception ex)
            {
                StatusMessage = $"Database import error: {ex.Message}";
            }

            await OnGetAsync();
            return Page();
        }

        public async Task<IActionResult> OnPostExportJsonlAsync()
        {
            Step = "input";
            var pairs = await FetchDatasetPairsAsync(null);
            var sb = new StringBuilder();
            foreach (var p in pairs)
            {
                var line = JsonSerializer.Serialize(new
                {
                    instruction = p.Instruction,
                    input = p.Input,
                    output = p.Output
                });
                sb.AppendLine(line);
            }
            var fileName = SanitizeFileName(string.IsNullOrWhiteSpace(ExportFileName)
                ? $"Export_{DbName}_{DbObject}_{InstructionColumn}_{OutputColumn}.jsonl"
                : ExportFileName);
            if (!fileName.EndsWith(".jsonl", StringComparison.OrdinalIgnoreCase))
            {
                fileName += ".jsonl";
            }
            if (!Directory.Exists(LlmDataSharePath))
            {
                StatusMessage = $@"Share '{LlmDataSharePath}' bestaat niet of is niet bereikbaar. Maak deze folder/share eerst aan.";
                await OnGetAsync();
                return Page();
            }

            var utf8Bom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true);
            var bytes = utf8Bom.GetBytes(sb.ToString());
            var targetPath = Path.Combine(LlmDataSharePath, fileName);
            await System.IO.File.WriteAllBytesAsync(targetPath, bytes);
            return File(bytes, "application/x-ndjson", fileName);
        }

        public async Task<IActionResult> OnPostSendToLlmAsync()
        {
            Step = "input";
            if (!Directory.Exists(LlmDataSharePath))
            {
                StatusMessage = $@"Share '{LlmDataSharePath}' bestaat niet of is niet bereikbaar. Maak deze folder/share eerst aan.";
                await OnGetAsync();
                return Page();
            }

            if (string.IsNullOrWhiteSpace(SelectedJsonlFile))
            {
                StatusMessage = $@"Selecteer eerst een .jsonl bestand uit {LlmDataSharePath}.";
                await OnGetAsync();
                return Page();
            }

            try
            {
                var safeName = Path.GetFileName(SelectedJsonlFile);
                var fullPath = Path.Combine(LlmDataSharePath, safeName);
                if (!System.IO.File.Exists(fullPath))
                {
                    StatusMessage = $"Bestand niet gevonden: {fullPath}";
                    await OnGetAsync();
                    return Page();
                }

                var content = await System.IO.File.ReadAllTextAsync(fullPath, Encoding.UTF8);
                var payload = JsonSerializer.Serialize(new { filename = safeName, content });
                var httpContent = new StringContent(payload, Encoding.UTF8, "application/json");
                var resp = await _httpClient.PostAsync("http://192.168.4.40:7861/upload-dataset", httpContent);
                var respText = await resp.Content.ReadAsStringAsync();

                StatusMessage = resp.IsSuccessStatusCode
                    ? $"Verzonden naar llm_astrology (192.168.4.40): {safeName} -> {respText}"
                    : $"Fout bij verzenden naar llm_astrology ({resp.StatusCode}): {respText}";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Fout bij verzenden naar llm_astrology: {ex.Message}";
            }

            await OnGetAsync();
            return Page();
        }

        private void LoadAvailableJsonlFiles()
        {
            if (!Directory.Exists(LlmDataSharePath))
            {
                if (string.IsNullOrEmpty(StatusMessage))
                {
                    StatusMessage = $@"Share '{LlmDataSharePath}' bestaat niet of is niet bereikbaar. Maak deze folder/share eerst aan.";
                }
                return;
            }

            AvailableJsonlFiles = Directory.GetFiles(LlmDataSharePath, "*.jsonl")
                .Select(p => new FileInfo(p))
                .OrderByDescending(f => f.LastWriteTimeUtc)
                .Select(f => f.Name)
                .ToList();

            if (string.IsNullOrWhiteSpace(SelectedJsonlFile) && AvailableJsonlFiles.Contains(ExportFileName, StringComparer.OrdinalIgnoreCase))
            {
                SelectedJsonlFile = ExportFileName;
            }
        }

        public async Task<IActionResult> OnPostStartFineTuneAsync()
        {
            Step = "finetune";
            await PostBridgeAsync("/finetune", new
            {
                base_model = BaseModel,
                dataset = Path.GetFileNameWithoutExtension(SelectedDataset),
                run_name = RunName,
                epochs = Epochs
            });
            await OnGetAsync();
            return Page();
        }

        public async Task<IActionResult> OnPostStartMergeAsync()
        {
            Step = "merge";
            await PostBridgeAsync("/merge", new
            {
                base_model = BaseModel,
                adapter = SelectedAdapter
            });
            await OnGetAsync();
            return Page();
        }

        public async Task<IActionResult> OnPostExportOllamaAsync()
        {
            Step = "export";
            await PostBridgeAsync("/export-ollama", new
            {
                merged_model = SelectedMergedModel,
                ollama_tag = OllamaTag
            });
            await OnGetAsync();
            return Page();
        }

        private async Task PostBridgeAsync(string endpoint, object body)
        {
            try
            {
                var payload = JsonSerializer.Serialize(body);
                var resp = await _httpClient.PostAsync(
                    $"http://192.168.4.40:7861{endpoint}",
                    new StringContent(payload, Encoding.UTF8, "application/json"));
                var text = await resp.Content.ReadAsStringAsync();
                StatusMessage = resp.IsSuccessStatusCode
                    ? $"Gestart ({endpoint}): {text}"
                    : $"Fout ({resp.StatusCode}): {text}";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Bridge fout: {ex.Message}";
            }
        }

        private async Task LoadRemoteStatusAsync()
        {
            try
            {
                var json = await _httpClient.GetStringAsync("http://192.168.4.40:7861/status");
                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;
                if (root.TryGetProperty("job", out var job))
                {
                    RemoteJobStatus = job.GetProperty("status").GetString() ?? "IDLE";
                    RemoteJobStep = job.TryGetProperty("step", out var s) ? s.GetString() : null;
                    if (job.TryGetProperty("duration_sec", out var d) && d.ValueKind == JsonValueKind.Number)
                        RemoteJobDurationSec = d.GetDouble();
                }
                if (root.TryGetProperty("datasets", out var ds))
                    RemoteDatasets = ds.EnumerateArray().Select(x => x.GetString() ?? "").Where(x => x != "").ToList();
                if (root.TryGetProperty("adapters", out var ad))
                    RemoteAdapters = ad.EnumerateArray().Select(x => x.GetString() ?? "").Where(x => x != "").ToList();
                if (root.TryGetProperty("merged", out var mg))
                    RemoteMerged = mg.EnumerateArray().Select(x => x.GetString() ?? "").Where(x => x != "").ToList();
                if (root.TryGetProperty("log", out var lg))
                {
                    RemoteLog = (lg.GetString() ?? string.Empty).Replace("\0", string.Empty);
                    var matches = Regex.Matches(RemoteLog, @"(\d{1,3})%\|[^\|\n]*\|\s*([^\r\n\[]+)");
                    if (matches.Count > 0)
                    {
                        var last = matches[^1];
                        if (int.TryParse(last.Groups[1].Value, out var pct))
                        {
                            ProgressPercent = Math.Clamp(pct, 0, 100);
                            ProgressText = $"{ProgressPercent}% ({last.Groups[2].Value.Trim()})";
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                StatusMessage ??= $"Kan status niet ophalen van 192.168.4.40:7861 ({ex.Message})";
            }
        }

        private async Task LoadDatasetPreviewAsync(int top)
        {
            try
            {
                AvailableSources.Clear();
                using var conn = new SqlConnection(_connectionString);
                await conn.OpenAsync();

                using (var srcCmd = new SqlCommand(@"
                    SELECT s.SRC_ID, s.SRC_Name, COUNT(d.DSP_ID) AS PairCount
                    FROM [HOR].[tbl_HOR_LLM_SRC_Sources] s
                    LEFT JOIN [HOR].[tbl_HOR_LLM_DSP_DatasetPairs] d ON d.DSP_SRC_ID = s.SRC_ID
                    GROUP BY s.SRC_ID, s.SRC_Name
                    ORDER BY s.SRC_ID DESC", conn))
                using (var r = await srcCmd.ExecuteReaderAsync())
                {
                    while (await r.ReadAsync())
                    {
                        AvailableSources.Add(new SourceItem
                        {
                            Id = r.GetInt32(0),
                            Name = r.GetString(1),
                            Count = r.GetInt32(2)
                        });
                    }
                }

                if (SelectedSourceId.HasValue)
                {
                    var chosenSrc = AvailableSources.FirstOrDefault(s => s.Id == SelectedSourceId.Value);
                    if (chosenSrc != null)
                    {
                        ExportFileName = SanitizeFileName($"Export_{chosenSrc.Name}.jsonl");
                    }
                }

                DatasetPairs = await FetchDatasetPairsAsync(top);
                using var cmd = new SqlCommand(@"
                    SELECT COUNT(*)
                    FROM [HOR].[tbl_HOR_LLM_DSP_DatasetPairs]
                    WHERE (@SourceId IS NULL OR DSP_SRC_ID = @SourceId)", conn);
                cmd.Parameters.AddWithValue("@SourceId", SelectedSourceId.HasValue ? SelectedSourceId.Value : DBNull.Value);
                TotalPairCount = Convert.ToInt32(await cmd.ExecuteScalarAsync());
            }
            catch (Exception ex)
            {
                StatusMessage = $"Dataset load error: {ex.Message}";
            }
        }

        private async Task<List<DatasetPairItem>> FetchDatasetPairsAsync(int? top)
        {
            var list = new List<DatasetPairItem>();
            if (string.IsNullOrWhiteSpace(_connectionString)) return list;

            var topClause = top.HasValue ? $"TOP ({top.Value})" : string.Empty;
            var sql = $@"
                SELECT {topClause} DSP_ID, DSP_Instruction, ISNULL(DSP_Input, N''), DSP_Output, DSP_IsApproved
                FROM [HOR].[tbl_HOR_LLM_DSP_DatasetPairs]
                WHERE (@SourceId IS NULL OR DSP_SRC_ID = @SourceId)
                ORDER BY DSP_ID DESC";

            using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync();
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@SourceId", SelectedSourceId.HasValue ? SelectedSourceId.Value : DBNull.Value);
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                list.Add(new DatasetPairItem
                {
                    Id = reader.GetInt32(0),
                    Instruction = CleanHtml(reader.GetString(1)),
                    Input = CleanHtml(reader.GetString(2)),
                    Output = CleanHtml(reader.GetString(3)),
                    IsApproved = reader.GetBoolean(4)
                });
            }
            return list;
        }

        private static string SanitizeFileName(string name)
        {
            foreach (var c in Path.GetInvalidFileNameChars())
            {
                name = name.Replace(c, '_');
            }
            return name.Trim();
        }

        private static bool IsSafeIdentifier(string? value)
        {
            return !string.IsNullOrWhiteSpace(value) && Regex.IsMatch(value.Trim(), @"^[\w\.\[\]]+$");
        }

        private static string CleanHtml(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return string.Empty;
            var withBreaks = Regex.Replace(raw, @"<(br|p|/p|div|/div|li)[^>]*>", "\n", RegexOptions.IgnoreCase);
            var noTags = Regex.Replace(withBreaks, @"<[^>]+>", string.Empty);
            var decoded = WebUtility.HtmlDecode(noTags);
            return Regex.Replace(decoded, @"\n{3,}", "\n\n").Trim();
        }
    }
}
