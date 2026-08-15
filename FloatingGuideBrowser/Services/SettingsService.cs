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

    private static readonly string SettingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        AppDefaults.DataFolderName,
        "settings.json");

    public string? LastError { get; private set; }

    public AppSettings Load()
    {
        LastError = null;
        try
        {
            if (!File.Exists(SettingsPath))
            {
                AppLogger.Log("Settings file not found; defaults loaded");
                return new AppSettings();
            }

            var json = File.ReadAllText(SettingsPath);
            var settings = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions) ?? new AppSettings();
            AppLogger.Log("Settings loaded");
            return settings;
        }
        catch (Exception ex)
        {
            LastError = $"无法读取设置，已使用默认值：{ex.Message}";
            AppLogger.Log($"Settings load failed: {ex.Message}");
            return new AppSettings();
        }
    }

    public bool Save(AppSettings settings)
    {
        LastError = null;
        var tempPath = SettingsPath + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
            File.WriteAllText(tempPath, JsonSerializer.Serialize(settings, JsonOptions));
            File.Move(tempPath, SettingsPath, true);
            AppLogger.Log("Settings saved");
            return true;
        }
        catch (Exception ex)
        {
            LastError = $"无法保存设置：{ex.Message}";
            AppLogger.Log($"Settings save failed: {ex.Message}");
            return false;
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
