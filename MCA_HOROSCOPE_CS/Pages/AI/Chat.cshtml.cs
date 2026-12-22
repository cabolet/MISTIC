using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using MCA_HOROSCOPE_CS.Models;
using MCA_HOROSCOPE_CS.Services;
using MCA_Shared.Services;

namespace MCA_HOROSCOPE_CS.Pages.AI
{
    [Authorize(Roles = "Admin")]
    public class ChatModel : PageModel
    {
        private readonly LcmService _lcmService;
        private readonly UserRadixDataService _userRadixDataService;
        private readonly HoroscopeAnalysisContextService _contextService;
        private readonly string _connectionString;
        private static readonly HttpClient _httpClient = new() { Timeout = TimeSpan.FromMinutes(10) };

        public ChatModel(
            LcmService lcmService,
            UserRadixDataService userRadixDataService,
            HoroscopeAnalysisContextService contextService)
        {
            _lcmService = lcmService;
            _userRadixDataService = userRadixDataService;
            _contextService = contextService;
            _connectionString = userRadixDataService.ConnectionString;
        }

        public class ChatListItem
        {
            public int Id { get; set; }
            public string Header { get; set; } = string.Empty;
            public string Model { get; set; } = string.Empty;
            public DateTime Date { get; set; }
        }

        public class ChatMessageItem
        {
            public string role { get; set; } = string.Empty;
            public string content { get; set; } = string.Empty;
            public double? duration_sec { get; set; }
            public double? load_sec { get; set; }
            public double? process_sec { get; set; }
        }

        public class PromptFormatItem
        {
            public int Id { get; set; }
            public string Name { get; set; } = string.Empty;
            public string SystemPrompt { get; set; } = string.Empty;
            public bool IsDefault { get; set; }
        }

        [BindProperty(SupportsGet = true)]
        public int? ChatId { get; set; }

        [BindProperty(SupportsGet = true)]
        public int? UrdId { get; set; }

        [BindProperty]
        public string SelectedModel { get; set; } = "mca-astro:latest";

        [BindProperty]
        public int SelectedFormatId { get; set; }

        [BindProperty]
        public int SelectedNumCtx { get; set; } = 8192;

        [BindProperty(SupportsGet = true)]
        public int SelectedOutputLanguageId { get; set; }

        [BindProperty]
        public string ChatHeader { get; set; } = string.Empty;

        [BindProperty]
        public string UserMessage { get; set; } = string.Empty;

        public Dictionary<(int CardId, int LabelNumber), string> LcmLabels { get; set; } = new();
        public List<ChatListItem> SavedChats { get; set; } = new();
        public List<ChatMessageItem> Messages { get; set; } = new();
        public List<string> AvailableModels { get; set; } = new();
        public List<PromptFormatItem> AvailableFormats { get; set; } = new();
        public List<UserRadixData> SavedRadixList { get; set; } = new();
        public HoroscopeFactSheet? FactSheet { get; set; }
        public string? ErrorMessage { get; set; }

        public string GetLabel(int labelNr) => LcmService.GetLabel(LcmLabels, 31, labelNr);

        public async Task OnGetAsync()
        {
            ViewData["HeaderActive"] = "AI";
            var languageId = LcmService.ResolveLanguageId(HttpContext);
            if (SelectedOutputLanguageId == 0) SelectedOutputLanguageId = languageId;
            LcmLabels = await _lcmService.GetLabelsForFormAsync(1, 10, languageId);

            await LoadAvailableModelsAsync();
            await LoadPromptFormatsAsync();
            await LoadChatListAsync();
            await LoadRadixWizardAsync(languageId);

            if (ChatId.HasValue)
            {
                await LoadChatAsync(ChatId.Value);
            }
        }

        private async Task LoadRadixWizardAsync(int languageId)
        {
            try
            {
                var userName = User.Identity?.Name ?? string.Empty;
                if (string.IsNullOrWhiteSpace(userName))
                {
                    ErrorMessage ??= "Geen ingelogde gebruiker gevonden voor Radix-lijst.";
                    return;
                }
                SavedRadixList = await _userRadixDataService.GetAllUserRadixDataAsync(userName);
                if (!SavedRadixList.Any())
                {
                    ErrorMessage ??= $"Geen opgeslagen radices gevonden voor gebruiker '{userName}'.";
                    return;
                }

                var sessionUrdId = HttpContext.Session.GetInt32("SelectedUrdId");
                var target = (UrdId.HasValue ? SavedRadixList.FirstOrDefault(r => r.URD_ID == UrdId.Value) : null)
                    ?? (sessionUrdId.HasValue ? SavedRadixList.FirstOrDefault(r => r.URD_ID == sessionUrdId.Value) : null)
                    ?? SavedRadixList.First();

                UrdId = target.URD_ID;
                HttpContext.Session.SetInt32("SelectedUrdId", target.URD_ID);
                FactSheet = await _contextService.BuildFactSheetAsync(target.URD_ID, languageId);
            }
            catch (Exception ex)
            {
                ErrorMessage ??= $"Radix load fout: {ex.Message}";
            }
        }

