using Avalonia.Input;
using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
namespace Maqloub.Services;

public sealed class WindowsGlobalHotkeyService
{
    private const uint ModAlt = 0x0001;
    private const uint ModControl = 0x0002;
    private const uint ModShift = 0x0004;
    private const uint ModWin = 0x0008;
    private const int HotkeyId = 1;
    private const uint ModNoRepeat = 0x4000;




    // This field is used to store the window handle for the hotkey registration.
    private IntPtr _windowHandle;
    private bool _isRegistered;


    // This method unregisters the global hotkey if it is registered.
    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnregisterHotKey(
    IntPtr windowHandle,
    int hotkeyId);


    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RegisterHotKey(
        IntPtr windowHandle,
        int hotkeyId,
        uint modifiers,
        uint virtualKey);

    public bool Register(IntPtr windowHandle, Key key, KeyModifiers modifiers)
    {
        if (!OperatingSystem.IsWindows() || windowHandle == IntPtr.Zero)
        {
            Trace.WriteLine("Windows window handle is not available.");
            return false;
        }

        Unregister();

        var windowsModifiers = ConvertModifiers(modifiers) | ModNoRepeat;


        var virtualKey = ConvertKey(key);

        if (windowsModifiers == 0 || virtualKey == 0)
        {
            Trace.WriteLine("Shortcut conversion failed.");
            return false;
        }

        if (!InstallMessageHook(windowHandle))
            return false;

        // Set now so Unregister() can remove the message hook even if registration fails.
        _windowHandle = windowHandle;

        var isRegistered = RegisterHotKey(
            windowHandle,
            HotkeyId,
            windowsModifiers,
            virtualKey);

        if (!isRegistered)
        {
            var errorCode = Marshal.GetLastWin32Error();

            Trace.WriteLine(
                $"Global hotkey registration failed. Error: {errorCode}");

            return false;
        }

        Trace.WriteLine(
            $"Global hotkey registered: {modifiers} + {key}");


        _isRegistered = true;
        _isPaused = false;
        _registeredModifiers = windowsModifiers;
        _registeredVirtualKey = virtualKey;

        return true;
    }

    private bool _isPaused;
    private uint _registeredModifiers;
    private uint _registeredVirtualKey;

    /// <summary>
    /// Temporarily releases the shortcut (e.g. while an excluded app is in front, so that app
    /// receives the key combination itself). Resume() takes it back.
    /// </summary>
    public void Pause()
    {
        if (!_isRegistered || _isPaused)
            return;

        UnregisterHotKey(_windowHandle, HotkeyId);
        _isPaused = true;
        Trace.WriteLine("Global hotkey paused.");
    }

    public bool Resume()
    {
        if (!_isRegistered || !_isPaused)
            return _isRegistered;

        _isPaused = false;

        var resumed = RegisterHotKey(_windowHandle, HotkeyId, _registeredModifiers, _registeredVirtualKey);
        Trace.WriteLine($"Global hotkey resumed: {resumed}");

        // Another app took the shortcut while we had released it.
        if (!resumed)
            _isRegistered = false;

        return resumed;
    }
    private static uint ConvertModifiers(KeyModifiers modifiers)
    {
        uint result = 0;

        if (modifiers.HasFlag(KeyModifiers.Alt))
            result |= ModAlt;

        if (modifiers.HasFlag(KeyModifiers.Control))
            result |= ModControl;

        if (modifiers.HasFlag(KeyModifiers.Shift))
            result |= ModShift;

        if (modifiers.HasFlag(KeyModifiers.Meta))
            result |= ModWin;

        return result;
    }

    public static bool IsSupportedKey(Key key) => ConvertKey(key) != 0;

    // Converts an Avalonia key to a Windows virtual-key code. Returns 0 if unsupported.
    private static uint ConvertKey(Key key)
    {
        if (key is >= Key.A and <= Key.Z)
            return (uint)('A' + (key - Key.A));

        if (key is >= Key.D0 and <= Key.D9)
            return (uint)('0' + (key - Key.D0));

        if (key is >= Key.F1 and <= Key.F24)
            return (uint)(0x70 + (key - Key.F1));

        if (key is >= Key.NumPad0 and <= Key.NumPad9)
            return (uint)(0x60 + (key - Key.NumPad0));

        return key switch
        {
            Key.Space => 0x20,
            Key.Pause => 0x13,
            Key.Insert => 0x2D,
            Key.Home => 0x24,
            Key.End => 0x23,
            Key.PageUp => 0x21,
            Key.PageDown => 0x22,
            _ => 0
        };
    }

