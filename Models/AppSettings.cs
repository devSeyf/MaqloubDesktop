using System.Collections.Generic;

namespace Maqloub.Models;

public sealed class AppSettings
{
    /// <summary>Windows keyboard layout ID (KLID), e.g. "00000401" for Arabic (101).</summary>
    public string FirstLayoutId { get; set; } = string.Empty;

    public string SecondLayoutId { get; set; } = string.Empty;

    /// <summary>Optional third layout ("" = none). Pressing the shortcut again moves to the next layout.</summary>
    public string ThirdLayoutId { get; set; } = string.Empty;

    public string ShortcutKey { get; set; } = string.Empty;

    public string ShortcutModifiers { get; set; } = string.Empty;

    public bool StartWithWindows { get; set; }

    /// <summary>Switch the window's keyboard layout to the target layout after flipping.</summary>
    public bool SwitchLayoutAfterFlip { get; set; } = true;

    /// <summary>After flipping, show a small notification with an Undo button.</summary>
    public bool ShowUndoToast { get; set; } = true;

    /// <summary>Process names (e.g. "game.exe") where the shortcut is turned off.</summary>
    public List<string> ExcludedApps { get; set; } = new();

    /// <summary>"system", "en" or "ar".</summary>
    public string UiLanguage { get; set; } = "system";

    /// <summary>The "uninstall the old version" message was already shown once.</summary>
    public bool LegacyInstallHintShown { get; set; }

    // ---- Settings from version 1.0 (kept only to migrate them) ----

    /// <summary>Old: "Arabic" or "English".</summary>
    public string? FirstLanguage { get; set; }

    /// <summary>Old: "Arabic" or "English".</summary>
    public string? SecondLanguage { get; set; }
}