        public IActionResult OnPostNewChat()
        {
            return RedirectToPage("/AI/Chat");
        }

        public async Task<IActionResult> OnGetGpuStatusAsync(int? chatId)
        {
            try
            {
                var json = await _httpClient.GetStringAsync("http://192.168.4.40:11434/api/ps");
                using var doc = JsonDocument.Parse(json);
                var models = new List<object>();
                long totalVramBytes = 0;
                int contextLimit = 8192;

                if (doc.RootElement.TryGetProperty("models", out var arr))
                {
                    foreach (var m in arr.EnumerateArray())
                    {
                        var name = m.TryGetProperty("name", out var n) ? n.GetString() : "";
                        var vram = m.TryGetProperty("size_vram", out var v) ? v.GetInt64() : 0;
                        if (m.TryGetProperty("context_length", out var cl) && cl.GetInt32() > 0)
                        {
                            contextLimit = cl.GetInt32();
                        }
                        totalVramBytes += vram;
                        models.Add(new
                        {
                            name,
                            vramGb = Math.Round(vram / 1024.0 / 1024.0 / 1024.0, 2)
                        });
                    }
                }

                int estimatedTokens = 0;
                if (chatId.HasValue)
                {
                    using var conn = new SqlConnection(_connectionString);
                    await conn.OpenAsync();
                    using var cmd = new SqlCommand("SELECT CRE_ChatResult FROM [HOR].[tbl_HOR_CRE_ChatTResults] WHERE CRE_ID = @Id", conn);
                    cmd.Parameters.AddWithValue("@Id", chatId.Value);
                    var raw = await cmd.ExecuteScalarAsync() as string;
                    if (!string.IsNullOrWhiteSpace(raw))
                    {
                        var msgs = JsonSerializer.Deserialize<List<ChatMessageItem>>(raw) ?? new();
                        var totalChars = msgs.Sum(x => (x.content ?? string.Empty).Length);
                        estimatedTokens = (int)Math.Ceiling(totalChars / 3.5);
                    }
                }

                var totalVramGb = Math.Round(totalVramBytes / 1024.0 / 1024.0 / 1024.0, 2);
                var vramPct = Math.Min(100, (int)Math.Round((totalVramGb / 16.0) * 100));
                var tokenPct = contextLimit > 0 ? Math.Min(100, (int)Math.Round((estimatedTokens / (double)contextLimit) * 100)) : 0;
                return new JsonResult(new { ok = true, totalVramGb, maxVramGb = 16.0, vramPct, estimatedTokens, contextLimit, tokenPct, models });
            }
            catch (Exception ex)
            {
                return new JsonResult(new { ok = false, error = ex.Message });
            }
        }

