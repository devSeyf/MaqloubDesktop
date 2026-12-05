using Maqloub.Models;
using Maqloub.Services.Layouts;
using static Maqloub.Tests.LayoutFixtures;

namespace Maqloub.Tests;

public class LayoutSelectionTests
{
    [Fact]
    public void SavedLayoutIds_AreUsed()
    {
        var settings = new AppSettings { FirstLayoutId = "00000419", SecondLayoutId = "00000409" };

        var (first, second) = LayoutSelection.Resolve(settings, new[] { UsEnglish, Arabic101, Russian });

        Assert.Equal(Russian, first);
        Assert.Equal(UsEnglish, second);
    }

    [Fact]
    public void OldLanguageNames_AreMigrated()
    {
        var settings = new AppSettings { FirstLanguage = "Arabic", SecondLanguage = "English" };

        var (first, second) = LayoutSelection.Resolve(settings, new[] { UsEnglish, Arabic101 });

        Assert.Equal(Arabic101, first);
        Assert.Equal(UsEnglish, second);
    }

    [Fact]
    public void OldEnglishSetting_WithoutAnEnglishLayout_FallsBackToAnotherInstalledLayout()
    {
        // e.g. a user with Turkish + Arabic keyboards who chose "English" in version 1.0
        var turkish = new KeyboardLayoutMap("0000041F", "Turkish Q", new Dictionary<KeyStroke, string>());
        var settings = new AppSettings { FirstLanguage = "Arabic", SecondLanguage = "English" };

        var (first, second) = LayoutSelection.Resolve(settings, new[] { turkish, Arabic101 });

        Assert.Equal(Arabic101, first);
        Assert.Equal(turkish, second);
    }

    [Fact]
    public void NoSettings_PicksTheFirstTwoInstalledLayouts()
    {
        var (first, second) = LayoutSelection.Resolve(null, new[] { Arabic101, UsEnglish, Russian });

        Assert.Equal(Arabic101, first);
        Assert.Equal(UsEnglish, second);
    }

    [Fact]
    public void OnlyOneInstalledLayout_LeavesSecondEmpty()
    {
        var (first, second) = LayoutSelection.Resolve(null, new[] { UsEnglish });

        Assert.Equal(UsEnglish, first);
        Assert.Null(second);
    }

    [Theory]
    [InlineData("00000401", 0x01)]
    [InlineData("00000409", 0x09)]
    [InlineData("00020409", 0x09)]
    [InlineData("0000041F", 0x1F)]
    public void PrimaryLanguage_IsReadFromTheLayoutId(string id, int expected)
    {
        Assert.Equal(expected, LayoutSelection.PrimaryLanguage(id));
    }
}
