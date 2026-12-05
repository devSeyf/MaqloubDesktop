using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Maqloub.Models;
using Maqloub.Services;
using Maqloub.Services.Layouts;
using Maqloub.Services.Localization;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;

namespace Maqloub.Views;

public partial class MainWindow : Window
{
    private const Key DefaultShortcutKey = Key.Space;
    private const KeyModifiers DefaultShortcutModifiers = KeyModifiers.Control | KeyModifiers.Shift;

    private readonly WindowsGlobalHotkeyService _globalHotkeyService = new();
    private readonly WindowsKeyboardService _keyboardService = new();
    private readonly SettingsService _settingsService = new();
    private readonly ClipboardService _clipboardService = new();
    private readonly StartupService _startupService = new();
    private readonly ForegroundAppService _foregroundApps = new();

    private static Strings S => Loc.Instance.S;

    // ---- What is shown in the window (may not be saved yet) ----
    private IReadOnlyList<KeyboardLayoutMap> _installedLayouts = Array.Empty<KeyboardLayoutMap>();
    private Key? _selectedShortcutKey;
    private KeyModifiers _selectedShortcutModifiers;
    private readonly ObservableCollection<string> _excludedApps = new();

    // ---- What is running right now (applied on Save / at startup) ----
    private AppSettings? _savedSettings;
    private LayoutSet? _layouts;
    private bool _isRunning;
    private bool _isPausedByUser;
    private readonly UsageService _usage = new();

    /// <summary>Raised when the user pauses/resumes, or Maqloub starts/stops (the tray menu follows it).</summary>
    public event Action? PausedChanged;

    public bool IsPaused => _isPausedByUser;
    public bool CanPause => _isRunning;
    private string _activeShortcutText = string.Empty;
    private bool _switchLayoutAfterFlip = true;
    private bool _showUndoToast = true;
    private HashSet<string> _activeExcludedApps = new(StringComparer.OrdinalIgnoreCase);

    // ---- Conversion state ----
    private bool _isConverting;
    // The last flip, so pressing the shortcut again on its result can try the next layout
    // (with three layouts) and finally put back the exact original text.
    // (Converting back isn't always exact: "لا" can come from the B key or from G then H.)
    private sealed record LastFlip(string Prefix, string Original, string Output, KeyboardLayoutMap? Source,
                                   Queue<KeyboardLayoutMap> NextTargets);
    private LastFlip? _lastFlip;

    private bool _allowClose;
    private bool _isRecordingShortcut;
    private bool _isLoadingSettings;

    public MainWindow()
    {
        InitializeComponent();
        DataContext = Loc.Instance;

        ExcludedList.ItemsSource = _excludedApps;
        _excludedApps.CollectionChanged += (_, _) => ExcludedEmptyText.IsVisible = _excludedApps.Count == 0;

        _globalHotkeyService.HotkeyPressed += GlobalHotkeyService_HotkeyPressed;
        _foregroundApps.ForegroundChanged += ForegroundApps_ForegroundChanged;
        Loc.Instance.LanguageChanged += RefreshLocalizedTexts;

        Closing += MainWindow_Closing;

        var version = Assembly.GetExecutingAssembly().GetName().Version;
        VersionText.Text = S.Version(version is null ? "1.0.0" : $"{version.Major}.{version.Minor}.{version.Build}");

        FillLanguageComboBox();
        RefreshLocalizedTexts();
    }

    // =====================================================================
    // Startup
    // =====================================================================

    /// <summary>
    /// Loads settings and starts listening for the shortcut while the window is still hidden.
    /// Returns true when Maqloub can run in the background, false when the window should be shown.
    /// </summary>
    public async Task<bool> InitializeAsync()
    {
        _foregroundApps.Start();

        try
        {
            _savedSettings = await _settingsService.LoadAsync();
        }
        catch (Exception exception)
        {
            Trace.WriteLine($"Loading settings failed: {exception}");
        }

        Loc.Instance.SetLanguage(_savedSettings?.UiLanguage);
        SelectLanguageInComboBox(Loc.Instance.Choice);

        LoadLayouts(_savedSettings);

        if (_savedSettings is null)
        {
            Trace.WriteLine("No saved settings found. Showing first-run setup.");
            ApplyFirstRunDefaults();
            return false;
        }

        ShowSettingsInWindow(_savedSettings);

        if (!TryStart(out var error))
        {
            ShowStatus(error, isError: true);
            return false;
        }

        Trace.WriteLine("Maqloub started in background.");
        await ShowLegacyInstallHintOnceAsync();
        return true;
    }

