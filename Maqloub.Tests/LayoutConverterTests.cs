using Maqloub.Services.Layouts;
using static Maqloub.Tests.LayoutFixtures;

namespace Maqloub.Tests;

public class LayoutConverterTests
{
    private readonly LayoutConverter _converter = new(Arabic101, UsEnglish);

    private string Convert(string text, string? activeLayoutId = null) =>
        _converter.Convert(text, activeLayoutId).Text;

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

    [Fact]
    public void Result_ReportsTheTargetLayout()
    {
        Assert.Equal(Arabic101, _converter.Convert("lvpfh").Target);
        Assert.Equal(UsEnglish, _converter.Convert("مرحبا").Target);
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
    public void ArabicIndicDigits_DoNotAffectDirection()
    {
        Assert.Equal("مرحبا ١٢٣", Convert("lvpfh ١٢٣"));
    }

    [Fact]
    public void DigitsAndSpaces_AreUnchanged()
    {
        Assert.Equal("123 456", Convert("123 456"));
    }

    [Fact]
    public void WhenCharactersAreAmbiguous_TheActiveLayoutDecidesTheDirection()
    {
        // "*" is typed by the same key on both layouts; with nothing else to go on,
        // the text is assumed to come from the active layout.
        Assert.Equal(Arabic101, _converter.Convert("*", activeLayoutId: UsEnglish.Id).Target);
        Assert.Equal(UsEnglish, _converter.Convert("*", activeLayoutId: Arabic101.Id).Target);
    }

    [Theory]
    [InlineData("ghbdtn", "привет")]
    [InlineData("Ghbdtn", "Привет")]
    public void WorksForAnyLayoutPair(string typed, string expected)
    {
        var converter = new LayoutConverter(UsEnglish, Russian);

        Assert.Equal(expected, converter.Convert(typed).Text);
        Assert.Equal(typed, converter.Convert(expected).Text);
    }
}
