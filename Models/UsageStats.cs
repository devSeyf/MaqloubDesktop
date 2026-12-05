namespace Maqloub.Models;

/// <summary>Local counters only (never sent anywhere): shown in the About card and used for the one-time rating request.</summary>
public sealed class UsageStats
{
    public int TotalFlips { get; set; }
    public int TotalWords { get; set; }

    /// <summary>"yyyy-MM" of the month <see cref="MonthWords"/> counts.</summary>
    public string Month { get; set; } = string.Empty;
    public int MonthWords { get; set; }

    public bool RatingPromptShown { get; set; }
}
