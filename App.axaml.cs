using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Maqloub.Services.Localization;
using Maqloub.Views;
using System;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;

namespace Maqloub;

public partial class App : Application
{
    // Kept here instead of desktop.MainWindow: the classic lifetime shows MainWindow
    // automatically on start, which would flash the window when we start in the background.
    private MainWindow? _mainWindow;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;

            _mainWindow = new MainWindow();

            Loc.Instance.LanguageChanged += UpdateTrayMenu;
            _mainWindow.PausedChanged += UpdateTrayMenu;
            _ = StartAsync(_mainWindow);
        }

        base.OnFrameworkInitializationCompleted();
    }

    private async Task StartAsync(MainWindow mainWindow)
    {
        var runInBackground = false;

        try
        {
            runInBackground = await mainWindow.InitializeAsync();
        }
        catch (Exception exception)
        {
            Trace.WriteLine($"Startup failed: {exception}");
        }

        UpdateTrayMenu();

        if (!runInBackground)
            mainWindow.ShowSettingsWindow();
    }

    private void UpdateTrayMenu()
    {
        var items = TrayIcon.GetIcons(this)?.FirstOrDefault()?.Menu?.Items
            .OfType<NativeMenuItem>()
            .Where(item => item is not NativeMenuItemSeparator) // separators are NativeMenuItems too
            .ToList();
        if (items is not { Count: >= 4 })
            return;

        var s = Loc.Instance.S;
        items[0].Header = _mainWindow?.IsPaused == true ? s.TrayResume : s.TrayPause;
        items[0].IsEnabled = _mainWindow?.CanPause == true;
        items[1].Header = s.TraySettings;
        items[2].Header = s.TrayReset;
        items[3].Header = s.TrayExit;
    }

    // Called when Maqloub is launched again while already running.
    public void ShowSettingsWindow()
    {
        _mainWindow?.ShowSettingsWindow();
    }

    // Left-click on the tray icon.
    private void OpenWindow_OnClick(object? sender, EventArgs e)
    {
        _mainWindow?.ShowSettingsWindow();
    }

    private void TogglePause_OnClick(object? sender, EventArgs e)
    {
        _mainWindow?.TogglePause();
    }

    private void OpenSettings_OnClick(object? sender, EventArgs e)
    {
        _mainWindow?.ShowSettingsWindow();
    }

    private void ResetSettings_OnClick(object? sender, EventArgs e)
    {
        _mainWindow?.ResetSettings();
    }

    private void ExitApplication_OnClick(object? sender, EventArgs e)
    {
        if (ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime desktop)
            return;

        _mainWindow?.PrepareForShutdown();
        desktop.Shutdown();
    }
}
