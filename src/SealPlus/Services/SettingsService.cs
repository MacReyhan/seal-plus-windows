using System.Text.Json;
using System.Text.Json.Serialization;
using SealPlus.Models;

namespace SealPlus.Services;

public sealed class SettingsService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
        PropertyNameCaseInsensitive = true
    };

    private readonly string _path = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SealPlus", "settings.json");

    public AppSettings Current { get; private set; } = new();

    public event EventHandler? Changed;

    public void Load()
    {
        var existed = File.Exists(_path);
        try
        {
            if (existed)
            {
                var json = File.ReadAllText(_path);
                Current = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions) ?? new AppSettings();
            }
        }
        catch (Exception ex)
        {
            AppLog.Write("Failed to load settings, using defaults", ex);
            Current = new AppSettings();
        }

        EnsureDownloadDirectory();

        // Materialise defaults on first run so the file is discoverable/editable.
        if (!existed) Save();
    }

    public void Save()
    {
        try
        {
            var dir = Path.GetDirectoryName(_path)!;
            Directory.CreateDirectory(dir);
            File.WriteAllText(_path, JsonSerializer.Serialize(Current, JsonOptions));
        }
        catch (Exception ex)
        {
            AppLog.Write("Failed to save settings", ex);
        }

        EnsureDownloadDirectory();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void EnsureDownloadDirectory()
    {
        try
        {
            if (string.IsNullOrWhiteSpace(Current.DownloadDirectory))
                Current.DownloadDirectory = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), "Seal Plus");
            Directory.CreateDirectory(Current.DownloadDirectory);
        }
        catch (Exception ex)
        {
            AppLog.Write("Failed to create download directory", ex);
        }
    }

    public string SettingsPath => _path;
}
