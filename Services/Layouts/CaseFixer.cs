using System.Linq;
using System.Text;

namespace Maqloub.Services.Layouts;

/// <summary>
/// Fixes text typed with Caps Lock on by mistake: "hELLO wORLD" -> "Hello World".
/// </summary>
public static class CaseFixer
{
    /// <summary>
    /// Only text that clearly shows Caps Lock is changed: at least one word like "hELLO"
    /// (Shift on the first letter makes it small), and no normal words like "Hello" or "hello".
    /// Plain ALL CAPS text is left alone, because people write that on purpose.
    /// </summary>
    public static bool TryFixInvertedCaps(string text, out string fixedText)
    {
        fixedText = text;
        var sawCapsLockWord = false;

        foreach (var word in text.Split((char[]?)null, System.StringSplitOptions.RemoveEmptyEntries))
        {
            var letters = word.Where(HasCase).ToArray();
            if (letters.Length < 2)
                continue;

            var restIsUpper = letters.Skip(1).All(char.IsUpper);
            if (!restIsUpper)
                return false; // a normal word: "Hello", "hello", "iPhone"...

            if (char.IsLower(letters[0]))
                sawCapsLockWord = true;
        }

        if (!sawCapsLockWord)
            return false;

        var result = new StringBuilder(text.Length);
        foreach (var character in text)
        {
            result.Append(char.IsUpper(character) ? char.ToLowerInvariant(character)
                        : char.IsLower(character) ? char.ToUpperInvariant(character)
                        : character);
        }

        fixedText = result.ToString();
        return true;
    }

    private static bool HasCase(char character) => char.ToUpperInvariant(character) != char.ToLowerInvariant(character);
}
