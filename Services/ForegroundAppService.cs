using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;

namespace Maqloub.Services;

/// <summary>
/// Knows which app is in the foreground: raises an event when it changes,
/// and tells whether it runs as administrator.
/// </summary>
public sealed class ForegroundAppService : IDisposable
{
    private const uint EventSystemForeground = 0x0003;
    private const uint WinEventOutOfContext = 0x0000;
    private const uint WinEventSkipOwnProcess = 0x0002;
    private const uint ProcessQueryLimitedInformation = 0x1000;
    private const uint TokenQuery = 0x0008;
    private const int TokenElevation = 20;
    private const int ErrorAccessDenied = 5;

    private delegate void WinEventDelegate(
        nint hook, uint eventType, nint window, int objectId, int childId, uint threadId, uint time);

    [DllImport("user32.dll")]
    private static extern nint SetWinEventHook(
        uint eventMin, uint eventMax, nint module, WinEventDelegate callback,
        uint processId, uint threadId, uint flags);

    [DllImport("user32.dll")]
    private static extern bool UnhookWinEvent(nint hook);

    [DllImport("user32.dll")]
    private static extern nint GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(nint window, out uint processId);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern nint OpenProcess(uint access, bool inherit, uint processId);

    [DllImport("kernel32.dll")]
    private static extern bool CloseHandle(nint handle);

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool OpenProcessToken(nint process, uint access, out nint token);

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool GetTokenInformation(nint token, int infoClass, out int info, int length, out int returnLength);

    private readonly WinEventDelegate _callback; // kept alive while the hook exists
    private nint _hook;

    /// <summary>Raised with the new foreground app's process name (e.g. "notepad.exe").</summary>
    public event Action<string?>? ForegroundChanged;

    public ForegroundAppService()
    {
        _callback = OnWinEvent;
    }

    /// <summary>Starts watching. Must be called on the UI thread (it needs a message loop).</summary>
    public void Start()
    {
        if (_hook != 0 || !OperatingSystem.IsWindows())
            return;

        _hook = SetWinEventHook(
            EventSystemForeground, EventSystemForeground, 0, _callback, 0, 0,
            WinEventOutOfContext | WinEventSkipOwnProcess);
    }

    private void OnWinEvent(nint hook, uint eventType, nint window, int objectId, int childId, uint threadId, uint time)
    {
        ForegroundChanged?.Invoke(GetProcessName(window));
    }

    public string? GetForegroundProcessName() => GetProcessName(GetForegroundWindow());

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(nint window);

    [DllImport("user32.dll")]
    private static extern bool IsWindow(nint window);

    public static nint GetForegroundWindowHandle() => OperatingSystem.IsWindows() ? GetForegroundWindow() : 0;

    /// <summary>Brings a window back to the front (e.g. after the user clicked our toast).</summary>
    public static bool BringToFront(nint window) =>
        OperatingSystem.IsWindows() && window != 0 && IsWindow(window) &&
        (GetForegroundWindow() == window || SetForegroundWindow(window));

    /// <summary>
    /// True when the foreground app runs as administrator and Maqloub does not.
    /// Windows then blocks the Ctrl+C / Ctrl+V that Maqloub sends to it.
    /// </summary>
    public bool IsForegroundElevatedAboveUs()
    {
        if (!OperatingSystem.IsWindows() || IsProcessElevated(Environment.ProcessId))
            return false;

        var window = GetForegroundWindow();
        if (window == 0)
            return false;

        GetWindowThreadProcessId(window, out var processId);
        return processId != 0 && IsProcessElevated(processId);
    }

    /// <summary>Apps with a visible window right now, for the "excluded apps" picker.</summary>
    public static IReadOnlyList<(string ProcessName, string Title)> GetRunningApps()
    {
        var ownId = Environment.ProcessId;

        return Process.GetProcesses()
            .Where(p =>
            {
                try { return p.Id != ownId && p.MainWindowHandle != 0 && !string.IsNullOrWhiteSpace(p.MainWindowTitle); }
                catch { return false; }
            })
            .Select(p => (ProcessName: p.ProcessName.ToLowerInvariant() + ".exe", Title: p.MainWindowTitle))
            .GroupBy(a => a.ProcessName)
            .Select(g => g.First())
            .OrderBy(a => a.ProcessName)
            .ToList();
    }

    private static string? GetProcessName(nint window)
    {
        if (window == 0)
            return null;

        GetWindowThreadProcessId(window, out var processId);

        try
        {
            using var process = Process.GetProcessById((int)processId);
            return process.ProcessName.ToLowerInvariant() + ".exe";
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or Win32Exception)
        {
            return null;
        }
    }

    internal static bool IsProcessElevated(uint processId)
    {
        var process = OpenProcess(ProcessQueryLimitedInformation, false, processId);
        if (process == 0)
            return Marshal.GetLastWin32Error() == ErrorAccessDenied;

        try
        {
            if (!OpenProcessToken(process, TokenQuery, out var token))
            {
                // A normal process isn't allowed to read an elevated process's token.
                return Marshal.GetLastWin32Error() == ErrorAccessDenied;
            }

            try
            {
                return GetTokenInformation(token, TokenElevation, out var elevated, sizeof(int), out _) && elevated != 0;
            }
            finally
            {
                CloseHandle(token);
            }
        }
        finally
        {
            CloseHandle(process);
        }
    }

    private static bool IsProcessElevated(int processId) => IsProcessElevated((uint)processId);

    public void Dispose()
    {
        if (_hook != 0)
        {
            UnhookWinEvent(_hook);
            _hook = 0;
        }
    }
}
