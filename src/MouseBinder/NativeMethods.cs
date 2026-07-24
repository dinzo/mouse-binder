using System.Runtime.InteropServices;

namespace MouseBinder;

internal static class NativeMethods
{
    internal const int WH_KEYBOARD_LL = 13;
    internal const int WH_MOUSE_LL = 14;

    internal const int WM_KEYDOWN = 0x0100;
    internal const int WM_KEYUP = 0x0101;
    internal const int WM_SYSKEYDOWN = 0x0104;
    internal const int WM_SYSKEYUP = 0x0105;
    internal const int WM_XBUTTONDOWN = 0x020B;
    internal const int WM_XBUTTONUP = 0x020C;
    internal const int WM_NCXBUTTONDOWN = 0x00AB;
    internal const int WM_NCXBUTTONUP = 0x00AC;

    internal const ushort XBUTTON1 = 0x0001;
    internal const ushort XBUTTON2 = 0x0002;

    internal const ushort VK_LWIN = 0x5B;
    internal const ushort VK_RWIN = 0x5C;
    internal const ushort VK_LSHIFT = 0xA0;
    internal const ushort VK_RSHIFT = 0xA1;
    internal const ushort VK_LCONTROL = 0xA2;
    internal const ushort VK_RCONTROL = 0xA3;
    internal const ushort VK_LMENU = 0xA4;
    internal const ushort VK_RMENU = 0xA5;
    internal const ushort VK_BROWSER_BACK = 0xA6;
    internal const ushort VK_BROWSER_FORWARD = 0xA7;

    internal const uint INPUT_MOUSE = 0;
    internal const uint INPUT_KEYBOARD = 1;
    internal const uint MOUSEEVENTF_XDOWN = 0x0080;
    internal const uint MOUSEEVENTF_XUP = 0x0100;
    internal const uint KEYEVENTF_EXTENDEDKEY = 0x0001;
    internal const uint KEYEVENTF_KEYUP = 0x0002;

    internal static readonly nuint MouseBinderInputTag =
        unchecked((nuint)0x4D42524E5F494E50UL);

    internal delegate nint HookProcedure(int nCode, nint wParam, nint lParam);

    [StructLayout(LayoutKind.Sequential)]
    internal struct Point
    {
        internal int X;
        internal int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct MouseLowLevelHookData
    {
        internal Point Point;
        internal uint MouseData;
        internal uint Flags;
        internal uint Time;
        internal nuint ExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct KeyboardLowLevelHookData
    {
        internal uint VirtualKeyCode;
        internal uint ScanCode;
        internal uint Flags;
        internal uint Time;
        internal nuint ExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct Input
    {
        internal uint Type;
        internal InputUnion Data;
    }

    [StructLayout(LayoutKind.Explicit)]
    internal struct InputUnion
    {
        [FieldOffset(0)]
        internal KeyboardInput Keyboard;

        // INPUT contains a native union. Including its largest member is required
        // even when this app only sends keyboard input; otherwise cbSize is too
        // small on 64-bit Windows and SendInput rejects every event.
        [FieldOffset(0)]
        internal MouseInput Mouse;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct KeyboardInput
    {
        internal ushort VirtualKey;
        internal ushort ScanCode;
        internal uint Flags;
        internal uint Time;
        internal nuint ExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct MouseInput
    {
        internal int X;
        internal int Y;
        internal uint MouseData;
        internal uint Flags;
        internal uint Time;
        internal nuint ExtraInfo;
    }

    [DllImport("user32.dll", SetLastError = true)]
    internal static extern nint SetWindowsHookEx(
        int hookId,
        HookProcedure callback,
        nint moduleHandle,
        uint threadId);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool UnhookWindowsHookEx(nint hookHandle);

    [DllImport("user32.dll")]
    internal static extern nint CallNextHookEx(
        nint hookHandle,
        int nCode,
        nint wParam,
        nint lParam);

    [DllImport("user32.dll", SetLastError = true)]
    internal static extern uint SendInput(
        uint inputCount,
        [In] Input[] inputs,
        int inputSize);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    internal static extern nint GetModuleHandle(string? moduleName);

    internal static bool IsExtendedKey(ushort virtualKey) =>
        virtualKey is
            0x21 or // Page Up
            0x22 or // Page Down
            0x23 or // End
            0x24 or // Home
            0x25 or // Left
            0x26 or // Up
            0x27 or // Right
            0x28 or // Down
            0x2D or // Insert
            0x2E or // Delete
            0x5B or // Left Win
            0x5C or // Right Win
            0x6F or // Numpad Divide
            0x90 or // Num Lock
            0xA3 or // Right Ctrl
            0xA5;   // Right Alt

    internal static void ValidateInputStructureSize()
    {
        var expectedSize = IntPtr.Size == 8 ? 40 : 28;
        var actualSize = Marshal.SizeOf<Input>();
        if (actualSize != expectedSize)
        {
            throw new InvalidOperationException(
                $"Windows INPUT interop size is {actualSize} bytes; expected {expectedSize}.");
        }
    }
}