        public async Task<IActionResult> OnPostRenameChatAsync(int id, string newHeader)
        {
            var userId = GetCurrentUserId();
            if (id > 0 && !string.IsNullOrWhiteSpace(newHeader) && !string.IsNullOrWhiteSpace(userId))
            {
                using var conn = new SqlConnection(_connectionString);
                await conn.OpenAsync();
                using var cmd = new SqlCommand(@"
                    UPDATE c
                    SET c.CRE_Header = @Header
                    FROM [HOR].[tbl_HOR_CRE_ChatTResults] c
                    INNER JOIN [HOR].[tbl_HOR_URD_UserRadixData] u ON c.CRE_URD_ID = u.URD_ID
                    WHERE c.CRE_ID = @Id AND u.URD_User = @UserId", conn);
                cmd.Parameters.AddWithValue("@Id", id);
                cmd.Parameters.AddWithValue("@UserId", userId);
                cmd.Parameters.AddWithValue("@Header", newHeader.Trim());
                await cmd.ExecuteNonQueryAsync();
            }
            return RedirectToPage("/AI/Chat", new { ChatId = id });
        }

        public async Task<IActionResult> OnPostDeleteChatAsync(int id)
        {
            var userId = GetCurrentUserId();
            if (id > 0 && !string.IsNullOrWhiteSpace(userId))
            {
                using var conn = new SqlConnection(_connectionString);
                await conn.OpenAsync();
                using var cmd = new SqlCommand(@"
                    DELETE c
                    FROM [HOR].[tbl_HOR_CRE_ChatTResults] c
                    INNER JOIN [HOR].[tbl_HOR_URD_UserRadixData] u ON c.CRE_URD_ID = u.URD_ID
                    WHERE c.CRE_ID = @Id AND u.URD_User = @UserId", conn);
                cmd.Parameters.AddWithValue("@Id", id);
                cmd.Parameters.AddWithValue("@UserId", userId);
                await cmd.ExecuteNonQueryAsync();
            }
            return RedirectToPage("/AI/Chat");
        }

        public async Task<IActionResult> OnPostSendAsync()
        {
            if (string.IsNullOrWhiteSpace(UserMessage))
            {
                await OnGetAsync();
                return Page();
            }

            var chosenModel = SelectedModel;
            var chosenHeader = ChatHeader;

            if (ChatId.HasValue)
            {
                await LoadChatAsync(ChatId.Value);
            }

            if (!string.IsNullOrWhiteSpace(chosenModel)) SelectedModel = chosenModel;
            if (!string.IsNullOrWhiteSpace(chosenHeader)) ChatHeader = chosenHeader;

            Messages.Add(new ChatMessageItem { role = "user", content = UserMessage.Trim() });

            try
            {
                var sw = System.Diagnostics.Stopwatch.StartNew();
                var languageId = SelectedOutputLanguageId > 0 ? SelectedOutputLanguageId : LcmService.ResolveLanguageId(HttpContext);
                var (langInstruction, langUserSuffix) = languageId switch
                {
                    1 => (
                        "CRITICAL OUTPUT LANGUAGE RULE: You MUST write your ENTIRE response STRICTLY in English. Even if the user prompt, astrological terms, or formatting template are written in Dutch or another language, translate and output EVERYTHING in English only. Never use Dutch or Chinese.",
                        "\n\n[Output language requirement: Respond strictly in English only.]"
                    ),
                    3 => (
                        "RÈGLE CRITIQUE DE LANGUE : Tu DOIS rédiger TOUTE ta réponse UNIQUEMENT en français correct. Même si la question ou le modèle est dans une autre langue, réponds uniquement en français. N'utilise jamais le chinois ni le néerlandais.",
                        "\n\n[Exigence de langue : Réponds uniquement en français.]"
                    ),
                    4 => (
                        "KRITISCHE AUSGABESPRACHE: Du MUSST deine GESAMTE Antwort AUSSCHLIESSLICH auf korrektem Deutsch schreiben. Auch wenn die Anfrage oder Vorlage auf Niederländisch oder Englisch ist, antworte ausschließlich auf Deutsch. Verwende niemals Chinesisch.",
                        "\n\n[Sprachvorgabe: Antworte ausschließlich auf Deutsch.]"
                    ),
                    _ => (
                        "KRITIEKE TAALREGEL: Je MOET je VOLLEDIGE antwoord UITSLUITEND in correct Nederlands schrijven. Gebruik NOOIT Chinees, Engels of andere talen. Neem genoemde aspecten letterlijk over zonder ze te veranderen.",
                        "\n\n[Taalvereiste: Antwoord uitsluitend in correct Nederlands.]"
                    )
                };
                var formatPrompt = await GetFormatSystemPromptAsync(SelectedFormatId);
                var systemContent = string.IsNullOrWhiteSpace(formatPrompt)
                    ? langInstruction
                    : $"{langInstruction}\n\n{formatPrompt}\n\n{langInstruction}";
                var apiMessages = new List<object> { new { role = "system", content = systemContent } };
                for (int i = 0; i < Messages.Count; i++)
                {
                    var m = Messages[i];
                    var content = (i == Messages.Count - 1 && m.role == "user")
                        ? (m.content ?? string.Empty) + langUserSuffix
                        : (m.content ?? string.Empty);
                    apiMessages.Add(new { m.role, content });
                }

                var totalChars = systemContent.Length + Messages.Sum(m => (m.content ?? string.Empty).Length);
                var estimatedTokens = (int)Math.Ceiling(totalChars / 3.5) + 512;
                var requestedCtx = SelectedNumCtx > 0 ? SelectedNumCtx : 8192;
                var effectiveCtx = requestedCtx;
                if (estimatedTokens > requestedCtx)
                {
                    int[] steps = { 4096, 8192, 16384, 32768 };
                    effectiveCtx = steps.FirstOrDefault(s => s >= estimatedTokens);
                    if (effectiveCtx == 0) effectiveCtx = 32768;
                    if (effectiveCtx > requestedCtx)
                    {
                        TempData["InfoMessage"] = $"Context automatisch opgeschaald van {requestedCtx} naar {effectiveCtx} tokens (geschat: ~{estimatedTokens} tokens).";
                        SelectedNumCtx = effectiveCtx;
                    }
                }

                var payload = JsonSerializer.Serialize(new
                {
                    model = SelectedModel,
                    stream = false,
                    options = new { num_ctx = effectiveCtx, num_predict = 2048, repeat_penalty = 1.1 },
                    messages = apiMessages
                });
                var resp = await _httpClient.PostAsync(
                    "http://192.168.4.40:11434/api/chat",
                    new StringContent(payload, Encoding.UTF8, "application/json"));
                var respJson = await resp.Content.ReadAsStringAsync();
                sw.Stop();

                if (!resp.IsSuccessStatusCode)
                {
                    ErrorMessage = $"Ollama fout ({resp.StatusCode}): {respJson}";
                    await OnGetAsync();
                    return Page();
                }

                using var doc = JsonDocument.Parse(respJson);
                var reply = doc.RootElement.GetProperty("message").GetProperty("content").GetString() ?? string.Empty;
                double? loadSec = doc.RootElement.TryGetProperty("load_duration", out var ld)
                    ? Math.Round(ld.GetDouble() / 1e9, 1) : null;
                var totalSec = Math.Round(sw.Elapsed.TotalSeconds, 1);
                double? processSec = loadSec.HasValue ? Math.Round(Math.Max(0, totalSec - loadSec.Value), 1) : totalSec;

                Messages.Add(new ChatMessageItem
                {
                    role = "assistant",
                    content = reply,
                    duration_sec = totalSec,
                    load_sec = loadSec,
                    process_sec = processSec
                });

                var header = string.IsNullOrWhiteSpace(ChatHeader)
                    ? (UserMessage.Length > 60 ? UserMessage.Substring(0, 60) + "..." : UserMessage)
                    : ChatHeader.Trim();

                var serialized = JsonSerializer.Serialize(Messages);
                var savedId = await SaveChatAsync(ChatId, header, SelectedModel, serialized);
                return RedirectToPage("/AI/Chat", new { ChatId = savedId, SelectedOutputLanguageId });
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Chat fout: {ex.Message}";
                await OnGetAsync();
                return Page();
            }
        }

        private async Task LoadAvailableModelsAsync()
        {
            try
            {
                var json = await _httpClient.GetStringAsync("http://192.168.4.40:11434/api/tags");
                using var doc = JsonDocument.Parse(json);
                if (doc.RootElement.TryGetProperty("models", out var models))
                {
                    AvailableModels = models.EnumerateArray()
                        .Select(m => m.GetProperty("name").GetString() ?? string.Empty)
                        .Where(n => !string.IsNullOrWhiteSpace(n)
                                 && !n.StartsWith("nomic-embed-text", StringComparison.OrdinalIgnoreCase))
                        .ToList();
                }
            }
            catch { }

            if (AvailableModels.Count == 0)
            {
                AvailableModels.Add(SelectedModel);
            }
        }

        private async Task LoadPromptFormatsAsync()
        {
            try
            {
                using var conn = new SqlConnection(_connectionString);
                await conn.OpenAsync();
                using var cmd = new SqlCommand(@"
                    SELECT PFM_ID, PFM_Name, PFM_SystemPrompt, PFM_IsDefault
                    FROM [HOR].[tbl_HOR_LLM_PFM_PromptFormats]
                    WHERE PFM_IsActive = 1
                    ORDER BY PFM_IsDefault DESC, PFM_ID ASC", conn);
                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    AvailableFormats.Add(new PromptFormatItem
                    {
                        Id = reader.GetInt32(0),
                        Name = reader.GetString(1),
                        SystemPrompt = reader.GetString(2),
                        IsDefault = reader.GetBoolean(3)
                    });
                }
                if (SelectedFormatId == 0 && AvailableFormats.Count > 0)
                {
                    SelectedFormatId = (AvailableFormats.FirstOrDefault(f => f.IsDefault) ?? AvailableFormats[0]).Id;
                }
            }
            catch { }
        }

        private async Task<string?> GetFormatSystemPromptAsync(int formatId)
        {
            if (formatId <= 0) return null;
            try
            {
                using var conn = new SqlConnection(_connectionString);
                await conn.OpenAsync();
                using var cmd = new SqlCommand("SELECT PFM_SystemPrompt FROM [HOR].[tbl_HOR_LLM_PFM_PromptFormats] WHERE PFM_ID = @Id AND PFM_IsActive = 1", conn);
                cmd.Parameters.AddWithValue("@Id", formatId);
                return await cmd.ExecuteScalarAsync() as string;
            }
            catch { return null; }
        }

        private string GetCurrentUserId() => (User.Identity?.Name ?? string.Empty).Trim();

        private async Task<int?> ResolveActiveUrdIdAsync(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId)) return null;
            var radices = await _userRadixDataService.GetAllUserRadixDataAsync(userId);
            if (!radices.Any()) return null;

            if (UrdId.HasValue && radices.Any(r => r.URD_ID == UrdId.Value))
                return UrdId.Value;

            var sessionUrdId = HttpContext.Session.GetInt32("SelectedUrdId");
            if (sessionUrdId.HasValue && radices.Any(r => r.URD_ID == sessionUrdId.Value))
                return sessionUrdId.Value;

            return radices.First().URD_ID;
        }