    private async Task ShowLegacyInstallHintOnceAsync()
    {
        if (_savedSettings is null || _savedSettings.LegacyInstallHintShown || !StartupService.HasLegacyInstallStartup())
            return;

        ToastWindow.Show(S.LegacyInstallToastTitle, S.LegacyInstallToastText, isWarning: true, seconds: 12);

        _savedSettings.LegacyInstallHintShown = true;
        try
        {
            await _settingsService.SaveAsync(_savedSettings);
        }
        catch (Exception exception)
        {
            Trace.WriteLine($"Saving settings failed: {exception}");
        }
    }

    private void LoadLayouts(AppSettings? settings)
    {
        _installedLayouts = WindowsKeyboardLayouts.GetInstalled();

        _isLoadingSettings = true;
        FirstLayoutComboBox.ItemsSource = _installedLayouts;
        SecondLayoutComboBox.ItemsSource = _installedLayouts;

        var (first, second) = LayoutSelection.Resolve(settings, _installedLayouts);
        FirstLayoutComboBox.SelectedItem = first;
        SecondLayoutComboBox.SelectedItem = second;

        ThirdLayoutComboBox.ItemsSource = _installedLayouts;
        ThirdLayoutComboBox.SelectedItem = LayoutSelection.ResolveThird(settings, _installedLayouts, first, second);
        _isLoadingSettings = false;

        OneLayoutPanel.IsVisible = _installedLayouts.Count < 2;
        ThirdLayoutPanel.IsVisible = _installedLayouts.Count >= 3;
        ClearThirdLayoutButton.IsVisible = ThirdLayoutComboBox.SelectedItem is not null;
        UpdateTrySample();

        Trace.WriteLine($"Installed layouts: {string.Join(", ", _installedLayouts.Select(l => $"{l.DisplayName} [{l.Id}]"))}");
    }

    private void ShowSettingsInWindow(AppSettings settings)
    {
        _selectedShortcutKey = Enum.TryParse<Key>(settings.ShortcutKey, out var key) ? key : null;
        _selectedShortcutModifiers = Enum.TryParse<KeyModifiers>(settings.ShortcutModifiers, out var modifiers)
            ? modifiers
            : KeyModifiers.None;

        StartWithWindowsToggle.IsChecked = settings.StartWithWindows;
        SwitchLayoutToggle.IsChecked = settings.SwitchLayoutAfterFlip;
        UndoToastToggle.IsChecked = settings.ShowUndoToast;

        _excludedApps.Clear();
        foreach (var app in settings.ExcludedApps.Distinct(StringComparer.OrdinalIgnoreCase))
            _excludedApps.Add(app);

        WelcomePanel.IsVisible = false;
        UpdateShortcutDisplay();
    }

    private void ApplyFirstRunDefaults()
    {
        _selectedShortcutKey = DefaultShortcutKey;
        _selectedShortcutModifiers = DefaultShortcutModifiers;
        StartWithWindowsToggle.IsChecked = false;
        SwitchLayoutToggle.IsChecked = true;
        UndoToastToggle.IsChecked = true;
        _excludedApps.Clear();

        WelcomePanel.IsVisible = true;
        UpdateShortcutDisplay();
    }

