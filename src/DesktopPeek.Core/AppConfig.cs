using System.Text.Json;

namespace DesktopPeek.Core;

/// <summary>
/// User-configurable settings for DesktopPeek.
/// </summary>
public sealed class AppConfig
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    public bool StartHidden { get; set; } = true;
    public bool AutoHideEnabled { get; set; } = true;
    public int AutoHideSeconds { get; set; } = 15;
    public bool ShowOnDesktopRightClick { get; set; } = false;
    public bool ToggleOnMiddleClick { get; set; } = false;
    public bool ToggleOnDoubleClick { get; set; } = false;
    public string Hotkey { get; set; } = "Ctrl+Shift";
    public bool LaunchAtStartup { get; set; } = true;

    public static AppConfig LoadOrDefault(string path)
    {
        try
        {
            if (!File.Exists(path))
                return new AppConfig();

            var json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<AppConfig>(json, JsonOptions) ?? new AppConfig();
        }
        catch
        {
            return new AppConfig();
        }
    }

    public void Save(string path)
    {
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        var json = JsonSerializer.Serialize(this, JsonOptions);
        File.WriteAllText(path, json);
    }
}
