using Maqloub.Models;
using System;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Maqloub.Services;

/// <summary>
/// Counts flips and words in usage.json next to settings.json. Everything stays on the PC.
/// </summary>
public sealed class UsageService
{
    // Ask for a Store rating once, after Maqloub has proved useful a few times.
    public const int FlipsBeforeRatingPrompt = 20;

    private readonly string _filePath;
    private readonly SemaphoreSlim _saveLock = new(1, 1);

    public UsageService()
    {
        _filePath = Path.Combine(SettingsService.SettingsFolder, "usage.json");
        Stats = Load();
    }

    public UsageStats Stats { get; }

    public static string CurrentMonth => DateTime.Now.ToString("yyyy-MM");

    public int WordsThisMonth => Stats.Month == CurrentMonth ? Stats.MonthWords : 0;

    /// <summary>Records one flip. Returns true when it's time to ask for a rating (only once, only for the Store version).</summary>
    public bool RecordFlip(string convertedText)
    {
        var words = CountWords(convertedText);

        Stats.TotalFlips++;
        Stats.TotalWords += words;

        if (Stats.Month != CurrentMonth)
        {
            Stats.Month = CurrentMonth;
            Stats.MonthWords = 0;
        }
        Stats.MonthWords += words;

        var askForRating = StartupService.IsPackaged && !Stats.RatingPromptShown &&
                           Stats.TotalFlips >= FlipsBeforeRatingPrompt;
        if (askForRating)
            Stats.RatingPromptShown = true;

        _ = SaveAsync();
        return askForRating;
    }

    public static int CountWords(string text) =>
        text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;

    private UsageStats Load()
    {
        try
        {
            if (File.Exists(_filePath))
                return JsonSerializer.Deserialize(File.ReadAllText(_filePath), AppSettingsJsonContext.Default.UsageStats) ?? new UsageStats();
        }
        catch (Exception exception) when (exception is JsonException or IOException or UnauthorizedAccessException)
        {
            Trace.WriteLine($"Failed to load usage stats: {exception.Message}");
        }

        return new UsageStats();
    }

    private async Task SaveAsync()
    {
        await _saveLock.WaitAsync();
        try
        {
            await File.WriteAllTextAsync(_filePath, JsonSerializer.Serialize(Stats, AppSettingsJsonContext.Default.UsageStats));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Trace.WriteLine($"Failed to save usage stats: {exception.Message}");
        }
        finally
        {
            _saveLock.Release();
        }
    }
}
