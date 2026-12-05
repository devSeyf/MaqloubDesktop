using Maqloub.Models;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Maqloub.Services.Layouts;

/// <summary>
/// Picks the two layouts to flip between from the saved settings and the installed layouts.
/// </summary>
public static class LayoutSelection
{
    private const int LangArabic = 0x01;
    private const int LangEnglish = 0x09;

    public static (KeyboardLayoutMap? First, KeyboardLayoutMap? Second) Resolve(
        AppSettings? settings,
        IReadOnlyList<KeyboardLayoutMap> installed)
    {
        if (installed.Count == 0)
            return (null, null);

        var first = FindById(installed, settings?.FirstLayoutId)
                    ?? FindByOldLanguageName(installed, settings?.FirstLanguage);

        var second = FindById(installed, settings?.SecondLayoutId)
                     ?? FindByOldLanguageName(installed, settings?.SecondLanguage);

        first ??= installed.FirstOrDefault(l => l != second);

        if (second is null || second == first)
            second = installed.FirstOrDefault(l => l != first);

        return (first, second);
    }

    /// <summary>The optional third layout, if it's installed and differs from the other two.</summary>
    public static KeyboardLayoutMap? ResolveThird(AppSettings? settings, IReadOnlyList<KeyboardLayoutMap> installed,
                                                  KeyboardLayoutMap? first, KeyboardLayoutMap? second)
    {
        var third = FindById(installed, settings?.ThirdLayoutId);
        return third is null || third == first || third == second ? null : third;
    }

    /// <summary>Primary language of a layout ID, e.g. "00000401" -> 0x01 (Arabic).</summary>
    public static int PrimaryLanguage(string layoutId)
    {
        if (layoutId.Length < 4 ||
            !int.TryParse(layoutId[^4..], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var languageId))
            return 0;

        return languageId & 0x3FF;
    }

    private static KeyboardLayoutMap? FindById(IReadOnlyList<KeyboardLayoutMap> installed, string? id)
    {
        if (string.IsNullOrWhiteSpace(id))
            return null;

        return installed.FirstOrDefault(l => string.Equals(l.Id, id, StringComparison.OrdinalIgnoreCase));
    }

    // Version 1.0 saved "Arabic" / "English" instead of layout IDs.
    private static KeyboardLayoutMap? FindByOldLanguageName(IReadOnlyList<KeyboardLayoutMap> installed, string? name)
    {
        var language = name switch
        {
            "Arabic" or "العربية" => LangArabic,
            "English" => LangEnglish,
            _ => 0
        };

        return language == 0
            ? null
            : installed.FirstOrDefault(l => PrimaryLanguage(l.Id) == language);
    }
}
