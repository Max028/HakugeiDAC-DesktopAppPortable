using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace HakugeiDesk;

/// <summary>
/// The light and dark palettes. Every colour in Theme.xaml and the window is a DynamicResource looked up here, so a
/// switch takes effect at once. Light follows the orange edition of the adapter, dark the black one (neon at night).
/// </summary>
static class Themes
{
    static readonly Dictionary<string, string> Light = new()
    {
        ["Bg"] = "#F4F2EF", ["Panel"] = "#FFFFFF", ["Hover"] = "#F7F4F0", ["Line"] = "#ECE8E3", ["Stroke"] = "#1A000000",
        ["Text"] = "#2A2724", ["Muted"] = "#857F78", ["Faint"] = "#AFA89F",
        ["Accent"] = "#E8701E", ["AccentDark"] = "#C95A10", ["AccentSoft"] = "#FDEBDD",
        ["Ok"] = "#20A55A", ["Danger"] = "#C8402F", ["DangerBg"] = "#FBECE9", ["Track"] = "#EDE7E0", ["CaptionHover"] = "#E8E4DF",
    };

    static readonly Dictionary<string, string> Dark = new()
    {
        ["Bg"] = "#120F1C", ["Panel"] = "#1C1829", ["Hover"] = "#26203A", ["Line"] = "#2E2842", ["Stroke"] = "#26FFFFFF",
        ["Text"] = "#EEEAF7", ["Muted"] = "#A49DBA", ["Faint"] = "#6F6889",
        // In the dark palette AccentDark is the stronger, lighter tone: hover of the main button and text on AccentSoft.
        ["Accent"] = "#A879FF", ["AccentDark"] = "#C7A6FF", ["AccentSoft"] = "#2D2448",
        ["Ok"] = "#34D399", ["Danger"] = "#FF7A7A", ["DangerBg"] = "#3B1E2A", ["Track"] = "#342D4A", ["CaptionHover"] = "#2A2440",
    };

    public static bool IsDark { get; private set; }

    /// <summary>Whether a choice means dark: "dark", or "" while Windows apps use the dark mode.</summary>
    public static bool ResolveDark(string choice) => choice == "dark" || (choice != "light" && SystemUsesDark());

    public static void Apply(bool dark)
    {
        IsDark = dark;
        var resources = Application.Current.Resources;
        foreach (var (key, hex) in dark ? Dark : Light) resources[key] = Frozen(new SolidColorBrush(Color(hex)));

        var shell = dark
            ? Gradient(("#8B5CF6", 0), ("#EC4899", 0.55), ("#22D3EE", 1))   // the alley's neon: violet, pink, cyan
            : Gradient(("#FFB15C", 0), ("#F07A22", 0.55), ("#D9561A", 1));
        resources["Shell"] = shell;

        var cover = new BitmapImage();
        cover.BeginInit();
        cover.UriSource = new Uri($"pack://application:,,,/Assets/{(dark ? "cover-dark.jpg" : "cover.jpg")}");
        cover.CacheOption = BitmapCacheOption.OnLoad;
        cover.EndInit();
        resources["CoverImage"] = Frozen(cover);
    }

    /// <summary>Windows' "app mode" (Settings → Personalization → Colors).</summary>
    static bool SystemUsesDark()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return key?.GetValue("AppsUseLightTheme") is int light && light == 0;
        }
        catch (Exception e) when (e is System.Security.SecurityException or UnauthorizedAccessException) { return false; }
    }

    static LinearGradientBrush Gradient(params (string Hex, double Offset)[] stops)
    {
        var brush = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 1) };
        foreach (var (hex, offset) in stops) brush.GradientStops.Add(new GradientStop(Color(hex), offset));
        return Frozen(brush);
    }

    static Color Color(string hex) => (Color)ColorConverter.ConvertFromString(hex);

    static T Frozen<T>(T freezable) where T : Freezable
    {
        freezable.Freeze();
        return freezable;
    }
}
