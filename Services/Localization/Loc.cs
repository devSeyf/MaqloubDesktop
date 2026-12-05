using Avalonia.Media;
using System;
using System.ComponentModel;
using System.Globalization;

namespace Maqloub.Services.Localization;

/// <summary>
/// Current UI language. XAML binds to <see cref="S"/> and <see cref="Direction"/>,
/// so changing the language updates the whole UI immediately.
/// </summary>
public sealed class Loc : INotifyPropertyChanged
{
    public static Loc Instance { get; } = new();

    private Loc()
    {
        S = new Strings(arabic: SystemIsArabic());
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Raised after the language changes (for things XAML can't bind, like the tray menu).</summary>
    public event Action? LanguageChanged;

    public Strings S { get; private set; }

    public FlowDirection Direction => S.IsArabic ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;

    /// <summary>The saved choice: "system", "en" or "ar".</summary>
    public string Choice { get; private set; } = "system";

    public void SetLanguage(string? choice)
    {
        Choice = choice is "en" or "ar" ? choice : "system";

        var arabic = Choice switch
        {
            "ar" => true,
            "en" => false,
            _ => SystemIsArabic()
        };

        if (arabic == S.IsArabic)
            return;

        S = new Strings(arabic);
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(S)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Direction)));
        LanguageChanged?.Invoke();
    }

    private static bool SystemIsArabic() =>
        CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar";
}
