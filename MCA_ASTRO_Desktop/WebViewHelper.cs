using System.Drawing;
using System.Text.Json;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace MCA_ASTRO_Desktop;

internal sealed class AppConfig
{
    public string PrimaryUrl { get; set; } = "https://localhost:59850";
    public string FallbackUrl { get; set; } = "https://mca-astro.cabolet.net";
    public bool AutoFallbackToRemote { get; set; } = true;
}

internal static class WebViewHelper
{
    private static CoreWebView2Environment? _sharedEnv;
    private static readonly SemaphoreSlim _envLock = new(1, 1);

    public static AppConfig LoadConfig()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        if (!File.Exists(path))
            return new AppConfig();

        try
        {
            var json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<AppConfig>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            }) ?? new AppConfig();
        }
        catch
        {
            return new AppConfig();
        }
    }

    public static async Task<CoreWebView2Environment> GetSharedEnvironmentAsync()
    {
        if (_sharedEnv != null)
            return _sharedEnv;

        await _envLock.WaitAsync();
        try
        {
            if (_sharedEnv != null)
                return _sharedEnv;

            var userDataFolder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "MCA-ASTRO-Desktop");
            Directory.CreateDirectory(userDataFolder);

            _sharedEnv = await CoreWebView2Environment.CreateAsync(null, userDataFolder);
            return _sharedEnv;
        }
        finally
        {
            _envLock.Release();
        }
    }

    public static async Task ConfigureCoreAsync(Form hostForm, WebView2 webView, CoreWebView2Environment env, bool isPopup)
    {
        var core = webView.CoreWebView2;

        core.Settings.AreDefaultContextMenusEnabled = true;
        core.Settings.AreDevToolsEnabled = true;
        core.Settings.IsStatusBarEnabled = false;
        core.Settings.IsZoomControlEnabled = true;

        // Trust ASP.NET Core dev certificate for localhost only
        core.ServerCertificateErrorDetected += (_, args) =>
        {
            if (Uri.TryCreate(args.RequestUri, UriKind.Absolute, out var uri) &&
                (uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase) || uri.Host == "127.0.0.1"))
            {
                args.Action = CoreWebView2ServerCertificateErrorAction.AlwaysAllow;
            }
        };

        core.DocumentTitleChanged += (_, _) =>
        {
            if (!hostForm.IsDisposed)
            {
                hostForm.Text = string.IsNullOrWhiteSpace(core.DocumentTitle)
                    ? "MCA-ASTRO"
                    : core.DocumentTitle;
            }
        };

        core.NewWindowRequested += async (_, e) =>
        {
            var deferral = e.GetDeferral();
            try
            {
                var popup = new PopupForm(env, e.WindowFeatures);
                await popup.InitializeAsync();
                e.NewWindow = popup.CoreWebView2;
                e.Handled = true;
                popup.Show();
            }
            catch
            {
                // Ignore if popup creation was cancelled
            }
            finally
            {
                deferral.Complete();
            }
        };

        if (isPopup)
        {
            core.WindowCloseRequested += (_, _) =>
            {
                if (!hostForm.IsDisposed)
                    hostForm.Close();
            };

            await core.AddScriptToExecuteOnDocumentCreatedAsync(
                """
                (function() {
                    window.resizeTo = function(w, h) {
                        try {
                            if (window.chrome && window.chrome.webview) {
                                window.chrome.webview.postMessage(JSON.stringify({
                                    type: 'resizeTo',
                                    width: Math.round(w),
                                    height: Math.round(h)
                                }));
                            }
                        } catch (ex) {}
                    };
                })();
                """);

            core.WebMessageReceived += (_, args) =>
            {
                try
                {
                    var raw = args.TryGetWebMessageAsString();
                    using var doc = JsonDocument.Parse(raw);
                    if (doc.RootElement.TryGetProperty("type", out var typeProp) &&
                        typeProp.GetString() == "resizeTo")
                    {
                        var w = doc.RootElement.GetProperty("width").GetInt32();
                        var h = doc.RootElement.GetProperty("height").GetInt32();
                        var screenArea = Screen.FromControl(hostForm).WorkingArea;
                        var clampedW = Math.Clamp(w, 260, screenArea.Width - 20);
                        var clampedH = Math.Clamp(h, 240, screenArea.Height - 20);
                        if (!hostForm.IsDisposed)
                            hostForm.Size = new Size(clampedW, clampedH);
                    }
                }
                catch
                {
                    // Ignore malformed messages
                }
            };
        }
    }
}
