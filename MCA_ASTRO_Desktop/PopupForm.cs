using System.Drawing;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace MCA_ASTRO_Desktop;

internal sealed class PopupForm : Form
{
    private readonly CoreWebView2Environment _env;
    private readonly WebView2 _webView;

    public CoreWebView2 CoreWebView2 => _webView.CoreWebView2;

    public PopupForm(CoreWebView2Environment env, CoreWebView2WindowFeatures features)
    {
        _env = env;

        Text = "MCA-ASTRO";
        StartPosition = features.HasPosition ? FormStartPosition.Manual : FormStartPosition.CenterScreen;
        ShowInTaskbar = true;

        var width = features.HasSize && features.Width > 100 ? (int)features.Width : 700;
        var height = features.HasSize && features.Height > 100 ? (int)features.Height : 760;
        Size = new Size(width, height);

        if (features.HasPosition)
        {
            Location = new Point((int)features.Left, (int)features.Top);
        }

        _webView = new WebView2
        {
            Dock = DockStyle.Fill
        };
        Controls.Add(_webView);

        FormClosing += (_, _) =>
        {
            try
            {
                _webView.Dispose();
            }
            catch
            {
                // Ignore disposal issues on close
            }
        };
    }

    public async Task InitializeAsync()
    {
        await _webView.EnsureCoreWebView2Async(_env);
        await WebViewHelper.ConfigureCoreAsync(this, _webView, _env, isPopup: true);
    }
}
