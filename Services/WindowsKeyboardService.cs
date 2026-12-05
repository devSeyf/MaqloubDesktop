using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

namespace Maqloub.Services;

public sealed class WindowsKeyboardService
{
    private const uint InputKeyboard = 1;
    private const ushort VkControl = 0x11;
    private const ushort VkC = 0x43;
    private const uint KeyEventKeyUp = 0x0002;
 
    private const ushort VkV = 0x56;  // This prevent Virtualkey for "V" 
    private const ushort VkShift = 0x10;
    private const ushort VkHome = 0x24;
    private const ushort VkZ = 0x5A;
    private const ushort VkCapital = 0x14;

    [DllImport("user32.dll")]
    private static extern short GetKeyState(int virtualKey);
    private const uint KeyEventExtendedKey = 0x0001;



    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(
        uint inputCount,
        Input[] inputs,
        int inputSize);

    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int virtualKey);

    // Shift, Ctrl, Alt, Left Win, Right Win
    private static readonly int[] ModifierKeys = { 0x10, 0x11, 0x12, 0x5B, 0x5C };

    private static bool AnyModifierPressed()
    {
        foreach (var key in ModifierKeys)
        {
            if ((GetAsyncKeyState(key) & 0x8000) != 0)
                return true;
        }

        return false;
    }

    // Waits until the user releases the hotkey modifiers, so our Ctrl+C / Ctrl+V
    // is not combined with keys the user is still holding (e.g. Ctrl+Alt+C).
    public async Task<bool> WaitForModifiersReleasedAsync(TimeSpan timeout)
    {
        if (!OperatingSystem.IsWindows())
            return true;

        var stopwatch = Stopwatch.StartNew();

        while (AnyModifierPressed())
        {
            if (stopwatch.Elapsed > timeout)
                return false;

            await Task.Delay(15);
        }

        return true;
    }

    public bool SendCopyShortcut()
    {
        if (!OperatingSystem.IsWindows())
            return false;

        var inputs = new[]
        {
            CreateKeyboardInput(VkControl, 0),
            CreateKeyboardInput(VkC, 0),
            CreateKeyboardInput(VkC, KeyEventKeyUp),
            CreateKeyboardInput(VkControl, KeyEventKeyUp)
        };

        var sentCount = SendInput(
            (uint)inputs.Length,
            inputs,
            Marshal.SizeOf<Input>());

        Trace.WriteLine($"Copy input events sent: {sentCount}");

        return sentCount == (uint)inputs.Length;
    }

    /// <summary>Shift+Home: selects from the caret back to the start of the line.</summary>
    public bool SendSelectToLineStart() => SendCombination(VkShift, VkHome, extendedKey: true);

    /// <summary>Turns Caps Lock off if it's on (after fixing text typed with it on by mistake).</summary>
    public void TurnOffCapsLock()
    {
        if (!OperatingSystem.IsWindows() || (GetKeyState(VkCapital) & 1) == 0)
            return;

        var inputs = new[]
        {
            CreateKeyboardInput(VkCapital, 0),
            CreateKeyboardInput(VkCapital, KeyEventKeyUp)
        };
        SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<Input>());
    }

    /// <summary>Ctrl+Z: undoes the paste in the active app.</summary>
    public bool SendUndoShortcut() => SendCombination(VkControl, VkZ);

    private static bool SendCombination(ushort modifier, ushort key, bool extendedKey = false)
    {
        if (!OperatingSystem.IsWindows())
            return false;

        // Home is an "extended" key; without the flag Windows may treat it as NumPad 7.
        var keyFlags = extendedKey ? KeyEventExtendedKey : 0;

        var inputs = new[]
        {
            CreateKeyboardInput(modifier, 0),
            CreateKeyboardInput(key, keyFlags),
            CreateKeyboardInput(key, keyFlags | KeyEventKeyUp),
            CreateKeyboardInput(modifier, KeyEventKeyUp)
        };

        return SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<Input>()) == (uint)inputs.Length;
    }

    private static Input CreateKeyboardInput( ushort virtualKey,uint flags)
    {
        return new Input
        {
            Type = InputKeyboard,
            Data = new InputUnion
            {
                Keyboard = new KeyboardInput
                {
                    VirtualKey = virtualKey,
                    Flags = flags
                }
            }
        };
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Input
    {
        public uint Type;
        public InputUnion Data;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct InputUnion
    {
        [FieldOffset(0)]
        public MouseInput Mouse;

        [FieldOffset(0)]
        public KeyboardInput Keyboard;

        [FieldOffset(0)]
        public HardwareInput Hardware;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KeyboardInput
    {
        public ushort VirtualKey;
        public ushort ScanCode;
        public uint Flags;
        public uint Time;
        public UIntPtr ExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MouseInput
    {
        public int X;
        public int Y;
        public uint MouseData;
        public uint Flags;
        public uint Time;
        public UIntPtr ExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct HardwareInput
    {
        public uint Message;
        public ushort ParameterLow;
        public ushort ParameterHigh;
    }




    // Method to send the Ctrl+V paste shortcut
    public bool SendPasteShortcut()
    {
        if (!OperatingSystem.IsWindows())
            return false;

        var inputs = new[]
        {
        CreateKeyboardInput(VkControl, 0),
        CreateKeyboardInput(VkV, 0),
        CreateKeyboardInput(VkV, KeyEventKeyUp),
        CreateKeyboardInput(VkControl, KeyEventKeyUp)
    };

        var sentCount = SendInput(
            (uint)inputs.Length,
            inputs,
            Marshal.SizeOf<Input>());

        Trace.WriteLine($"Paste input events sent: {sentCount}");

        return sentCount == (uint)inputs.Length;
    }


}