using Maqloub.Services.Layouts;
using static Maqloub.Tests.LayoutFixtures;

namespace Maqloub.Tests;

// With nothing selected, Maqloub takes the line up to the caret and flips only the wrongly typed end.
public class TrailingTypedTextTests
{
    private readonly LayoutSet _converter = new(new[] { Arabic101, UsEnglish });

    private string Trailing(string line) => line[_converter.FindTrailingTypedStart(line)..];

    [Theory]
    [InlineData("lvpfh", "lvpfh")]                       // whole line typed wrong
    [InlineData("مرحبا lvpfh", "lvpfh")]                  // correct Arabic, then wrong
    [InlineData("مرحبا كيف lvpfh hgsghl", "lvpfh hgsghl")] // several wrong words
    [InlineData("hello اثممخ", "اثممخ")]                   // correct English, then wrong
    [InlineData("hello اثممخ صخقمي ", "اثممخ صخقمي ")]     // trailing space kept
    public void OnlyTheWronglyTypedEndIsTaken(string line, string expected)
    {
        Assert.Equal(expected, Trailing(line));
    }

    [Fact]
    public void AWordMixingBothLayoutsIsLeftAlone()
    {
        Assert.Equal("lvpfh", Trailing("abcمرحبا lvpfh"));
        Assert.Equal("lvpfh", Trailing("مرحباabc lvpfh"));
    }

    [Fact]
    public void TextThatDoesNotTellTheLayoutsApartIsTakenWhole()
    {
        Assert.Equal(0, _converter.FindTrailingTypedStart("123 456"));
    }

    [Fact]
    public void NothingToFlipAfterTheLastWord()
    {
        Assert.Equal("", Trailing("مرحبا \U0001F600"));
    }
}
