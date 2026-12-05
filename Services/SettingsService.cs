using Maqloub.Models;
using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;

namespace Maqloub.Services;

public sealed class SettingsService
{
    private readonly string _filePath;

    /// <summary>
    /// %APPDATA%\Maqloub. MAQLOUB_SETTINGS_DIR lets tests and tools use their own folder without touching the user's.
    /// </summary>
    public static string SettingsFolder
    {
        get
        {
            var folder = Environment.GetEnvironmentVariable("MAQLOUB_SETTINGS_DIR") is { Length: > 0 } overrideFolder
                ? overrideFolder
                : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Maqloub");

            Directory.CreateDirectory(folder);
            return folder;
        }
    }

    public SettingsService()
    {
        var folder = SettingsFolder;
        _filePath = Path.Combine(folder, "settings.json");
    }

    public async Task SaveAsync(AppSettings settings)
    {
        var json = JsonSerializer.Serialize(settings, AppSettingsJsonContext.Default.AppSettings);
        await File.WriteAllTextAsync(_filePath,json);
    }


    public void Delete()
    {
        if (File.Exists(_filePath))
        {
            File.Delete(_filePath);
        }
    }


    public async Task<AppSettings?> LoadAsync()
    {
        if (!File.Exists(_filePath))
            return null;

        try
        {
            var json = await File.ReadAllTextAsync(_filePath);
            return JsonSerializer.Deserialize(json, AppSettingsJsonContext.Default.AppSettings);
        }
        catch (Exception exception) when (exception is JsonException or IOException or UnauthorizedAccessException)
        {
            // A corrupt or unreadable settings file should not crash the app.
            System.Diagnostics.Trace.WriteLine($"Failed to load settings: {exception.Message}");
            return null;
        }
    }
}