    /// <summary>
    /// Starts (or restarts) Maqloub with what is selected in the window:
    /// registers the shortcut and prepares the converter.
    /// </summary>
    private bool TryStart(out string error)
    {
        error = string.Empty;

        if (FirstLayoutComboBox.SelectedItem is not KeyboardLayoutMap first ||
            SecondLayoutComboBox.SelectedItem is not KeyboardLayoutMap second)
        {
            error = S.ChooseTwoLayouts;
            return false;
        }

        if (first.Id == second.Id)
        {
            error = S.LayoutsMustDiffer;
            return false;
        }

        if (_selectedShortcutKey is null || _selectedShortcutModifiers == KeyModifiers.None)
        {
            error = S.ChooseShortcut;
            return false;
        }

        var platformHandle = TryGetPlatformHandle();

        if (platformHandle is null ||
            !_globalHotkeyService.Register(platformHandle.Handle, _selectedShortcutKey.Value, _selectedShortcutModifiers))
        {
            SetRunning(false);
            error = S.ShortcutUnavailable;
            return false;
        }

        var layouts = new List<KeyboardLayoutMap> { first, second };
        if (ThirdLayoutComboBox.SelectedItem is KeyboardLayoutMap third && third != first && third != second)
            layouts.Add(third);
        _layouts = new LayoutSet(layouts);
        _activeShortcutText = FormatShortcut(_selectedShortcutModifiers, _selectedShortcutKey.Value);
        _switchLayoutAfterFlip = SwitchLayoutToggle.IsChecked == true;
        _showUndoToast = UndoToastToggle.IsChecked == true;
        _activeExcludedApps = new HashSet<string>(_excludedApps, StringComparer.OrdinalIgnoreCase);
        _lastFlip = null;

        _isPausedByUser = false;
        SetRunning(true);

        // If an excluded app is in front right now, release the shortcut immediately.
        ForegroundApps_ForegroundChanged(_foregroundApps.GetForegroundProcessName());

        return true;
    }

    // =====================================================================
    // The shortcut: copy -> convert -> paste
    // =====================================================================

    private async void GlobalHotkeyService_HotkeyPressed()
    {
        if (_isConverting || _layouts is null)
            return;

        if (_activeExcludedApps.Contains(_foregroundApps.GetForegroundProcessName() ?? string.Empty))
            return;

        if (_foregroundApps.IsForegroundElevatedAboveUs())
        {
            ToastWindow.Show(S.AdminToastTitle, S.AdminToastText, isWarning: true, seconds: 5);
            return;
        }

        var clipboard = Clipboard;
        if (clipboard is null)
            return;

        _isConverting = true;
        var clipboardSaved = false;

        try
        {
            // Wait until the user releases the shortcut keys, otherwise Ctrl+C may become Ctrl+Alt+C.
            if (!await _keyboardService.WaitForModifiersReleasedAsync(TimeSpan.FromSeconds(2)))
                return;

            var activeLayoutId = WindowsKeyboardLayouts.GetForegroundLayoutId();
            var targetWindow = ForegroundAppService.GetForegroundWindowHandle();

            await _clipboardService.SaveAsync(clipboard);
            clipboardSaved = true;

            // Clear first, so we can tell whether Ctrl+C actually copied a selection.
            await clipboard.ClearAsync();

            if (!_keyboardService.SendCopyShortcut())
                return;

            var selectedText = await WaitForClipboardTextAsync(clipboard, TimeSpan.FromMilliseconds(600));

            // Nothing selected: take the line up to the caret and flip only its wrongly typed end.
            var keptPrefix = string.Empty;
            if (string.IsNullOrEmpty(selectedText))
            {
                var line = await CopyLineBeforeCaretAsync(clipboard);
                if (string.IsNullOrWhiteSpace(line))
                {
                    Trace.WriteLine("No selected text and nothing before the caret.");
                    return;
                }

                // Our own last result is a whole line too: keep it whole so "press again" works.
                if (line == _lastFlip?.Output)
                {
                    selectedText = line;
                }
                else
                {
                    var start = _layouts.FindTrailingTypedStart(line);
                    if (start >= line.Length)
                    {
                        Trace.WriteLine("Nothing to flip at the end of the line.");
                        return;
                    }

                    // The whole line is selected now, so the paste replaces it: put the untouched start back too.
                    keptPrefix = line[..start];
                    selectedText = line[start..];
                }
            }

            if (string.IsNullOrWhiteSpace(selectedText))
            {
                Trace.WriteLine("No selected text was copied.");
                return;
            }

            var pastedInput = keptPrefix + selectedText;
            string convertedText;
            KeyboardLayoutMap? targetLayout;   // null: no keyboard change (Caps Lock fix)
            KeyboardLayoutMap? undoLayout;     // the layout to go back to on Undo
            string kind;

            if (_lastFlip is { } last && pastedInput == last.Output)
            {
                // Pressed again on our own result: the next layout, then the exact original.
                undoLayout = null;
                if (last.NextTargets.Count > 0 && last.Source is not null)
                {
                    targetLayout = last.NextTargets.Dequeue();
                    convertedText = last.Prefix + _layouts.Convert(last.Original, last.Source, targetLayout);
                    _lastFlip = last with { Output = convertedText };
                    kind = "next layout";
                }
                else
                {
                    targetLayout = last.Source;
                    convertedText = last.Prefix + last.Original;
                    _lastFlip = null;
                    kind = "restore";
                }
            }
            else if (CaseFixer.TryFixInvertedCaps(selectedText, out var fixedCase))
            {
                convertedText = keptPrefix + fixedCase;
                targetLayout = undoLayout = null;
                _lastFlip = new LastFlip(keptPrefix, selectedText, convertedText, null, new Queue<KeyboardLayoutMap>());
                _keyboardService.TurnOffCapsLock();
                kind = "caps lock";
            }
            else
            {
                var plan = _layouts.MakePlan(selectedText, activeLayoutId);
                targetLayout = plan.Targets[0];
                undoLayout = plan.Source;
                convertedText = keptPrefix + _layouts.Convert(selectedText, plan.Source, targetLayout);
                _lastFlip = new LastFlip(keptPrefix, selectedText, convertedText, plan.Source,
                                         new Queue<KeyboardLayoutMap>(plan.Targets.Skip(1)));
                kind = "layout";
            }

#if DEBUG
            Trace.WriteLine($"Flip ({kind}): {pastedInput} -> {convertedText} ({targetLayout?.DisplayName ?? "-"})");
#else
            // Never write the user's text to the log file.
            Trace.WriteLine($"Flip ({kind}): {pastedInput.Length} characters -> {targetLayout?.DisplayName ?? "-"}");
#endif

            await clipboard.SetTextAsync(convertedText);
            await Task.Delay(100);

            _keyboardService.SendPasteShortcut();

            // Give the target app time to read the clipboard before restoring it.
            await Task.Delay(300);

            if (_switchLayoutAfterFlip && targetLayout is not null)
                WindowsKeyboardLayouts.SwitchForegroundWindow(targetLayout);

            if (kind is "layout" or "caps lock" && _usage.RecordFlip(selectedText))
                ShowRatingRequestLater();

            if (_showUndoToast && kind is "layout" or "caps lock" or "next layout")
            {
                var title = targetLayout is null ? S.CapsFixedToastTitle : S.FlippedToastTitle(targetLayout.DisplayName);
                ToastWindow.Show(title, S.FlippedToastText, seconds: 5,
                                 actionText: S.Undo, action: () => UndoLastFlip(targetWindow, undoLayout));
            }
        }
        catch (Exception exception)
        {
            Trace.WriteLine($"Conversion failed: {exception}");
        }
        finally
        {
            if (clipboardSaved)
            {
                try
                {
                    await _clipboardService.RestoreAsync(clipboard);
                }
                catch (Exception exception)
                {
                    Trace.WriteLine($"Clipboard restore failed: {exception}");
                }
            }

            _isConverting = false;
        }
    }

