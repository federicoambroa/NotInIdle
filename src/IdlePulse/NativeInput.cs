using System.Runtime.InteropServices;

namespace IdlePulse;

internal static class NativeInput
{
    internal const int LowLevelKeyboard = 13;
    internal const int LowLevelMouse = 14;
    internal const uint MouseInjected = 0x01;
    internal const uint KeyboardInjected = 0x10;
    internal const uint OwnInputMarker = 0x49504C53;

    private const uint InputMouse = 0;
    private const uint Move = 0x0001;
    private const uint VirtualDesktop = 0x4000;
    private const uint Absolute = 0x8000;

    internal static bool TryGetLastInputTick(out uint tick)
    {
        var info = new LastInputInfo { Size = (uint)Marshal.SizeOf<LastInputInfo>() };
        bool success = GetLastInputInfo(ref info);
        tick = info.Tick;
        return success;
    }

    internal static bool TryMove(Point target, Rectangle desktop, uint tick)
    {
        var input = new Input
        {
            Type = InputMouse,
            Mouse = new MouseInput
            {
                X = ToAbsolute(target.X, desktop.Left, desktop.Width),
                Y = ToAbsolute(target.Y, desktop.Top, desktop.Height),
                Flags = Move | Absolute | VirtualDesktop,
                Time = tick,
                ExtraInfo = OwnInputMarker
            }
        };

        return SendInput(1, in input, Marshal.SizeOf<Input>()) == 1;
    }

    internal static int ToAbsolute(int pixel, int start, int length)
    {
        // Choose the center of the pixel's bin in the Win32 0..65535 coordinate space.
        return (int)Math.Clamp(((pixel - (long)start) * 2 + 1) * 65536 / (2L * length), 0, 65535);
    }

    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    internal delegate nint HookProcedure(int code, nint message, nint data);

    [DllImport("user32.dll", EntryPoint = "SetWindowsHookExW", SetLastError = true, ExactSpelling = true)]
    internal static extern nint SetWindowsHookEx(int hookType, HookProcedure callback, nint module, uint threadId);

    [DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool UnhookWindowsHookEx(nint hook);

    [DllImport("user32.dll", ExactSpelling = true)]
    internal static extern nint CallNextHookEx(nint hook, int code, nint message, nint data);

    [DllImport("kernel32.dll", EntryPoint = "GetModuleHandleW", ExactSpelling = true)]
    internal static extern nint GetModuleHandle(nint moduleName);

    [DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetLastInputInfo(ref LastInputInfo info);

    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern uint SendInput(uint count, in Input input, int size);

    [StructLayout(LayoutKind.Sequential)]
    internal struct MouseHookData
    {
        internal int X;
        internal int Y;
        internal uint MouseData;
        internal uint Flags;
        internal uint Time;
        internal nuint ExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct KeyboardHookData
    {
        internal uint VirtualKey;
        internal uint ScanCode;
        internal uint Flags;
        internal uint Time;
        internal nuint ExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct LastInputInfo
    {
        internal uint Size;
        internal uint Tick;
    }

    // MOUSEINPUT is the largest member of the native INPUT union.
    [StructLayout(LayoutKind.Sequential)]
    private struct Input
    {
        internal uint Type;
        internal MouseInput Mouse;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MouseInput
    {
        internal int X;
        internal int Y;
        internal uint MouseData;
        internal uint Flags;
        internal uint Time;
        internal nuint ExtraInfo;
    }
}