        private async Task LoadChatListAsync()
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrWhiteSpace(userId)) return;

            using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync();
            using var cmd = new SqlCommand(@"
                SELECT c.CRE_ID, c.CRE_Header, c.CRE_Model, c.CRE_Date
                FROM [HOR].[tbl_HOR_CRE_ChatTResults] c
                INNER JOIN [HOR].[tbl_HOR_URD_UserRadixData] u ON c.CRE_URD_ID = u.URD_ID
                WHERE u.URD_User = @UserId
                ORDER BY c.CRE_Date DESC, c.CRE_ID DESC", conn);
            cmd.Parameters.AddWithValue("@UserId", userId);
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                SavedChats.Add(new ChatListItem
                {
                    Id = reader.GetInt32(0),
                    Header = reader.GetString(1),
                    Model = reader.GetString(2),
                    Date = reader.GetDateTime(3)
                });
            }
        }

        private async Task LoadChatAsync(int id)
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrWhiteSpace(userId)) return;

            using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync();
            using var cmd = new SqlCommand(@"
                SELECT c.CRE_Header, c.CRE_Model, c.CRE_ChatResult
                FROM [HOR].[tbl_HOR_CRE_ChatTResults] c
                INNER JOIN [HOR].[tbl_HOR_URD_UserRadixData] u ON c.CRE_URD_ID = u.URD_ID
                WHERE c.CRE_ID = @Id AND u.URD_User = @UserId", conn);
            cmd.Parameters.AddWithValue("@Id", id);
            cmd.Parameters.AddWithValue("@UserId", userId);
            using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                ChatHeader = reader.GetString(0);
                SelectedModel = reader.GetString(1);
                var raw = reader.GetString(2);
                Messages = JsonSerializer.Deserialize<List<ChatMessageItem>>(raw) ?? new();
            }
        }

        private async Task<int> SaveChatAsync(int? id, string header, string model, string chatJson)
        {
            var userId = GetCurrentUserId();
            var urdId = await ResolveActiveUrdIdAsync(userId);
            using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync();
            if (id.HasValue)
            {
                using var upd = new SqlCommand(@"
                    UPDATE c
                    SET c.CRE_Header = @Header, c.CRE_Model = @Model, c.CRE_ChatResult = @Result, c.CRE_Date = GETDATE()
                    FROM [HOR].[tbl_HOR_CRE_ChatTResults] c
                    INNER JOIN [HOR].[tbl_HOR_URD_UserRadixData] u ON c.CRE_URD_ID = u.URD_ID
                    WHERE c.CRE_ID = @Id AND u.URD_User = @UserId", conn);
                upd.Parameters.AddWithValue("@Id", id.Value);
                upd.Parameters.AddWithValue("@UserId", userId);
                upd.Parameters.AddWithValue("@Header", header);
                upd.Parameters.AddWithValue("@Model", model);
                upd.Parameters.AddWithValue("@Result", chatJson);
                var affected = await upd.ExecuteNonQueryAsync();
                if (affected > 0) return id.Value;
            }

            using var ins = new SqlCommand(@"
                INSERT INTO [HOR].[tbl_HOR_CRE_ChatTResults] (CRE_URD_ID, CRE_Header, CRE_Model, CRE_ChatResult, CRE_Date)
                OUTPUT INSERTED.CRE_ID
                VALUES (@UrdId, @Header, @Model, @Result, GETDATE())", conn);
            ins.Parameters.AddWithValue("@UrdId", urdId.HasValue ? urdId.Value : DBNull.Value);
            ins.Parameters.AddWithValue("@Header", header);
            ins.Parameters.AddWithValue("@Model", model);
            ins.Parameters.AddWithValue("@Result", chatJson);
            return Convert.ToInt32(await ins.ExecuteScalarAsync());
        }
    }
}
