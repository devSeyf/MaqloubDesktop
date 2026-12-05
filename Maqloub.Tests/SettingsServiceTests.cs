using Maqloub.Models;
using Maqloub.Services;
using Xunit;

namespace Maqloub.Tests;

public class SettingsServiceTests
{
    [Fact]
    public async Task SavedSettingsLoadBackUnchanged()
    {
        var folder = Path.Combine(Path.GetTempPath(), "maqloub-tests-" + Guid.NewGuid().ToString("N"));
        Environment.SetEnvironmentVariable("MAQLOUB_SETTINGS_DIR", folder);

        try
        {
            var service = new SettingsService();
            var original = new AppSettings
            {
                FirstLayoutId = "00000401",
                SecondLayoutId = "0000041F",
                ShortcutKey = "Space",
                ShortcutModifiers = "Control, Shift",
                StartWithWindows = true,
                SwitchLayoutAfterFlip = false,
                ExcludedApps = new() { "game.exe" },
                UiLanguage = "ar",
                LegacyInstallHintShown = true
            };

            await service.SaveAsync(original);
            var loaded = await service.LoadAsync();

            Assert.NotNull(loaded);
            Assert.Equal(original.FirstLayoutId, loaded.FirstLayoutId);
            Assert.Equal(original.SecondLayoutId, loaded.SecondLayoutId);
            Assert.Equal(original.ShortcutKey, loaded.ShortcutKey);
            Assert.Equal(original.ShortcutModifiers, loaded.ShortcutModifiers);
            Assert.True(loaded.StartWithWindows);
            Assert.False(loaded.SwitchLayoutAfterFlip);
            Assert.Equal(new[] { "game.exe" }, loaded.ExcludedApps);
            Assert.Equal("ar", loaded.UiLanguage);
            Assert.True(loaded.LegacyInstallHintShown);
        }
        finally
        {
            Environment.SetEnvironmentVariable("MAQLOUB_SETTINGS_DIR", null);
            if (Directory.Exists(folder))
                Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public async Task OldVersionSettingsStillLoad()
    {
        var folder = Path.Combine(Path.GetTempPath(), "maqloub-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "settings.json"),
            """{"FirstLanguage":"Arabic","SecondLanguage":"English","ShortcutKey":"Q","ShortcutModifiers":"Alt","StartWithWindows":true}""");
        Environment.SetEnvironmentVariable("MAQLOUB_SETTINGS_DIR", folder);

        try
        {
            var loaded = await new SettingsService().LoadAsync();

            Assert.NotNull(loaded);
            Assert.Equal("Arabic", loaded.FirstLanguage);
            Assert.Equal("Q", loaded.ShortcutKey);
            Assert.True(loaded.SwitchLayoutAfterFlip); // new setting gets its default
            Assert.Empty(loaded.ExcludedApps);
        }
        finally
        {
            Environment.SetEnvironmentVariable("MAQLOUB_SETTINGS_DIR", null);
            Directory.Delete(folder, recursive: true);
        }
    }
}
