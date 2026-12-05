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
    private readonly HashSet<char> _firstChars;
    private readonly HashSet<char> _secondChars;
    private readonly int _maxFirstLength;
    private readonly int _maxSecondLength;

    public LayoutConverter(KeyboardLayoutMap first, KeyboardLayoutMap second)
    {
        _first = first;
        _second = second;

        _firstToSecond = BuildMap(first, second, out _maxFirstLength);
        _secondToFirst = BuildMap(second, first, out _maxSecondLength);

        _firstChars = first.Keys.Values.SelectMany(s => s).ToHashSet();
        _secondChars = second.Keys.Values.SelectMany(s => s).ToHashSet();

        _onlyFirstChars = _firstChars.Except(_secondChars).ToHashSet();
        _onlySecondChars = _secondChars.Except(_firstChars).ToHashSet();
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

    /// <summary>
    /// For text with nothing selected (the line up to the caret): finds where the wrongly typed
    /// part at the end starts. E.g. in "مرحبا lvpfh fhguhgl" it is the index of "lvpfh".
    /// Returns 0 when the whole text belongs to one layout, and text.Length when there is nothing to flip.
    /// </summary>
    public int FindTrailingTypedStart(string text)
    {
        // The last character that only one of the layouts can type tells which layout the end was typed on.
        bool? endTypedOnFirst = null;
        for (var i = text.Length - 1; i >= 0 && endTypedOnFirst is null; i--)
        {
            if (_onlyFirstChars.Contains(text[i])) endTypedOnFirst = true;
            else if (_onlySecondChars.Contains(text[i])) endTypedOnFirst = false;
        }

        if (endTypedOnFirst is null)
            return 0; // nothing tells the layouts apart: flip everything, like Convert does

        var sourceChars = endTypedOnFirst.Value ? _firstChars : _secondChars;
        var otherOnlyChars = endTypedOnFirst.Value ? _onlySecondChars : _onlyFirstChars;

        // Walk back while the characters could have been typed on that layout.
        var start = text.Length;
        while (start > 0)
        {
            var character = text[start - 1];
            var fits = char.IsWhiteSpace(character) ||
                       (sourceChars.Contains(character) && !otherOnlyChars.Contains(character));
            if (!fits)
                break;
            start--;
        }

        // Stopped inside a word that mixes both layouts: leave that word alone.
        if (start > 0)
        {
            while (start < text.Length && !char.IsWhiteSpace(text[start]))
                start++;
        }

        while (start < text.Length && char.IsWhiteSpace(text[start]))
            start++;

        return start;
    }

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
