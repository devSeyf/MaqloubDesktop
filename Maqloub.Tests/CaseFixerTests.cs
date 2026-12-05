using Maqloub.Services.Layouts;

namespace Maqloub.Tests;

public class CaseFixerTests
{
    [Theory]
    [InlineData("hELLO wORLD", "Hello World")]
    [InlineData("hELLO", "Hello")]
    [InlineData("THIS IS mAQLOUB", "this is Maqloub")]
    [InlineData("hELLO, wORLD!", "Hello, World!")]
    public void CapsLockTextIsFixed(string typed, string expected)
    {
        Assert.True(CaseFixer.TryFixInvertedCaps(typed, out var fixedText));
        Assert.Equal(expected, fixedText);
    }

    [Theory]
    [InlineData("HELLO WORLD")]   // all caps on purpose
    [InlineData("Hello World")]
    [InlineData("hello world")]
    [InlineData("iPhone")]
    [InlineData("hELLO world")]   // a normal word: not Caps Lock
    [InlineData("مرحبا")]
    [InlineData("lvpfh")]
    public void OtherTextIsLeftAlone(string text)
    {
        Assert.False(CaseFixer.TryFixInvertedCaps(text, out var fixedText));
        Assert.Equal(text, fixedText);
    }
}
