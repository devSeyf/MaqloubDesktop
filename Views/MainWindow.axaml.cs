using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using System.Diagnostics;
namespace Maqloub.Views;

using Avalonia.Input.Platform;
using Avalonia.Media;
using Maqloub.Models;
using Maqloub.Services;
using System;
using System.Threading.Tasks;

public partial class MainWindow : Window
{
    private Key? _selectedShortcutKey;
    private KeyModifiers _selectedShortcutModifiers;
    private readonly WindowsGlobalHotkeyService _globalHotkeyService = new();
    private readonly WindowsKeyboardService _keyboardService = new();

    private string _firstLanguage = string.Empty;
    private string _secondLanguage = string.Empty;

    private readonly KeyboardLayoutConverter _layoutConverter = new();

    // This field is used to control whether the window can be closed.
    private bool _allowClose;

    // This service is used to manage application settings, such as the selected languages and shortcut.
    private readonly SettingsService _settingsService = new();

    // This field holds the saved settings loaded from the settings service.
    private AppSettings? _savedSettings;

    // This service is used to manage clipboard operations, such as saving and restoring text.
    private readonly ClipboardService _clipboardService = new();


    // This service is used to manage application startup behavior, such as enabling or disabling startup with Windows.
    private readonly StartupService _startupService = new();

    public MainWindow()
    {
        InitializeComponent();
        
        _globalHotkeyService.HotkeyPressed += GlobalHotkeyService_HotkeyPressed;


        Closing += MainWindow_Closing;
    }



    private const Key DefaultShortcutKey = Key.Space;
    private const KeyModifiers DefaultShortcutModifiers = KeyModifiers.Control | KeyModifiers.Shift;






    // This method is called when the global hotkey is pressed. It performs the following steps:
    // Prevents two conversions from overlapping when the hotkey is pressed quickly.
    private bool _isConverting;

    private string? _lastConversionInput;
    private string? _lastConversionOutput;

