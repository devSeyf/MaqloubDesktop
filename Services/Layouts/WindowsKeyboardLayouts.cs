using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;

namespace Maqloub.Services.Layouts;

/// <summary>
/// Reads the keyboard layouts installed in Windows and what each key types on them.
/// </summary>
public static class WindowsKeyboardLayouts
{
    private const uint MapVkToVsc = 0;
    private const uint ToUnicodeDontChangeState = 0x4; // Windows 10 1607+
    private const uint WmInputLangChangeRequest = 0x0050;

    private const byte VkShift = 0x10;
    private const byte VkControl = 0x11;
    private const byte VkMenu = 0x12;

    // Keys of the typing area: digits, letters and the OEM punctuation keys.
    private static readonly ushort[] TypingKeys = BuildTypingKeys();

    private static ushort[] BuildTypingKeys()
    {
        var keys = new List<ushort>();
        for (ushort vk = 0x30; vk <= 0x39; vk++) keys.Add(vk);  // 0-9
        for (ushort vk = 0x41; vk <= 0x5A; vk++) keys.Add(vk);  // A-Z
        for (ushort vk = 0xBA; vk <= 0xC0; vk++) keys.Add(vk);  // ; = , - . / `
        for (ushort vk = 0xDB; vk <= 0xDF; vk++) keys.Add(vk);  // [ \ ] ' OEM_8
        keys.Add(0xE2);                                          // OEM_102 (extra key on ISO keyboards)
        return keys.ToArray();
    }

    [DllImport("user32.dll")]
    private static extern int GetKeyboardLayoutList(int count, [Out] nint[]? list);

    [DllImport("user32.dll")]
    private static extern nint GetKeyboardLayout(uint threadId);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(nint window, out uint processId);

    [DllImport("user32.dll")]
    private static extern nint GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern bool PostMessage(nint window, uint message, nint wParam, nint lParam);

    [DllImport("user32.dll")]
    private static extern uint MapVirtualKeyEx(uint code, uint mapType, nint layout);

    [DllImport("user32.dll")]
    private static extern int ToUnicodeEx(
        uint virtualKey, uint scanCode, byte[] keyState,
        [Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder buffer,
        int bufferSize, uint flags, nint layout);

    [DllImport("shlwapi.dll", CharSet = CharSet.Unicode)]
    private static extern int SHLoadIndirectString(string source, StringBuilder output, int outputSize, nint reserved);

    /// <summary>All keyboard layouts installed for the current user, in Windows order.</summary>
    public static IReadOnlyList<KeyboardLayoutMap> GetInstalled()
    {
        var layouts = new List<KeyboardLayoutMap>();

        if (!OperatingSystem.IsWindows())
            return layouts;

        var count = GetKeyboardLayoutList(0, null);
        var handles = new nint[count];
        GetKeyboardLayoutList(count, handles);

        foreach (var handle in handles)
        {
            try
            {
                var id = GetLayoutId(handle);

                if (id is null)
                    continue; // IME (Chinese, Japanese, ...) - not a simple key layout

                layouts.Add(new KeyboardLayoutMap(id, GetDisplayName(id, handle), ReadKeys(handle), handle));
            }
            catch (Exception exception)
            {
                Trace.WriteLine($"Skipping keyboard layout 0x{handle:X}: {exception.Message}");
            }
        }

        return layouts;
    }

    /// <summary>The layout ID (KLID) of the layout active in the foreground window.</summary>
    public static string? GetForegroundLayoutId()
    {
        var window = GetForegroundWindow();
        if (window == 0)
            return null;

        var threadId = GetWindowThreadProcessId(window, out _);
        return GetLayoutId(GetKeyboardLayout(threadId));
    }

    /// <summary>Asks the foreground window to switch to the given layout.</summary>
    public static bool SwitchForegroundWindow(KeyboardLayoutMap layout)
    {
        var window = GetForegroundWindow();

        if (window == 0 || layout.Handle == 0)
            return false;

        return PostMessage(window, WmInputLangChangeRequest, 0, layout.Handle);
    }

    // HKL layout: low word = language ID, high word = keyboard device/layout.
    private static string? GetLayoutId(nint handle)
    {
        var value = (ulong)handle;
        var language = (ushort)(value & 0xFFFF);
        var device = (ushort)((value >> 16) & 0xFFFF);

        if ((device & 0xF000) == 0xE000)
            return null; // IME

        if ((device & 0xF000) == 0xF000)
            return FindLayoutIdByLayoutId(device & 0x0FFF) ?? language.ToString("X8");

        // Plain layout: the device word is the KLID, e.g. 0x0409 -> "00000409".
        return device.ToString("X8");
    }

    // Variant layouts (e.g. "US - International") are referenced by their "Layout Id".
    private static string? FindLayoutIdByLayoutId(int layoutId)
    {
        using var root = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Keyboard Layouts");
        if (root is null)
            return null;

        var wanted = layoutId.ToString("X4");

        foreach (var klid in root.GetSubKeyNames())
        {
            using var key = root.OpenSubKey(klid);
            if (string.Equals(key?.GetValue("Layout Id") as string, wanted, StringComparison.OrdinalIgnoreCase))
                return klid.ToUpperInvariant();
        }

        return null;
    }

    private static string GetDisplayName(string id, nint handle)
    {
        using var key = Registry.LocalMachine.OpenSubKey($@"SYSTEM\CurrentControlSet\Control\Keyboard Layouts\{id}");

        // Localized name, e.g. "@%SystemRoot%\system32\input.dll,-5000" -> "Arabic (101)"
        if (key?.GetValue("Layout Display Name") is string indirect)
        {
            var buffer = new StringBuilder(256);
            if (SHLoadIndirectString(Environment.ExpandEnvironmentVariables(indirect), buffer, buffer.Capacity, 0) == 0)
                return buffer.ToString();
        }

        if (key?.GetValue("Layout Text") is string text)
            return text;

        try
        {
            return CultureInfo.GetCultureInfo((int)((ulong)handle & 0xFFFF)).DisplayName;
        }
        catch (CultureNotFoundException)
        {
            return id;
        }
    }

    private static Dictionary<KeyStroke, string> ReadKeys(nint handle)
    {
        var keys = new Dictionary<KeyStroke, string>();
        var keyState = new byte[256];
        var buffer = new StringBuilder(8);

        foreach (var shift in new[] { ShiftState.None, ShiftState.Shift, ShiftState.AltGr, ShiftState.ShiftAltGr })
        {
            Array.Clear(keyState);

            if (shift is ShiftState.Shift or ShiftState.ShiftAltGr)
                keyState[VkShift] = 0x80;

            if (shift is ShiftState.AltGr or ShiftState.ShiftAltGr)
            {
                keyState[VkControl] = 0x80;
                keyState[VkMenu] = 0x80;
            }

            foreach (var vk in TypingKeys)
            {
                buffer.Clear();
                var scanCode = MapVirtualKeyEx(vk, MapVkToVsc, handle);
                var length = ToUnicodeEx(vk, scanCode, keyState, buffer, buffer.Capacity, ToUnicodeDontChangeState, handle);

                // length < 0: dead key (accent waiting for the next key) - skip it.
                if (length <= 0)
                    continue;

                var output = buffer.ToString(0, length);

                if (output.Length == 0 || char.IsControl(output[0]))
                    continue;

                keys[new KeyStroke(vk, shift)] = output;
            }
        }

        return keys;
    }
}