    private static async Task<string?> WaitForClipboardTextAsync(IClipboard clipboard, TimeSpan timeout)
    {
        var stopwatch = Stopwatch.StartNew();

        while (stopwatch.Elapsed < timeout)
        {
            await Task.Delay(40);

            var text = await clipboard.TryGetTextAsync();
            if (!string.IsNullOrEmpty(text))
                return text;
        }

        return null;
    }

    // Shift+Home, then copy: the text from the start of the line to the caret.
    // Leaves that text selected, so the paste replaces it.
    private async Task<string?> CopyLineBeforeCaretAsync(Avalonia.Input.Platform.IClipboard clipboard)
    {
        if (!_keyboardService.SendSelectToLineStart())
            return null;

        await Task.Delay(60);
        await clipboard.ClearAsync();

        if (!_keyboardService.SendCopyShortcut())
            return null;

        return await WaitForClipboardTextAsync(clipboard, TimeSpan.FromMilliseconds(600));
    }

    // Asked once, after the 20th flip: wait for the Undo toast to go away first.
    private void ShowRatingRequestLater()
    {
        DispatcherTimer.RunOnce(
            () => ToastWindow.Show(S.RatingToastTitle, S.RatingToastText, seconds: 10,
                                   actionText: S.Rate, action: () => AppLinks.OpenStoreReview()),
            TimeSpan.FromSeconds(6));
    }

    // ---- About card ----

