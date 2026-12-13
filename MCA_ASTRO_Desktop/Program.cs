using System.Windows.Forms;

namespace MCA_ASTRO_Desktop;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        var overrideUrl = args.Length > 0 && Uri.IsWellFormedUriString(args[0], UriKind.Absolute)
            ? args[0]
            : null;
        Application.Run(new MainForm(overrideUrl));
    }
}
