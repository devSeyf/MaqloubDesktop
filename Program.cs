using Avalonia;
using Avalonia.Threading;
using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace Maqloub;

sealed class Program
{
    private const string SingleInstanceMutexName =
        "Maqloub_2D2C73E9_8E07_49DB_A71D_F10CB91D095D";

    // Signaled by a second launch (e.g. clicking Maqloub in the Start menu while it runs
    // in the tray) to ask the running instance to show its settings window.
    private const string ShowWindowEventName =
        "Maqloub_Show_2D2C73E9_8E07_49DB_A71D_F10CB91D095D";

    private const int AsfwAny = -1;

    [DllImport("user32.dll")]
    private static extern bool AllowSetForegroundWindow(int processId);

    [STAThread]
    public static void Main(string[] args)
    {
        using var singleInstanceMutex = new Mutex(
            initiallyOwned: true,
            name: SingleInstanceMutexName,
            createdNew: out var isFirstInstance);

        using var showWindowEvent = new EventWaitHandle(
            initialState: false,
            EventResetMode.AutoReset,
            ShowWindowEventName);

        if (!isFirstInstance)
        {
            // Let the running instance bring its window to the front, then exit.
            AllowSetForegroundWindow(AsfwAny);
            showWindowEvent.Set();
            return;
        }

#if DEBUG
        // Debug builds also write Debug.WriteLine output to %TEMP%\Maqloub-debug.log
        // so the app can be diagnosed without an attached debugger.
        System.Diagnostics.Trace.Listeners.Add(new System.Diagnostics.TextWriterTraceListener(
            System.IO.Path.Combine(System.IO.Path.GetTempPath(), "Maqloub-debug.log")));
        System.Diagnostics.Trace.AutoFlush = true;
#endif

        ListenForShowWindowRequests(showWindowEvent);

        BuildAvaloniaApp()
            .StartWithClassicDesktopLifetime(args);
    }

    private static void ListenForShowWindowRequests(EventWaitHandle showWindowEvent)
    {
        var listener = new Thread(() =>
        {
            while (true)
            {
                try
                {
                    showWindowEvent.WaitOne();
                }
                catch (ObjectDisposedException)
                {
                    return; // app is shutting down
                }

                Dispatcher.UIThread.Post(() => (Application.Current as App)?.ShowSettingsWindow());
            }
        })
        {
            IsBackground = true,
            Name = "Maqloub show-window listener"
        };

        listener.Start();
    }

    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
#if DEBUG
            .WithDeveloperTools()
#endif
            .WithInterFont()
            .LogToTrace();
}
