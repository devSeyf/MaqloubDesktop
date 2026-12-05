using System.Collections.Generic;

namespace Maqloub.Services.Layouts;

public enum ShiftState
{
    None = 0,
    Shift = 1,
    AltGr = 2,
    ShiftAltGr = 3
}

/// <summary>A physical key (Windows virtual-key code) pressed with a shift state.</summary>
public readonly record struct KeyStroke(ushort VirtualKey, ShiftState Shift);

/// <summary>
/// What every key of one keyboard layout types, e.g. on "Arabic (101)" the Q key types "ض".
/// </summary>
public sealed class KeyboardLayoutMap
{
    public KeyboardLayoutMap(string id, string displayName, IReadOnlyDictionary<KeyStroke, string> keys, nint handle = 0)
    {
        Id = id;
        DisplayName = displayName;
        Keys = keys;
        Handle = handle;
    }

    /// <summary>Windows keyboard layout ID (KLID), e.g. "00000401" for Arabic (101).</summary>
    public string Id { get; }

    public string DisplayName { get; }

    public IReadOnlyDictionary<KeyStroke, string> Keys { get; }

    /// <summary>Windows input locale handle (HKL). 0 when not backed by an installed layout.</summary>
    public nint Handle { get; }

    public override string ToString() => DisplayName;
}
