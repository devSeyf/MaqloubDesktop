using System;
using System.Collections.Generic;
using System.Linq;

namespace Maqloub.Services.Layouts;

/// <summary>
/// The 2 or 3 layouts the user flips between. Finds which layout text was typed on and
/// which layouts it could have been meant for, in the user's order.
/// </summary>
public sealed class LayoutSet
{
    private readonly IReadOnlyList<KeyboardLayoutMap> _layouts;
    private readonly Dictionary<KeyboardLayoutMap, HashSet<char>> _chars;
    private readonly Dictionary<(KeyboardLayoutMap, KeyboardLayoutMap), LayoutConverter> _converters = new();

    public LayoutSet(IReadOnlyList<KeyboardLayoutMap> layouts)
    {
        if (layouts.Count < 2)
            throw new ArgumentException("At least two layouts are needed.", nameof(layouts));

        _layouts = layouts;
        _chars = layouts.ToDictionary(l => l, l => l.Keys.Values.SelectMany(s => s).ToHashSet());
    }

    public IReadOnlyList<KeyboardLayoutMap> Layouts => _layouts;

    /// <summary>What to do with some text: the layout it was typed on, and where it can go (best guess first).</summary>
    public readonly record struct Plan(KeyboardLayoutMap Source, IReadOnlyList<KeyboardLayoutMap> Targets);

    public Plan MakePlan(string text, string? activeLayoutId = null)
    {
        // The source is the layout that can type the most of the text; then the one with the most
        // characters nobody else can type; then the layout active in the window; then the user's order.
        var source = _layouts
            .Select((layout, index) => (layout, index))
            .OrderByDescending(x => text.Count(c => _chars[x.layout].Contains(c)))
            .ThenByDescending(x => text.Count(c => IsOnlyOn(x.layout, c)))
            .ThenByDescending(x => string.Equals(x.layout.Id, activeLayoutId, StringComparison.OrdinalIgnoreCase))
            .ThenBy(x => x.index)
            .First().layout;

        return new Plan(source, _layouts.Where(l => l != source).ToList());
    }

    public string Convert(string text, KeyboardLayoutMap from, KeyboardLayoutMap to)
    {
        if (!_converters.TryGetValue((from, to), out var converter))
            _converters[(from, to)] = converter = new LayoutConverter(from, to);

        return converter.ConvertFromFirst(text);
    }

    /// <summary>
    /// For the line before the caret (nothing selected): where the wrongly typed end starts.
    /// E.g. in "مرحبا lvpfh fhguhgl" it is the index of "lvpfh". Returns 0 to take the whole
    /// line, and text.Length when there's nothing to flip.
    /// </summary>
    public int FindTrailingTypedStart(string text)
    {
        // The last word that some layouts can type and others can't tells which layout the end was typed on.
        KeyboardLayoutMap? source = null;
        foreach (var word in text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Reverse())
        {
            var typing = _layouts.Where(l => word.All(c => _chars[l].Contains(c))).ToList();
            if (typing.Count > 0 && typing.Count < _layouts.Count)
            {
                source = MakePlan(word).Source;
                break;
            }

            if (typing.Count == 0 && word.Any(c => _layouts.Any(l => IsOnlyOn(l, c))))
            {
                source = MakePlan(word).Source; // a word mixing layouts: still tells the last layout used
                break;
            }
        }

        if (source is null)
            return 0;

        var sourceChars = _chars[source];

        var start = text.Length;
        while (start > 0 && (char.IsWhiteSpace(text[start - 1]) || sourceChars.Contains(text[start - 1])))
            start--;

        // Stopped inside a word that mixes layouts: leave that word alone.
        if (start > 0)
        {
            while (start < text.Length && !char.IsWhiteSpace(text[start]))
                start++;
        }

        while (start < text.Length && char.IsWhiteSpace(text[start]))
            start++;

        return start;
    }

    private bool IsOnlyOn(KeyboardLayoutMap layout, char character) =>
        _chars[layout].Contains(character) && _layouts.All(other => other == layout || !_chars[other].Contains(character));
}
