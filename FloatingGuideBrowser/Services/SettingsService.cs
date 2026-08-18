using System.Text.Json;
using FloatingGuideBrowser.Models;

namespace FloatingGuideBrowser.Services;

public sealed class SettingsService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public (AppSettings Settings, string? Error) Load()
    {
        try
        {
            if (!File.Exists(AppPaths.SettingsPath))
            {
                AppLogger.Log("Settings file not found; defaults loaded");
                return (new AppSettings(), null);
            }

            var json = File.ReadAllText(AppPaths.SettingsPath);
            var settings = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions) ?? new AppSettings();
            AppLogger.Log("Settings loaded");
            return (settings, null);
        }
        catch (Exception ex)
        {
            AppLogger.Log($"Settings load failed: {ex.Message}");
            return (new AppSettings(), $"无法读取设置，已使用默认值：{ex.Message}");
        }
    }

    public string? Save(AppSettings settings)
    {
        var tempPath = AppPaths.SettingsPath + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(AppPaths.SettingsPath)!);
            File.WriteAllText(tempPath, JsonSerializer.Serialize(settings, JsonOptions));
            File.Move(tempPath, AppPaths.SettingsPath, true);
            AppLogger.Log("Settings saved");
            return null;
        }
        catch (Exception ex)
        {
            AppLogger.Log($"Settings save failed: {ex.Message}");
            return $"无法保存设置：{ex.Message}";
        }
        finally
        {
            try
            {
                if (File.Exists(tempPath))
                {
                    File.Delete(tempPath);
                }
            }
            catch
            {
                // Best-effort cleanup only.
            }
        }
    }
}
