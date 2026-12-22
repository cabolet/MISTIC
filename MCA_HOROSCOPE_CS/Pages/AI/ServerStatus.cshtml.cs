using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using MCA_Shared.Services;

namespace MCA_HOROSCOPE_CS.Pages.AI
{
    [Authorize(Roles = "Admin")]
    public class ServerStatusModel : PageModel
    {
        private readonly LcmService _lcmService;
        private readonly IConfiguration _configuration;
        private static readonly HttpClient _httpClient = new() { Timeout = TimeSpan.FromSeconds(8) };
        private static readonly HttpClient _pveClient = new(new HttpClientHandler
        {
            ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
        })
        { Timeout = TimeSpan.FromSeconds(10) };

        public ServerStatusModel(LcmService lcmService, IConfiguration configuration)
        {
            _lcmService = lcmService;
            _configuration = configuration;
        }

        public Dictionary<(int CardId, int LabelNumber), string> LcmLabels { get; set; } = new();
        public string GetLabel(int labelNr) => LcmService.GetLabel(LcmLabels, 32, labelNr);

        public bool OllamaOnline { get; set; }
        public bool BridgeOnline { get; set; }
        public bool LlamaFactoryOnline { get; set; }
        public bool ProxmoxOnline { get; set; }
        public bool HasProxmoxToken { get; set; }

        public double TotalVramGb { get; set; }
        public int VramPct { get; set; }
        public string JobStatus { get; set; } = "UNKNOWN";
        public string? JobStep { get; set; }
        public List<string> ActiveVramModels { get; set; } = new();
        public List<string> OllamaModels { get; set; } = new();
        public List<string> Datasets { get; set; } = new();
        public List<string> Adapters { get; set; } = new();
        public List<string> MergedModels { get; set; } = new();
        public string? StatusMessage { get; set; }

        public bool TelemetryOnline { get; set; }
        public double? CpuTempC { get; set; }
        public double? IgpuTempC { get; set; }
        public double? GpuTempC { get; set; }
        public int? GpuFanPct { get; set; }
        public double? GpuPowerW { get; set; }
        public int? GpuUtilPct { get; set; }
        public List<double> RamTempsC { get; set; } = new();
        public List<NvmeTempItem> NvmeDrives { get; set; } = new();

        public class NvmeTempItem
        {
            public string Name { get; set; } = string.Empty;
            public double TempC { get; set; }
            public double? ControllerTempC { get; set; }
        }

        public static string TempColor(double? c) => c switch
        {
            null => "#6c757d",
            >= 80 => "#dc3545",
            >= 65 => "#fd7e14",
            _ => "#198754"
        };

        public async Task OnGetAsync()
        {
            ViewData["HeaderActive"] = "AI";
            var languageId = LcmService.ResolveLanguageId(HttpContext);
            LcmLabels = await _lcmService.GetLabelsForFormAsync(1, 10, languageId);
            HasProxmoxToken = !string.IsNullOrWhiteSpace(_configuration["Proxmox:ApiToken"]);

            await CheckOllamaAsync();
            await CheckBridgeAsync();
            await CheckLlamaFactoryAsync();
            await CheckProxmoxAsync();
            await CheckTelemetryAsync();
        }

        public async Task<IActionResult> OnPostProxmoxPowerAsync(string command)
        {
            if (command != "reboot" && command != "shutdown")
            {
                StatusMessage = "Ongeldig commando.";
                await OnGetAsync();
                return Page();
            }

            var token = _configuration["Proxmox:ApiToken"];
            if (string.IsNullOrWhiteSpace(token))
            {
                StatusMessage = "Proxmox:ApiToken ontbreekt in appsettings.json. Maak eerst een API-token aan op proxmoxmini.";
                await OnGetAsync();
                return Page();
            }

            try
            {
                var node = _configuration["Proxmox:Node"] ?? "proxmoxmini";
                var host = _configuration["Proxmox:Host"] ?? "https://192.168.4.128:8006";
                var req = new HttpRequestMessage(HttpMethod.Post, $"{host}/api2/json/nodes/{node}/status");
                req.Headers.Authorization = new AuthenticationHeaderValue("PVEAPIToken", token);
                req.Content = new FormUrlEncodedContent(new[] { new KeyValuePair<string, string>("command", command) });

                var resp = await _pveClient.SendAsync(req);
                var body = await resp.Content.ReadAsStringAsync();
                StatusMessage = resp.IsSuccessStatusCode
                    ? $"Proxmox '{command}' opdracht verzonden naar {node}."
                    : $"Proxmox fout ({resp.StatusCode}): {body}";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Proxmox verbindingsfout: {ex.Message}";
            }

            await OnGetAsync();
            return Page();
        }

