using System.Collections.Generic;
using System.Text;

namespace Maqloub.Services;

/// <summary>
/// Converts text typed on the wrong keyboard layout between
/// US English (QWERTY) and Arabic (101).
/// </summary>
public sealed class KeyboardLayoutConverter
{
    // Each pair is (what the key types on US English, what the same key types on Arabic 101).
    // Keys that type the same character on both layouts (digits, space, !, @, -, = ...) are omitted.
    private static readonly (char English, string Arabic)[] KeyPairs =
    {
        // Unshifted
        ('`', "ذ"),
        ('q', "ض"), ('w', "ص"), ('e', "ث"), ('r', "ق"), ('t', "ف"),
        ('y', "غ"), ('u', "ع"), ('i', "ه"), ('o', "خ"), ('p', "ح"),
        ('[', "ج"), (']', "د"),
        ('a', "ش"), ('s', "س"), ('d', "ي"), ('f', "ب"), ('g', "ل"),
        ('h', "ا"), ('j', "ت"), ('k', "ن"), ('l', "م"), (';', "ك"), ('\'', "ط"),
        ('z', "ئ"), ('x', "ء"), ('c', "ؤ"), ('v', "ر"), ('b', "لا"),
        ('n', "ى"), ('m', "ة"), (',', "و"), ('.', "ز"), ('/', "ظ"),

        // Shifted
        ('~', "\u0651"),            // shadda
        ('Q', "\u064E"),            // fatha
        ('W', "\u064B"),            // fathatan
        ('E', "\u064F"),            // damma
        ('R', "\u064C"),            // dammatan
        ('T', "لإ"),
        ('Y', "إ"),
        ('U', "\u2018"),            // ‘
        ('I', "÷"),
        ('O', "×"),
        ('P', "؛"),
        ('{', "<"),
        ('}', ">"),
        ('A', "\u0650"),            // kasra
        ('S', "\u064D"),            // kasratan
        ('D', "]"),
        ('F', "["),
        ('G', "لأ"),
        ('H', "أ"),
        ('J', "ـ"),
        ('K', "،"),
        ('L', "/"),
        ('Z', "~"),
        ('X', "\u0652"),            // sukun
        ('C', "}"),
        ('V', "{"),
        ('B', "لآ"),
        ('N', "آ"),
        ('M', "\u2019"),            // ’
        ('<', ","),
        ('>', "."),
        ('?', "؟"),
        ('(', ")"),                 // parentheses are mirrored on Arabic 101
        (')', "("),
    };

    // Some apps return lam-alef as a single presentation-form ligature.
    private static readonly Dictionary<char, char> LigatureToEnglish = new()
    {
        ['ﻻ'] = 'b', ['ﻼ'] = 'b', // لا
        ['ﻷ'] = 'G', ['ﻸ'] = 'G', // لأ
        ['ﻹ'] = 'T', ['ﻺ'] = 'T', // لإ
        ['ﻵ'] = 'B', ['ﻶ'] = 'B', // لآ
    };

    private static readonly Dictionary<char, string> EnglishToArabic = new();
    private static readonly Dictionary<string, char> ArabicToEnglish = new();

    static KeyboardLayoutConverter()
    {
        foreach (var (english, arabic) in KeyPairs)
        {
            EnglishToArabic[english] = arabic;
            ArabicToEnglish[arabic] = english;
        }
    }

    public string Convert(string text, string firstLanguage, string secondLanguage)
    {
        var isArabicEnglishPair =
            (IsArabicLayout(firstLanguage) && secondLanguage == "English") ||
            (firstLanguage == "English" && IsArabicLayout(secondLanguage));

        if (!isArabicEnglishPair)
            return text;

        return ContainsArabic(text)
            ? ConvertArabicToEnglish(text)
            : ConvertEnglishToArabic(text);
    }

    private static bool ContainsArabic(string text)
    {
        foreach (var character in text)
        {
            // Arabic-Indic digits don't tell us which layout was used, so skip them.
            if (character is >= '\u0600' and <= '\u06FF' or >= '\uFE70' and <= '\uFEFC' &&
                !char.IsDigit(character))
                return true;
        }

        return false;
    }

    private static string ConvertEnglishToArabic(string text)
    {
        var result = new StringBuilder(text.Length);

        foreach (var character in text)
        {
            if (EnglishToArabic.TryGetValue(character, out var replacement))
                result.Append(replacement);
            else
                result.Append(character);
        }

        return result.ToString();
    }

    private static string ConvertArabicToEnglish(string text)
    {
        var result = new StringBuilder(text.Length);

        for (var index = 0; index < text.Length; index++)
        {
            // Lam-alef keys type two characters, so try a two-character match first.
            if (index + 1 < text.Length &&
                ArabicToEnglish.TryGetValue(text.Substring(index, 2), out var pairReplacement))
            {
                result.Append(pairReplacement);
                index++;
                continue;
            }

            var character = text[index];

            if (ArabicToEnglish.TryGetValue(character.ToString(), out var replacement))
                result.Append(replacement);
            else if (LigatureToEnglish.TryGetValue(character, out var ligatureReplacement))
                result.Append(ligatureReplacement);
            else
                result.Append(character);
        }

        return result.ToString();
    }

    private static bool IsArabicLayout(string layout)
    {
        return layout is "Arabic" or "العربية";
    }
}
