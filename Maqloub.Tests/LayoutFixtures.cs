using Maqloub.Services.Layouts;

namespace Maqloub.Tests;

/// <summary>
/// Hand-written copies of real Windows layouts, so tests don't depend on what is installed.
/// </summary>
internal static class LayoutFixtures
{
    public static readonly KeyboardLayoutMap UsEnglish = Build("00000409", "US", new (char, string, string)[]
    {
        ('0', "0", ")"), ('1', "1", "!"), ('2', "2", "@"), ('3', "3", "#"), ('4', "4", "$"),
        ('5', "5", "%"), ('6', "6", "^"), ('7', "7", "&"), ('8', "8", "*"), ('9', "9", "("),
        ('A', "a", "A"), ('B', "b", "B"), ('C', "c", "C"), ('D', "d", "D"), ('E', "e", "E"),
        ('F', "f", "F"), ('G', "g", "G"), ('H', "h", "H"), ('I', "i", "I"), ('J', "j", "J"),
        ('K', "k", "K"), ('L', "l", "L"), ('M', "m", "M"), ('N', "n", "N"), ('O', "o", "O"),
        ('P', "p", "P"), ('Q', "q", "Q"), ('R', "r", "R"), ('S', "s", "S"), ('T', "t", "T"),
        ('U', "u", "U"), ('V', "v", "V"), ('W', "w", "W"), ('X', "x", "X"), ('Y', "y", "Y"),
        ('Z', "z", "Z"),
        ((char)0xBA, ";", ":"), ((char)0xBB, "=", "+"), ((char)0xBC, ",", "<"), ((char)0xBD, "-", "_"),
        ((char)0xBE, ".", ">"), ((char)0xBF, "/", "?"), ((char)0xC0, "`", "~"), ((char)0xDB, "[", "{"),
        ((char)0xDC, "\\", "|"), ((char)0xDD, "]", "}"), ((char)0xDE, "'", "\""),
    });

    public static readonly KeyboardLayoutMap Arabic101 = Build("00000401", "Arabic (101)", new (char, string, string)[]
    {
        ('0', "0", "("), ('1', "1", "!"), ('2', "2", "@"), ('3', "3", "#"), ('4', "4", "$"),
        ('5', "5", "%"), ('6', "6", "^"), ('7', "7", "&"), ('8', "8", "*"), ('9', "9", ")"),
        ('A', "ش", "ِ"), ('B', "لا", "لآ"), ('C', "ؤ", "}"), ('D', "ي", "]"), ('E', "ث", "ُ"),
        ('F', "ب", "["), ('G', "ل", "لأ"), ('H', "ا", "أ"), ('I', "ه", "÷"), ('J', "ت", "ـ"),
        ('K', "ن", "،"), ('L', "م", "/"), ('M', "ة", "’"), ('N', "ى", "آ"), ('O', "خ", "×"),
        ('P', "ح", "؛"), ('Q', "ض", "َ"), ('R', "ق", "ٌ"), ('S', "س", "ٍ"), ('T', "ف", "لإ"),
        ('U', "ع", "‘"), ('V', "ر", "{"), ('W', "ص", "ً"), ('X', "ء", "ْ"), ('Y', "غ", "إ"),
        ('Z', "ئ", "~"),
        ((char)0xBA, "ك", ":"), ((char)0xBB, "=", "+"), ((char)0xBC, "و", ","), ((char)0xBD, "-", "_"),
        ((char)0xBE, "ز", "."), ((char)0xBF, "ظ", "؟"), ((char)0xC0, "ذ", "ّ"), ((char)0xDB, "ج", "<"),
        ((char)0xDC, "\\", "|"), ((char)0xDD, "د", ">"), ((char)0xDE, "ط", "\""),
    });

    // Letters only - enough to show the engine isn't tied to Arabic.
    public static readonly KeyboardLayoutMap Russian = Build("00000419", "Russian", new (char, string, string)[]
    {
        ('Q', "й", "Й"), ('W', "ц", "Ц"), ('E', "у", "У"), ('R', "к", "К"), ('T', "е", "Е"),
        ('Y', "н", "Н"), ('U', "г", "Г"), ('I', "ш", "Ш"), ('O', "щ", "Щ"), ('P', "з", "З"),
        ('A', "ф", "Ф"), ('S', "ы", "Ы"), ('D', "в", "В"), ('F', "а", "А"), ('G', "п", "П"),
        ('H', "р", "Р"), ('J', "о", "О"), ('K', "л", "Л"), ('L', "д", "Д"), ('Z', "я", "Я"),
        ('X', "ч", "Ч"), ('C', "с", "С"), ('V', "м", "М"), ('B', "и", "И"), ('N', "т", "Т"),
        ('M', "ь", "Ь"),
    });

    private static KeyboardLayoutMap Build(string id, string name, (char Vk, string Normal, string Shifted)[] keys)
    {
        var map = new Dictionary<KeyStroke, string>();

        foreach (var (vk, normal, shifted) in keys)
        {
            map[new KeyStroke(vk, ShiftState.None)] = normal;
            map[new KeyStroke(vk, ShiftState.Shift)] = shifted;
        }

        return new KeyboardLayoutMap(id, name, map);
    }
}
