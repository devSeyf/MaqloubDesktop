using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Maqloub.ViewModels;
using Maqloub.Views;
using System;
using System.Diagnostics;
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

            _mainWindow = new MainWindow
            {
                DataContext = new MainViewModel(),
            };

            _ = StartAsync(_mainWindow);
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static async Task StartAsync(MainWindow mainWindow)
    {
        var runInBackground = false;

        try
        {
            runInBackground = await mainWindow.InitializeAsync();
        }
        catch (Exception exception)
        {
            Debug.WriteLine($"Startup failed: {exception}");
        }

        if (!runInBackground)
            mainWindow.ShowSettingsWindow();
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
