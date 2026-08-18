using FloatingGuideBrowser.Models;

namespace FloatingGuideBrowser.Services;

public static class AppPaths
{
    public static string SettingsPath { get; } = Path.Combine(RoamingRoot, "settings.json");

    public static string LogPath { get; } = Path.Combine(RoamingRoot, "app.log");

    public static string WebView2UserDataFolder { get; } = Path.Combine(LocalRoot, "WebView2");

    private static string RoamingRoot => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        AppDefaults.DataFolderName);

    private static string LocalRoot => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        AppDefaults.DataFolderName);
}
