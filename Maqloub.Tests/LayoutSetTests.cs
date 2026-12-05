using Maqloub.Services.Layouts;
using static Maqloub.Tests.LayoutFixtures;

namespace Maqloub.Tests;

public class LayoutSetTests
{
    private readonly LayoutSet _two = new(new[] { Arabic101, UsEnglish });
    private readonly LayoutSet _three = new(new[] { Arabic101, UsEnglish, Russian });

    private static string FlipToFirstGuess(LayoutSet set, string text)
    {
        var plan = set.MakePlan(text);
        return set.Convert(text, plan.Source, plan.Targets[0]);
    }

    [Theory]
    [InlineData("lvpfh", "مرحبا")]
    [InlineData("اثممخ", "hello")]
    public void TwoLayoutsFlipLikeTheConverter(string typed, string expected)
    {
        Assert.Equal(expected, FlipToFirstGuess(_two, typed));
    }

    [Fact]
    public void ActiveLayoutDecidesWhenTheTextCantTell()
    {
        Assert.Same(UsEnglish, _two.MakePlan("123", UsEnglish.Id).Source);
        Assert.Same(Arabic101, _two.MakePlan("123", Arabic101.Id).Source);
    }

    [Fact]
    public void ThreeLayoutsOfferEveryOtherLayoutInTheUsersOrder()
    {
        var plan = _three.MakePlan("ghbdtn");

        Assert.Same(UsEnglish, plan.Source);
        Assert.Equal(new[] { Arabic101, Russian }, plan.Targets);
        Assert.Equal("привет", _three.Convert("ghbdtn", plan.Source, plan.Targets[1]));
    }

    [Fact]
    public void ThreeLayoutsFindTheSourceFromTheScript()
    {
        var plan = _three.MakePlan("руддщ");

        Assert.Same(Russian, plan.Source);
        Assert.Equal("hello", _three.Convert("руддщ", plan.Source, UsEnglish));
    }

    [Fact]
    public void TrailingTextWorksWithThreeLayouts()
    {
        const string line = "привет ghbdtn";
        Assert.Equal("ghbdtn", line[_three.FindTrailingTypedStart(line)..]);
    }
}
