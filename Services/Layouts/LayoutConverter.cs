using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Maqloub.Services.Layouts;

/// <summary>
/// Converts text typed on one keyboard layout into what the same keys type on another layout.
/// Works for any pair of layouts; the direction is detected from the text.
/// </summary>
public sealed class LayoutConverter
{
    private readonly KeyboardLayoutMap _first;
    private readonly KeyboardLayoutMap _second;

    private readonly Dictionary<string, string> _firstToSecond;
    private readonly Dictionary<string, string> _secondToFirst;
    private readonly HashSet<char> _onlyFirstChars;
    private readonly HashSet<char> _onlySecondChars;
    private readonly int _maxFirstLength;
    private readonly int _maxSecondLength;

    public LayoutConverter(KeyboardLayoutMap first, KeyboardLayoutMap second)
    {
        _first = first;
        _second = second;

        _firstToSecond = BuildMap(first, second, out _maxFirstLength);
        _secondToFirst = BuildMap(second, first, out _maxSecondLength);

        var firstChars = first.Keys.Values.SelectMany(s => s).ToHashSet();
        var secondChars = second.Keys.Values.SelectMany(s => s).ToHashSet();

        _onlyFirstChars = firstChars.Except(secondChars).ToHashSet();
        _onlySecondChars = secondChars.Except(firstChars).ToHashSet();
    }

    public KeyboardLayoutMap First => _first;
    public KeyboardLayoutMap Second => _second;

    /// <summary>Result of a conversion: the new text and the layout it was converted to.</summary>
    public readonly record struct Result(string Text, KeyboardLayoutMap Target);

    /// <param name="text">The text to convert.</param>
    /// <param name="activeLayoutId">
    /// Optional: the layout active in the window the text came from. Used only when the
    /// characters themselves don't tell which layout was used (e.g. only digits).
    /// </param>
    public Result Convert(string text, string? activeLayoutId = null)
    {
        text = NormalizePresentationForms(text);

        var fromFirst = IsTypedOnFirst(text, activeLayoutId);

        return fromFirst
            ? new Result(Map(text, _firstToSecond, _maxFirstLength), _second)
            : new Result(Map(text, _secondToFirst, _maxSecondLength), _first);
    }

    /// <summary>Converts text known to be typed on the first layout into the second.</summary>
    public string ConvertFromFirst(string text) =>
        Map(NormalizePresentationForms(text), _firstToSecond, _maxFirstLength);

    private bool IsTypedOnFirst(string text, string? activeLayoutId)
    {
        int firstScore = 0, secondScore = 0;

        foreach (var character in text)
        {
            if (_onlyFirstChars.Contains(character)) firstScore++;
            else if (_onlySecondChars.Contains(character)) secondScore++;
        }

        if (firstScore != secondScore)
            return firstScore > secondScore;

        // Can't tell from the characters: assume it was typed on the active layout.
        if (activeLayoutId == _second.Id)
            return false;

        return true;
    }

    private static Dictionary<string, string> BuildMap(KeyboardLayoutMap from, KeyboardLayoutMap to, out int maxLength)
    {
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        maxLength = 1;

        // Unshifted keys win over shifted/AltGr keys when two keys type the same thing.
        foreach (var (stroke, output) in from.Keys.OrderBy(k => k.Key.Shift).ThenBy(k => k.Key.VirtualKey))
        {
            if (string.IsNullOrEmpty(output) || map.ContainsKey(output))
                continue;

            if (!to.Keys.TryGetValue(stroke, out var target) || string.IsNullOrEmpty(target))
                continue;

            map[output] = target;
            maxLength = Math.Max(maxLength, output.Length);
        }

        return map;
    }

    private static string Map(string text, Dictionary<string, string> map, int maxLength)
    {
        var result = new StringBuilder(text.Length);
        var index = 0;

        while (index < text.Length)
        {
            var matched = false;

            // Longest match first, so two-character keys like "لا" are found.
            for (var length = Math.Min(maxLength, text.Length - index); length >= 1; length--)
            {
                if (map.TryGetValue(text.Substring(index, length), out var replacement))
                {
                    result.Append(replacement);
                    index += length;
                    matched = true;
                    break;
                }
            }

            if (!matched)
            {
                result.Append(text[index]);
                index++;
            }
        }

        return result.ToString();
    }

    // Some apps hand out Arabic presentation forms (e.g. the single ligature "ﻻ").
    // Turn them into the normal letters the keyboard actually types.
    private static string NormalizePresentationForms(string text)
    {
        if (!text.Any(c => c is >= '\uFB50' and <= '\uFDFF' or >= '\uFE70' and <= '\uFEFF'))
            return text;

        var result = new StringBuilder(text.Length);

        foreach (var character in text)
        {
            if (character is >= '\uFB50' and <= '\uFDFF' or >= '\uFE70' and <= '\uFEFF')
                result.Append(character.ToString().Normalize(NormalizationForm.FormKC));
            else
                result.Append(character);
        }

        return result.ToString();
    }
}
