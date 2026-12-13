using System.Drawing;
using System.Net.Http;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace MCA_ASTRO_Desktop;

internal sealed class MainForm : Form
{
    private readonly string? _overrideUrl;
    private readonly WebView2 _webView;
    private CoreWebView2Environment? _env;

    public MainForm(string? overrideUrl = null)
    {
        _overrideUrl = overrideUrl;

        Text = "MCA-ASTRO";
        WindowState = FormWindowState.Maximized;
        MinimumSize = new Size(1024, 700);

        _webView = new WebView2
        {
            Dock = DockStyle.Fill
        };
        Controls.Add(_webView);

        Load += MainForm_Load;
    }

    private async void MainForm_Load(object? sender, EventArgs e)
    {
        try
        {
            _env = await WebViewHelper.GetSharedEnvironmentAsync();
            await _webView.EnsureCoreWebView2Async(_env);
            await WebViewHelper.ConfigureCoreAsync(this, _webView, _env, isPopup: false);

            var targetUrl = await ResolveStartupUrlAsync();
            _webView.CoreWebView2.Navigate(targetUrl);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"WebView2 initialization failed:\n{ex.Message}\n\nMake sure Microsoft Edge WebView2 Runtime is installed.",
                "MCA-ASTRO",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private async Task<string> ResolveStartupUrlAsync()
    {
        if (!string.IsNullOrWhiteSpace(_overrideUrl))
            return _overrideUrl;

        var config = WebViewHelper.LoadConfig();
        if (!config.AutoFallbackToRemote || string.IsNullOrWhiteSpace(config.FallbackUrl))
            return config.PrimaryUrl;

        if (await IsReachableAsync(config.PrimaryUrl))
            return config.PrimaryUrl;

        return config.FallbackUrl;
    }

    private static async Task<bool> IsReachableAsync(string url)
    {
        try
        {
            using var handler = new HttpClientHandler
            {
                ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
            };
            using var client = new HttpClient(handler)
            {
                Timeout = TimeSpan.FromMilliseconds(900)
            };
            using var resp = await client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead);
            return (int)resp.StatusCode < 500;
        }
        catch
        {
            return false;
        }
    }
}