    public bool CheckPlatformAndShortcut(Key key, KeyModifiers modifiers)
    {
        if (!OperatingSystem.IsWindows())
        {
            Trace.WriteLine(
                "Global hotkey is currently supported only on Windows.");

            return false;
        }

        var windowsModifiers = ConvertModifiers(modifiers);
        var virtualKey = ConvertKey(key);

        Trace.WriteLine(
            $"Avalonia shortcut: {modifiers} + {key}");

        Trace.WriteLine(
            $"Windows modifiers code: {windowsModifiers}");

        Trace.WriteLine(
            $"Windows virtual-key code: 0x{virtualKey:X2}");

        return windowsModifiers != 0 && virtualKey != 0;
    }



    private const uint WmHotkey = 0x0312;
    private const int GwlWndProc = -4;

    private IntPtr _previousWindowProcedure;
    private WindowProcedure? _windowProcedure;

    public event Action? HotkeyPressed;

    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    private delegate IntPtr WindowProcedure(
        IntPtr windowHandle,
        uint message,
        IntPtr wParam,
        IntPtr lParam);

    [DllImport(
        "user32.dll",
        EntryPoint = "SetWindowLongPtrW",
        SetLastError = true)]
    private static extern IntPtr SetWindowLongPtr(
        IntPtr windowHandle,
        int index,
        IntPtr newValue);

    [DllImport(
        "user32.dll",
        EntryPoint = "CallWindowProcW")]
    private static extern IntPtr CallWindowProc(
        IntPtr previousWindowProcedure,
        IntPtr windowHandle,
        uint message,
        IntPtr wParam,
        IntPtr lParam);



    private bool InstallMessageHook(IntPtr windowHandle)
    {
        if (_windowProcedure is not null)
            return true;

        _windowProcedure = WindowMessageHandler;

        var procedurePointer =
            Marshal.GetFunctionPointerForDelegate(_windowProcedure);

        _previousWindowProcedure = SetWindowLongPtr(
            windowHandle,
            GwlWndProc,
            procedurePointer);

        if (_previousWindowProcedure == IntPtr.Zero)
        {
            var errorCode = Marshal.GetLastWin32Error();

            Trace.WriteLine(
                $"Message hook failed. Error: {errorCode}");

            _windowProcedure = null;
            return false;
        }

        Trace.WriteLine("Windows message hook installed.");
        return true;
    }

    private IntPtr WindowMessageHandler(IntPtr windowHandle, uint message, IntPtr wParam, IntPtr lParam)
    {
        if (message == WmHotkey &&
            wParam.ToInt32() == HotkeyId)
        {
            Trace.WriteLine("WM_HOTKEY received.");

            HotkeyPressed?.Invoke();

            return IntPtr.Zero;
        }

        return CallWindowProc(
            _previousWindowProcedure,
            windowHandle,
            message,
            wParam,
            lParam);
    }






    // This method unregisters the global hotkey and removes the message hook.
    public void Unregister()
    {
        if (!OperatingSystem.IsWindows())
            return;

        if (_isRegistered && _windowHandle != IntPtr.Zero)
        {
            var isRemoved = UnregisterHotKey(
                _windowHandle,
                HotkeyId);

            Trace.WriteLine(
                $"Global hotkey removed: {isRemoved}");

            _isRegistered = false;
        }

        _isPaused = false;

        if (_previousWindowProcedure != IntPtr.Zero &&
            _windowHandle != IntPtr.Zero)
        {
            SetWindowLongPtr(
                _windowHandle,
                GwlWndProc,
                _previousWindowProcedure);

            _previousWindowProcedure = IntPtr.Zero;
            _windowProcedure = null;

            Trace.WriteLine("Windows message hook removed.");
        }

        _windowHandle = IntPtr.Zero;
    }

}