    private void RefreshAbout()
    {
        var version = Assembly.GetExecutingAssembly().GetName().Version;
        AboutVersionText.Text = S.AboutText(version is null ? "1.0.0" : $"{version.Major}.{version.Minor}.{version.Build}");
        StatsText.Text = S.Stats(_usage.Stats.TotalWords, _usage.WordsThisMonth);
        RateButton.IsVisible = StartupService.IsPackaged;
    }

    private void Rate_Click(object? sender, RoutedEventArgs e) => AppLinks.OpenStoreReview();
    private void Feedback_Click(object? sender, RoutedEventArgs e) => AppLinks.Open(AppLinks.Feedback);
    private void Privacy_Click(object? sender, RoutedEventArgs e) => AppLinks.Open(AppLinks.PrivacyPolicy);

    // Opened from inside Maqloub on purpose: for the Store version Windows may keep the file
    // in the app's private storage, which only Maqloub (and apps it starts) can see.
    private void OpenLog_Click(object? sender, RoutedEventArgs e)
    {
        System.Diagnostics.Trace.Flush();
        if (!AppLinks.Open(LogFile.FilePath))
            AppLinks.Open(LogFile.Folder);
    }

    // The toast's Undo button: Ctrl+Z in the app the text is in, and switch the keyboard back.
    private async void UndoLastFlip(nint targetWindow, KeyboardLayoutMap? sourceLayout)
    {
        if (_isConverting)
            return;

        _isConverting = true;
        try
        {
            ForegroundAppService.BringToFront(targetWindow);
            await Task.Delay(80);

            _keyboardService.SendUndoShortcut();
            _lastFlip = null;

            if (_switchLayoutAfterFlip && sourceLayout is not null)
            {
                await Task.Delay(50);
                WindowsKeyboardLayouts.SwitchForegroundWindow(sourceLayout);
            }

            Trace.WriteLine("Undo: sent Ctrl+Z.");
        }
        catch (Exception exception)
        {
            Trace.WriteLine($"Undo failed: {exception}");
        }
        finally
        {
            _isConverting = false;
        }
    }

    // Excluded apps get the key combination themselves: release the shortcut while they are in front.
    private void ForegroundApps_ForegroundChanged(string? processName)
    {
        if (!_isRunning || _isRecordingShortcut || _isPausedByUser)
            return;

        if (processName is not null && _activeExcludedApps.Contains(processName))
        {
            _globalHotkeyService.Pause();
        }
        else if (!_globalHotkeyService.Resume())
        {
            SetRunning(false);
            ToastWindow.Show(S.ShortcutLostToastTitle, S.ShortcutLostToastText, isWarning: true, seconds: 6);
        }
    }

    // =====================================================================
    // Save
    // =====================================================================

    private async void SaveButton_Click(object? sender, RoutedEventArgs e)
    {
        StatusTextBlock.IsVisible = false;

        if (!TryStart(out var error))
        {
            ShowStatus(error, isError: true);
            return;
        }

        var startWithWindows = StartWithWindowsToggle.IsChecked == true;
        var startupResult = await _startupService.SetEnabledAsync(startWithWindows);

        var startupWarning = startupResult switch
        {
            StartupResult.BlockedByUser => S.StartupBlockedByUser,
            StartupResult.BlockedByPolicy => S.StartupBlockedByPolicy,
            StartupResult.Failed when startWithWindows => S.StartupFailed,
            _ => null
        };

        var settings = new AppSettings
        {
            FirstLayoutId = ((KeyboardLayoutMap)FirstLayoutComboBox.SelectedItem!).Id,
            SecondLayoutId = ((KeyboardLayoutMap)SecondLayoutComboBox.SelectedItem!).Id,
            ThirdLayoutId = (ThirdLayoutComboBox.SelectedItem as KeyboardLayoutMap)?.Id ?? string.Empty,
            ShortcutKey = _selectedShortcutKey!.Value.ToString(),
            ShortcutModifiers = _selectedShortcutModifiers.ToString(),
            StartWithWindows = startWithWindows,
            SwitchLayoutAfterFlip = SwitchLayoutToggle.IsChecked == true,
            ShowUndoToast = UndoToastToggle.IsChecked == true,
            ExcludedApps = _excludedApps.ToList(),
            UiLanguage = Loc.Instance.Choice,
            LegacyInstallHintShown = _savedSettings?.LegacyInstallHintShown ?? false
        };

        try
        {
            await _settingsService.SaveAsync(settings);
        }
        catch (Exception exception)
        {
            Trace.WriteLine($"Saving settings failed: {exception}");
            ShowStatus(S.SaveFailed, isError: true);
            return;
        }

        _savedSettings = settings;
        WelcomePanel.IsVisible = false;

        if (startupWarning is not null)
        {
            // Keep the window open so the user can read why startup didn't work.
            ShowStatus(startupWarning, isError: true);
            return;
        }

        ShowStatus(S.Saved, isError: false);
        Hide();
        ToastWindow.Show(S.RunningToastTitle, S.RunningToastText(_activeShortcutText), seconds: 6);
    }