        private async Task CheckOllamaAsync()
        {
            try
            {
                var tagsJson = await _httpClient.GetStringAsync("http://192.168.4.40:11434/api/tags");
                OllamaOnline = true;
                using var tagsDoc = JsonDocument.Parse(tagsJson);
                if (tagsDoc.RootElement.TryGetProperty("models", out var arr))
                {
                    foreach (var m in arr.EnumerateArray())
                    {
                        var name = m.GetProperty("name").GetString() ?? "";
                        var sizeGb = m.TryGetProperty("size", out var sz) ? Math.Round(sz.GetInt64() / 1024.0 / 1024.0 / 1024.0, 2) : 0;
                        OllamaModels.Add($"{name} ({sizeGb} GB)");
                    }
                }

                var psJson = await _httpClient.GetStringAsync("http://192.168.4.40:11434/api/ps");
                using var psDoc = JsonDocument.Parse(psJson);
                long vramBytes = 0;
                if (psDoc.RootElement.TryGetProperty("models", out var psArr))
                {
                    foreach (var m in psArr.EnumerateArray())
                    {
                        var name = m.GetProperty("name").GetString() ?? "";
                        var v = m.TryGetProperty("size_vram", out var sv) ? sv.GetInt64() : 0;
                        var ctx = m.TryGetProperty("context_length", out var cl) ? cl.GetInt32() : 0;
                        vramBytes += v;
                        ActiveVramModels.Add($"{name} — {Math.Round(v / 1024.0 / 1024.0 / 1024.0, 2)} GB VRAM (ctx {ctx})");
                    }
                }
                TotalVramGb = Math.Round(vramBytes / 1024.0 / 1024.0 / 1024.0, 2);
                VramPct = Math.Min(100, (int)Math.Round((TotalVramGb / 16.0) * 100));
            }
            catch { OllamaOnline = false; }
        }

        private async Task CheckBridgeAsync()
        {
            try
            {
                var json = await _httpClient.GetStringAsync("http://192.168.4.40:7861/status");
                BridgeOnline = true;
                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;
                if (root.TryGetProperty("job", out var job))
                {
                    JobStatus = job.GetProperty("status").GetString() ?? "IDLE";
                    JobStep = job.TryGetProperty("step", out var s) ? s.GetString() : null;
                }
                if (root.TryGetProperty("datasets", out var ds))
                    Datasets = ds.EnumerateArray().Select(x => x.GetString() ?? "").Where(x => x != "").ToList();
                if (root.TryGetProperty("adapters", out var ad))
                    Adapters = ad.EnumerateArray().Select(x => x.GetString() ?? "").Where(x => x != "").ToList();
                if (root.TryGetProperty("merged", out var mg))
                    MergedModels = mg.EnumerateArray().Select(x => x.GetString() ?? "").Where(x => x != "").ToList();
            }
            catch { BridgeOnline = false; }
        }

        private async Task CheckLlamaFactoryAsync()
        {
            try
            {
                var resp = await _httpClient.GetAsync("http://192.168.4.40:7860");
                LlamaFactoryOnline = resp.IsSuccessStatusCode;
            }
            catch { LlamaFactoryOnline = false; }
        }

        private async Task CheckProxmoxAsync()
        {
            try
            {
                var hostUrl = _configuration["Proxmox:Host"] ?? "https://192.168.4.128:8006";
                var uri = new Uri(hostUrl);
                using var tcp = new System.Net.Sockets.TcpClient();
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(4));
                await tcp.ConnectAsync(uri.Host, uri.Port, cts.Token);
                ProxmoxOnline = tcp.Connected;
            }
            catch (Exception ex)
            {
                ProxmoxOnline = false;
                StatusMessage ??= $"Proxmox check: {ex.Message}";
            }
        }

        private async Task CheckTelemetryAsync()
        {
            try
            {
                var hostUrl = _configuration["Proxmox:Host"] ?? "https://192.168.4.128:8006";
                var host = new Uri(hostUrl).Host;
                using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
                var json = await client.GetStringAsync($"http://{host}:9109/telemetry");
                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;
                TelemetryOnline = true;

                if (root.TryGetProperty("cpuTempC", out var cpu) && cpu.ValueKind == JsonValueKind.Number)
                    CpuTempC = cpu.GetDouble();
                if (root.TryGetProperty("igpuTempC", out var igpu) && igpu.ValueKind == JsonValueKind.Number)
                    IgpuTempC = igpu.GetDouble();
                if (root.TryGetProperty("ramTempsC", out var rams) && rams.ValueKind == JsonValueKind.Array)
                {
                    foreach (var r in rams.EnumerateArray())
                    {
                        if (r.ValueKind == JsonValueKind.Number) RamTempsC.Add(r.GetDouble());
                    }
                }
                if (root.TryGetProperty("nvmes", out var nvmes) && nvmes.ValueKind == JsonValueKind.Array)
                {
                    foreach (var n in nvmes.EnumerateArray())
                    {
                        NvmeDrives.Add(new NvmeTempItem
                        {
                            Name = n.TryGetProperty("name", out var nm) ? (nm.GetString() ?? "NVMe") : "NVMe",
                            TempC = n.TryGetProperty("tempC", out var tc) && tc.ValueKind == JsonValueKind.Number ? tc.GetDouble() : 0,
                            ControllerTempC = n.TryGetProperty("controllerTempC", out var cc) && cc.ValueKind == JsonValueKind.Number ? cc.GetDouble() : null
                        });
                    }
                }
                if (root.TryGetProperty("gpu", out var gpu) && gpu.ValueKind == JsonValueKind.Object)
                {
                    if (gpu.TryGetProperty("tempC", out var gt) && gt.ValueKind == JsonValueKind.Number) GpuTempC = gt.GetDouble();
                    if (gpu.TryGetProperty("fanPct", out var gf) && gf.ValueKind == JsonValueKind.Number) GpuFanPct = gf.GetInt32();
                    if (gpu.TryGetProperty("powerW", out var gp) && gp.ValueKind == JsonValueKind.Number) GpuPowerW = gp.GetDouble();
                    if (gpu.TryGetProperty("utilPct", out var gu) && gu.ValueKind == JsonValueKind.Number) GpuUtilPct = gu.GetInt32();
                }
            }
            catch
            {
                TelemetryOnline = false;
            }
        }
    }
}
