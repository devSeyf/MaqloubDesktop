using Maqloub.Services;

namespace Maqloub.Tests;

public class KeyboardLayoutConverterTests
{
    private readonly KeyboardLayoutConverter _converter = new();

    private string Convert(string text) => _converter.Convert(text, "Arabic", "English");

    [Theory]
    [InlineData("lvpfh", "مرحبا")]
    [InlineData("hgsghl ugd;l", "السلام عليكم")]
    [InlineData("ldk", "مين")]
    public void EnglishTypedInsteadOfArabic_IsConvertedToArabic(string typed, string expected)
    {
        Assert.Equal(expected, Convert(typed));
    }

    [Theory]
    [InlineData("اثممخ", "hello")]
    [InlineData("صخقمي", "world")]
    public void ArabicTypedInsteadOfEnglish_IsConvertedToEnglish(string typed, string expected)
    {
        Assert.Equal(expected, Convert(typed));
    }

    [Theory]
    [InlineData("Hib", "أهلا")]                  // Shift+H -> أ
    [InlineData("Ykshk", "إنسان")]               // Shift+Y -> إ
    [InlineData("Nlk", "آمن")]                   // Shift+N -> آ
    [InlineData("hiQgWh", "اهَلًا")]              // Shift+Q / Shift+W -> fatha / fathatan
    public void ShiftedKeys_AreConvertedToTheirArabicCharacters(string typed, string expected)
    {
        Assert.Equal(expected, Convert(typed));
    }

    [Fact]
    public void ArabicIndicDigits_DoNotForceArabicToEnglishDirection()
    {
        Assert.Equal("مرحبا ١٢٣", Convert("lvpfh ١٢٣"));
    }

    [Theory]
    [InlineData("b", "لا")]
    [InlineData("G", "لأ")]
    [InlineData("T", "لإ")]
    [InlineData("B", "لآ")]
    public void LamAlefKeys_ConvertBothWays(string english, string arabic)
    {
        Assert.Equal(arabic, Convert(english));
        Assert.Equal(english, Convert(arabic));
    }

    [Fact]
    public void LamAlefPresentationForm_IsConvertedToB()
    {
        Assert.Equal("b", Convert("ﻻ"));
    }

    [Theory]
    [InlineData("?", "؟")]
    [InlineData("K", "،")]
    [InlineData("P", "؛")]
    [InlineData("J", "ـ")]
    [InlineData("<", ",")]
    [InlineData(">", ".")]
    [InlineData("(", ")")]
    [InlineData(")", "(")]
    public void Punctuation_IsConverted(string english, string arabic)
    {
        Assert.Equal(arabic, Convert(english));
    }

    [Theory]
    [InlineData("كيف حالك؟")]
    [InlineData("أهلاً وسهلاً، لأنّ")]
    [InlineData("مرحبا ١٢٣ (اختبار)")]
    public void ArabicText_RoundTrips(string arabic)
    {
        var english = Convert(arabic);
        Assert.Equal(arabic, Convert(english));
    }

    [Theory]
    [InlineData("hello world")]
    [InlineData("Hello, World? (Test) 123")]
    public void EnglishText_RoundTrips(string english)
    {
        var arabic = Convert(english);
        Assert.Equal(english, Convert(arabic));
    }

    [Fact]
    public void DigitsAndSpaces_AreUnchanged()
    {
        Assert.Equal("123 456", Convert("123 456"));
    }

    [Fact]
    public void UnsupportedLanguagePair_ReturnsTextUnchanged()
    {
        Assert.Equal("hello", _converter.Convert("hello", "English", "English"));
    }
}