    // =====================================================================
    // Layouts
    // =====================================================================

    private void Layout_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        ClearThirdLayoutButton.IsVisible = ThirdLayoutComboBox.SelectedItem is not null;

        if (!_isLoadingSettings)
            UpdateTrySample();
    }

    private void ClearThirdLayout_Click(object? sender, RoutedEventArgs e)
    {
        ThirdLayoutComboBox.SelectedItem = null;
    }

    private void SwapButton_Click(object? sender, RoutedEventArgs e)
    {
        _isLoadingSettings = true;
        (FirstLayoutComboBox.SelectedItem, SecondLayoutComboBox.SelectedItem) =
            (SecondLayoutComboBox.SelectedItem, FirstLayoutComboBox.SelectedItem);
        _isLoadingSettings = false;
        UpdateTrySample();
    }

    private void OpenLanguageSettings_Click(object? sender, RoutedEventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo("ms-settings:regionlanguage") { UseShellExecute = true });
        }
        catch (Exception exception)
        {
            Trace.WriteLine($"Opening language settings failed: {exception}");
        }
    }

    private void RefreshLayouts_Click(object? sender, RoutedEventArgs e)
    {
        RefreshLayoutsKeepingSelection();
    }

    private void RefreshLayoutsKeepingSelection()
    {
        var current = new AppSettings
        {
            FirstLayoutId = (FirstLayoutComboBox.SelectedItem as KeyboardLayoutMap)?.Id ?? string.Empty,
            SecondLayoutId = (SecondLayoutComboBox.SelectedItem as KeyboardLayoutMap)?.Id ?? string.Empty,
            ThirdLayoutId = (ThirdLayoutComboBox.SelectedItem as KeyboardLayoutMap)?.Id ?? string.Empty,
        };

        LoadLayouts(current);
    }

    // Fills the "Try it" box with a phrase typed on the wrong layout, e.g. "lvpfh" for "مرحبا".
    private void UpdateTrySample()
    {
        if (FirstLayoutComboBox.SelectedItem is not KeyboardLayoutMap first ||
            SecondLayoutComboBox.SelectedItem is not KeyboardLayoutMap second ||
            first.Id == second.Id)
        {
            TryTextBox.Text = string.Empty;
            return;
        }

        var converter = new LayoutConverter(first, second);
        // Prefer an Arabic phrase: typed on the wrong layout it becomes Latin letters,
        // which looks clearly "wrong" to anyone (Arabic-looking gibberish is easy to misread).
        var arabic = LayoutSelection.PrimaryLanguage(first.Id) == 0x01 ? first
                   : LayoutSelection.PrimaryLanguage(second.Id) == 0x01 ? second
                   : null;
        var phrase = (arabic is null ? null : SamplePhrase(arabic))
                     ?? SamplePhrase(first) ?? SamplePhrase(second) ?? "hello world";
        TryTextBox.Text = converter.Convert(phrase).Text;
    }

    private static string? SamplePhrase(KeyboardLayoutMap layout) => LayoutSelection.PrimaryLanguage(layout.Id) switch
    {
        0x01 => "مرحبا بك",
        0x09 => "hello world",
        0x19 => "привет мир",
        0x1F => "merhaba dünya",
        0x0C => "bonjour",
        0x07 => "hallo welt",
        0x0D => "שלום עולם",
        0x29 => "سلام دنیا",
        0x22 => "привіт світ",
        0x15 => "cześć",
        0x0A => "hola mundo",
        _ => null
    };

    // =====================================================================
    // Shortcut recording
    // =====================================================================

    private void ShortcutTextBox_GotFocus(object? sender, FocusChangedEventArgs e)
    {
        // Release the global shortcut so pressing it here records it instead of flipping text.
        _isRecordingShortcut = true;
        _globalHotkeyService.Pause();
        ShortcutTextBox.Text = S.ShortcutRecording;
    }

    private void ShortcutTextBox_LostFocus(object? sender, RoutedEventArgs e)
    {
        _isRecordingShortcut = false;

        if (_isRunning)
            ForegroundApps_ForegroundChanged(_foregroundApps.GetForegroundProcessName());

        UpdateShortcutDisplay();
    }

    private void ShortcutTextBox_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt
            or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin)
        {
            return;
        }

        e.Handled = true;

        if (e.Key == Key.Tab && e.KeyModifiers == KeyModifiers.None)
        {
            SaveButton.Focus(); // let Tab leave the box
            return;
        }

        if (e.KeyModifiers == KeyModifiers.None)
        {
            ShowStatus(S.ShortcutNeedsModifier, isError: true);
            return;
        }

        if (!WindowsGlobalHotkeyService.IsSupportedKey(e.Key))
        {
            ShowStatus(S.ShortcutKeyUnsupported, isError: true);
            return;
        }

        StatusTextBlock.IsVisible = false;
        _selectedShortcutKey = e.Key;
        _selectedShortcutModifiers = e.KeyModifiers;

        UpdateShortcutDisplay();
    }

    private void UpdateShortcutDisplay()
    {
        ShortcutTextBox.Text = _selectedShortcutKey is null || _selectedShortcutModifiers == KeyModifiers.None
            ? string.Empty
            : FormatShortcut(_selectedShortcutModifiers, _selectedShortcutKey.Value);

        RefreshTryHint();
    }

    private static string FormatShortcut(KeyModifiers modifiers, Key key)
    {
        var parts = new List<string>();

        if (modifiers.HasFlag(KeyModifiers.Control)) parts.Add("Ctrl");
        if (modifiers.HasFlag(KeyModifiers.Alt)) parts.Add("Alt");
        if (modifiers.HasFlag(KeyModifiers.Shift)) parts.Add("Shift");
        if (modifiers.HasFlag(KeyModifiers.Meta)) parts.Add("Win");

        parts.Add(key switch
        {
            >= Key.D0 and <= Key.D9 => ((char)('0' + (key - Key.D0))).ToString(),
            >= Key.NumPad0 and <= Key.NumPad9 => "Num " + (key - Key.NumPad0),
            Key.PageUp => "Page Up",
            Key.PageDown => "Page Down",
            _ => key.ToString()
        });

        return string.Join(" + ", parts);
    }

    // =====================================================================
    // Excluded apps
    // =====================================================================

    private sealed record RunningApp(string ProcessName, string Title)
    {
        public override string ToString() => $"{ProcessName}  ·  {Title}";
    }

    private void RunningAppsComboBox_DropDownOpened(object? sender, EventArgs e)
    {
        RunningAppsComboBox.ItemsSource = ForegroundAppService.GetRunningApps()
            .Where(a => !_excludedApps.Contains(a.ProcessName, StringComparer.OrdinalIgnoreCase))
            .Select(a => new RunningApp(a.ProcessName, a.Title.Length > 40 ? a.Title[..40] + "…" : a.Title))
            .ToList();
    }

    private void AddExcludedApp_Click(object? sender, RoutedEventArgs e)
    {
        if (RunningAppsComboBox.SelectedItem is not RunningApp app)
            return;

        if (!_excludedApps.Contains(app.ProcessName, StringComparer.OrdinalIgnoreCase))
            _excludedApps.Add(app.ProcessName);

        RunningAppsComboBox.SelectedItem = null;
    }

    private void RemoveExcludedApp_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string processName })
            _excludedApps.Remove(processName);
    }

    // =====================================================================
    // Language
    // =====================================================================

    private sealed record LanguageOption(string Code, Func<string> Name)
    {
        public override string ToString() => Name();
    }

    // True while the code (not the user) changes the language list, so SelectionChanged
    // doesn't call SetLanguage again - that would rebuild the list and loop forever.
    private bool _isUpdatingLanguageList;

    private void FillLanguageComboBox()
    {
        _isUpdatingLanguageList = true;
        try
        {
            LanguageComboBox.ItemsSource = new[]
            {
                new LanguageOption("system", () => S.LanguageSystem),
                new LanguageOption("en", () => "English"),
                new LanguageOption("ar", () => "العربية"),
            };
            LanguageComboBox.SelectedItem = FindLanguageOption(Loc.Instance.Choice);
        }
        finally
        {
            _isUpdatingLanguageList = false;
        }
    }

    private void SelectLanguageInComboBox(string code)
    {
        _isUpdatingLanguageList = true;
        try
        {
            LanguageComboBox.SelectedItem = FindLanguageOption(code);
        }
        finally
        {
            _isUpdatingLanguageList = false;
        }
    }

    private LanguageOption? FindLanguageOption(string code) =>
        (LanguageComboBox.ItemsSource as LanguageOption[])?.FirstOrDefault(o => o.Code == code);

    private void LanguageComboBox_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_isUpdatingLanguageList || LanguageComboBox.SelectedItem is not LanguageOption option)
            return;

        Loc.Instance.SetLanguage(option.Code);
    }

    private void RefreshLocalizedTexts()
    {
        // "System default" is translated, so rebuild the language list.
        FillLanguageComboBox();

        var version = Assembly.GetExecutingAssembly().GetName().Version;
        VersionText.Text = S.Version(version is null ? "1.0.0" : $"{version.Major}.{version.Minor}.{version.Build}");

        SetRunning(_isRunning);
        RefreshTryHint();
        RefreshAbout();

        if (_isRecordingShortcut)
            ShortcutTextBox.Text = S.ShortcutRecording;

        StatusTextBlock.IsVisible = false;
    }

    private void RefreshTryHint()
    {
        TryHintText.Text = _isRunning && _activeShortcutText.Length > 0
            ? S.TryHint(_activeShortcutText)
            : S.TryHintNotRunning;
    }

    // =====================================================================
    // Window state
    // =====================================================================

    private void SetRunning(bool running)
    {
        _isRunning = running;
        if (!running)
            _isPausedByUser = false;

        var paused = running && _isPausedByUser;
        StatusText.Text = paused ? S.StatusPaused : running ? S.StatusRunning : S.StatusNotRunning;
        StatusDot.Fill = new SolidColorBrush(Color.Parse(paused ? "#FFB347" : running ? "#4ADE80" : "#8A8A99"));
        StatusPill.Background = new SolidColorBrush(Color.Parse(paused ? "#3A2E1A" : running ? "#173524" : "#2A2A33"));

        RefreshTryHint();
        PausedChanged?.Invoke();
    }

    /// <summary>Tray menu "Pause / Resume": releases the shortcut until the user turns it back on.</summary>
    public void TogglePause()
    {
        if (!_isRunning)
            return;

        if (_isPausedByUser)
        {
            _isPausedByUser = false;
            Trace.WriteLine("Resumed by the user.");
            // Takes the shortcut back, unless an excluded app is in front.
            ForegroundApps_ForegroundChanged(_foregroundApps.GetForegroundProcessName());
        }
        else
        {
            _isPausedByUser = true;
            _globalHotkeyService.Pause();
            Trace.WriteLine("Paused by the user.");
        }

        SetRunning(_isRunning);
    }

    private void ShowStatus(string message, bool isError)
    {
        StatusTextBlock.Text = message;
        StatusTextBlock.Foreground = new SolidColorBrush(Color.Parse(isError ? "#FF8A7A" : "#7EE2A0"));
        StatusTextBlock.IsVisible = true;
    }

    public void ShowSettingsWindow()
    {
        // Keyboards may have been added or removed in Windows since last time.
        RefreshLayoutsKeepingSelection();
        RefreshAbout();

        WindowState = WindowState.Normal;
        Show();
        Activate();
    }

    private void MainWindow_Closing(object? sender, WindowClosingEventArgs e)
    {
        if (_allowClose)
            return;

        e.Cancel = true;
        Hide();
    }

    public void PrepareForShutdown()
    {
        _allowClose = true;
        _globalHotkeyService.Unregister();
        _foregroundApps.Dispose();
    }

    public void ResetSettings()
    {
        _globalHotkeyService.Unregister();
        _ = _startupService.SetEnabledAsync(false); // never throws; logs failures itself
        _settingsService.Delete();

        _savedSettings = null;
        _layouts = null;
        SetRunning(false);
        StatusTextBlock.IsVisible = false;

        Loc.Instance.SetLanguage("system");
        SelectLanguageInComboBox("system");

        LoadLayouts(null);
        ApplyFirstRunDefaults();

        ShowSettingsWindow();
    }
}