    private async void GlobalHotkeyService_HotkeyPressed()
    {
        if (_isConverting)
        {
            Debug.WriteLine("Conversion already in progress. Ignored.");
            return;
        }

        var clipboard = Clipboard;

        if (clipboard is null)
        {
            Debug.WriteLine("Clipboard is not available.");
            return;
        }

        _isConverting = true;
        var clipboardSaved = false;

        try
        {
            // Wait until the user releases the hotkey modifiers,
            // otherwise Ctrl+C may become Ctrl+Alt+C, etc.
            if (!await _keyboardService.WaitForModifiersReleasedAsync(TimeSpan.FromSeconds(2)))
            {
                Debug.WriteLine("Modifiers still held. Conversion cancelled.");
                return;
            }

            await _clipboardService.SaveAsync(clipboard);
            clipboardSaved = true;

            // Clear the clipboard so we can tell whether Ctrl+C actually copied a selection.
            await clipboard.ClearAsync();

            if (!_keyboardService.SendCopyShortcut())
                return;

            var selectedText = await WaitForClipboardTextAsync(clipboard, TimeSpan.FromMilliseconds(600));

            if (string.IsNullOrWhiteSpace(selectedText))
            {
                Debug.WriteLine("No selected text was copied.");
                return;
            }

            // Pressing the shortcut again on our own output restores the exact original text.
            // (Converting back isn't always exact: "لا" can come from the B key or from G then H.)
            var convertedText = selectedText == _lastConversionOutput && _lastConversionInput is not null
                ? _lastConversionInput
                : _layoutConverter.Convert(selectedText, _firstLanguage, _secondLanguage);

            _lastConversionInput = selectedText;
            _lastConversionOutput = convertedText;
            Debug.WriteLine($"Original text: {selectedText}");
            Debug.WriteLine($"Converted text: {convertedText}");

            await clipboard.SetTextAsync(convertedText);
            await Task.Delay(100);

            var pasteSent = _keyboardService.SendPasteShortcut();
            Debug.WriteLine($"Paste shortcut sent: {pasteSent}");

            // Give the target app time to read the clipboard before restoring it.
            await Task.Delay(300);
        }
        catch (Exception exception)
        {
            Debug.WriteLine($"Conversion failed: {exception}");
        }
        finally
        {
            if (clipboardSaved)
            {
                try
                {
                    await _clipboardService.RestoreAsync(clipboard);
                    Debug.WriteLine("Clipboard restored.");
                }
                catch (Exception exception)
                {
                    Debug.WriteLine($"Clipboard restore failed: {exception}");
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



    public void ShowSettingsWindow()
    {
        Opacity = 1;
        ShowInTaskbar = true;
        WindowState = WindowState.Normal;

        Show();
        Activate();

        Debug.WriteLine("Settings window shown.");
    }


    private async void StartButton_Click(
       object? sender,
       RoutedEventArgs e)
    {
        StatusTextBlock.IsVisible = false;

        var firstLanguage =
            (FirstLanguageComboBox.SelectedItem as ComboBoxItem)
            ?.Content?.ToString();

        var secondLanguage =
            (SecondLanguageComboBox.SelectedItem as ComboBoxItem)
            ?.Content?.ToString();

        if (string.IsNullOrWhiteSpace(firstLanguage) ||
            string.IsNullOrWhiteSpace(secondLanguage))
        {
            ShowStatus(
                "Please select both layouts.",
                Brushes.OrangeRed);

            Debug.WriteLine("Please select both layouts.");
            return;
        }

        if (firstLanguage == secondLanguage)
        {
            ShowStatus(
                "The two layouts must be different.",
                Brushes.OrangeRed);

            Debug.WriteLine("The two layouts must be different.");
            return;
        }

        if (_selectedShortcutKey is null ||
            _selectedShortcutModifiers == KeyModifiers.None)
        {
            ShowStatus(
                "Please choose a valid shortcut.",
                Brushes.OrangeRed);

            Debug.WriteLine("Please choose a valid shortcut.");
            return;
        }

        _firstLanguage = firstLanguage;
        _secondLanguage = secondLanguage;

        Debug.WriteLine(
            $"Saved layouts: {_firstLanguage} <-> {_secondLanguage}");

        Debug.WriteLine(
            $"Shortcut ready: {_selectedShortcutModifiers} + {_selectedShortcutKey}");

        var isRegistered = RegisterCurrentShortcut();

        Debug.WriteLine(
            $"Global hotkey registered successfully: {isRegistered}");

        if (!isRegistered)
        {
            ShowStatus(
                "This shortcut is unavailable. Choose another one.",
                Brushes.OrangeRed);

            Debug.WriteLine(
                "Settings were not saved because hotkey registration failed.");

            return;
        }

        var startWithWindows =
            StartWithWindowsCheckBox.IsChecked == true;

        var startupResult = await _startupService.SetEnabledAsync(startWithWindows);

        var startupWarning = startupResult switch
        {
            StartupResult.BlockedByUser =>
                " Note: startup is turned off in Task Manager > Startup apps. Turn it on there.",
            StartupResult.BlockedByPolicy =>
                " Note: your organization doesn't allow Maqloub to start with Windows.",
            StartupResult.Failed when startWithWindows =>
                " Note: couldn't set Maqloub to start with Windows.",
            _ => string.Empty
        };

        var settings = new AppSettings
        {
            FirstLanguage = _firstLanguage,
            SecondLanguage = _secondLanguage,
            ShortcutKey = _selectedShortcutKey.Value.ToString(),
            ShortcutModifiers = _selectedShortcutModifiers.ToString(),
            StartWithWindows = startWithWindows
        };

        try
        {
            await _settingsService.SaveAsync(settings);
        }
        catch (Exception exception)
        {
            Debug.WriteLine($"Saving settings failed: {exception}");
            ShowStatus(
                "Shortcut is active, but settings could not be saved.",
                Brushes.OrangeRed);
            return;
        }

        Debug.WriteLine("Settings saved successfully.");

        _savedSettings = settings;
        WelcomePanel.IsVisible = false;

        ShowStatus(
            "Saved! Maqloub is now running in the system tray (next to the clock). " +
            "Click its icon any time to change settings." + startupWarning,
            startupWarning.Length == 0 ? Brushes.LightGreen : Brushes.Orange);

        Debug.WriteLine(
            "Maqloub is now running in the background.");

        // Give the user time to read where the app went.
        await Task.Delay(2500);

        Hide();
    }
    // This event handler is triggered when the user presses a key in the ShortcutTextBox.
    private void ShortcutTextBox_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key is Key.LeftCtrl or Key.RightCtrl
            or Key.LeftAlt or Key.RightAlt
            or Key.LeftShift or Key.RightShift
            or Key.LWin or Key.RWin)
        {
            return;
        }

        e.Handled = true;

        if (e.KeyModifiers == KeyModifiers.None)
        {
            ShowStatus("A shortcut must include Ctrl, Alt, Shift or Win.", Brushes.OrangeRed);
            return;
        }

        if (!WindowsGlobalHotkeyService.IsSupportedKey(e.Key))
        {
            ShowStatus(
                "Use a letter, number, Space, F1-F24 or a navigation key.",
                Brushes.OrangeRed);
            return;
        }

        StatusTextBlock.IsVisible = false;
        _selectedShortcutKey = e.Key;
        _selectedShortcutModifiers = e.KeyModifiers;

        UpdateShortcutDisplay();

        Debug.WriteLine($"Selected shortcut: {ShortcutTextBox.Text}");
    }

    // Shows the chosen shortcut in the text box and in the "How it works" steps.
    private void UpdateShortcutDisplay()
    {
        var shortcut = _selectedShortcutKey is null || _selectedShortcutModifiers == KeyModifiers.None
            ? string.Empty
            : FormatShortcut(_selectedShortcutModifiers, _selectedShortcutKey.Value);

        ShortcutTextBox.Text = shortcut;
        HowToShortcutRun.Text = shortcut.Length > 0 ? shortcut : "your shortcut";
    }

    private static string FormatShortcut(KeyModifiers modifiers, Key key)
    {
        var parts = new System.Collections.Generic.List<string>();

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

    // Pre-fills sensible defaults and shows the welcome steps when there are no saved settings.
    private void ApplyFirstRunDefaults()
    {
        SelectComboBoxItem(FirstLanguageComboBox, "Arabic");
        SelectComboBoxItem(SecondLanguageComboBox, "English");

        _selectedShortcutKey = DefaultShortcutKey;
        _selectedShortcutModifiers = DefaultShortcutModifiers;
        UpdateShortcutDisplay();

        WelcomePanel.IsVisible = true;
    }


    // This event handler is triggered when the user attempts to close the window.
    private void MainWindow_Closing(object? sender, WindowClosingEventArgs e)
    {
        if (_allowClose)
            return;

        e.Cancel = true;
        Hide();

        Debug.WriteLine(
            "Maqloub window hidden. Application still running.");
    }

    public void PrepareForShutdown()
    {
        _allowClose = true;
        _globalHotkeyService.Unregister();

        Debug.WriteLine("Maqloub is ready to shut down.");
    }




    /// <summary>
    /// Loads saved settings and registers the hotkey while the window is still hidden
    /// (the native window handle already exists before the window is shown).
    /// Returns true when Maqloub is ready to run in the background,
    /// false when the settings window should be shown.
    /// </summary>
    public async Task<bool> InitializeAsync()
    {
        try
        {
            _savedSettings = await _settingsService.LoadAsync();

            if (_savedSettings is null)
            {
                Debug.WriteLine("No saved settings found. Showing first-run setup.");
                ApplyFirstRunDefaults();
                return false;
            }

            Debug.WriteLine($"Loaded: {_savedSettings.FirstLanguage} -> {_savedSettings.SecondLanguage}");
            ApplySavedSettings();

            if (!HasValidSettings())
            {
                Debug.WriteLine("Settings are incomplete.");
                return false;
            }

            if (!RegisterSavedHotkey())
            {
                ShowStatus(
                    "Your shortcut couldn't be registered. Another app may be using it. Choose another one.",
                    Brushes.OrangeRed);
                return false;
            }

            Debug.WriteLine("Maqloub started in background.");
            return true;
        }
        catch (Exception exception)
        {
            Debug.WriteLine($"Loading settings failed: {exception}");
            return false;
        }
    }




    // This method applies the saved settings to the application, including the selected languages and shortcut key/modifiers.
    private void ApplySavedSettings()
    {
        if (_savedSettings is null)
            return;

        _firstLanguage = _savedSettings.FirstLanguage;
        _secondLanguage = _savedSettings.SecondLanguage;


        SelectComboBoxItem(FirstLanguageComboBox, _firstLanguage);
        SelectComboBoxItem(SecondLanguageComboBox, _secondLanguage);

        if (Enum.TryParse<Key>(
                _savedSettings.ShortcutKey,
                out var key))
        {
            _selectedShortcutKey = key;
        }

        if (Enum.TryParse<KeyModifiers>(
                _savedSettings.ShortcutModifiers,
                out var modifiers))
        {
            _selectedShortcutModifiers = modifiers;
        }

        UpdateShortcutDisplay();

        StartWithWindowsCheckBox.IsChecked =
    _savedSettings.StartWithWindows;

        Debug.WriteLine("Saved settings applied.");



    }




    //  this method registers the saved hotkey with the global hotkey service, allowing the application to respond to the specified key combination.
    private bool RegisterSavedHotkey()
    {
        if (_selectedShortcutKey is null ||
            _selectedShortcutModifiers == KeyModifiers.None)
        {
            Debug.WriteLine("No saved shortcut available.");
            return false;
        }

        var registered = RegisterCurrentShortcut();

        Debug.WriteLine($"Saved hotkey registered: {registered}");
        return registered;
    }


    // This method checks if the saved settings are valid,
    // ensuring that all required fields (first language, second language, shortcut key, and shortcut modifiers) are not null or empty.
    private bool HasValidSettings()
    {
        return _savedSettings is not null &&
          !string.IsNullOrWhiteSpace(
              _savedSettings.FirstLanguage) &&
          !string.IsNullOrWhiteSpace(
              _savedSettings.SecondLanguage) &&
          !string.IsNullOrWhiteSpace(
              _savedSettings.ShortcutKey) &&
          !string.IsNullOrWhiteSpace(
              _savedSettings.ShortcutModifiers);
    }



    
    private bool RegisterCurrentShortcut()
    {
        var platformHandle = TryGetPlatformHandle();

        if (platformHandle is null ||
            platformHandle.Handle == IntPtr.Zero)
        {
            Debug.WriteLine("Window handle unavailable.");
            return false;
        }

        _globalHotkeyService.Unregister();

        return _globalHotkeyService.Register(
            platformHandle.Handle,
            _selectedShortcutKey!.Value,
            _selectedShortcutModifiers);
    }



    private static void SelectComboBoxItem(ComboBox comboBox, string savedValue)
    {
        foreach (var item in comboBox.Items)
        {
            if (item is ComboBoxItem comboBoxItem &&
                string.Equals(
                    comboBoxItem.Content?.ToString(),
                    savedValue,
                    StringComparison.OrdinalIgnoreCase))
            {
                comboBox.SelectedItem = comboBoxItem;
                return;
            }
        }
    }






    private void ShowStatus(string message, IBrush color)
    {
        StatusTextBlock.Text = message;
        StatusTextBlock.Foreground = color;
        StatusTextBlock.IsVisible = true;

    }









    public void ResetSettings()
    {
        _globalHotkeyService.Unregister();
        _ = _startupService.SetEnabledAsync(false); // never throws; logs failures itself
        _settingsService.Delete();

        _savedSettings = null;

        _firstLanguage = string.Empty;
        _secondLanguage = string.Empty;

        StartWithWindowsCheckBox.IsChecked = false;
        StatusTextBlock.IsVisible = false;

        ApplyFirstRunDefaults();

        Show();
        Activate();

        Debug.WriteLine("Settings reset successfully.");
    }

}