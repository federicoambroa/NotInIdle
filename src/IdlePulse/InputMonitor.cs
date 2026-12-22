using System.Runtime.InteropServices;

namespace IdlePulse;

internal sealed class InputMonitor : IDisposable
{
    private readonly NativeInput.HookProcedure mouseCallback;
    private readonly NativeInput.HookProcedure keyboardCallback;
    private readonly uint[] ignoredTicks = new uint[64];
    private nint mouseHook;
    private nint keyboardHook;
    private int nextIgnoredTick;
    private int ignoredCount;
    private long lastRealInput;
    private uint lastSystemTick;

    internal InputMonitor()
    {
        mouseCallback = OnMouse;
        keyboardCallback = OnKeyboard;
    }

    internal long PhysicalInputVersion { get; private set; }

    internal bool Start(out string? error)
    {
        Dispose();

        nint module = NativeInput.GetModuleHandle(0);
        mouseHook = NativeInput.SetWindowsHookEx(NativeInput.LowLevelMouse, mouseCallback, module, 0);
        if (mouseHook == 0)
        {
            error = $"No se pudo detectar el mouse (error {Marshal.GetLastWin32Error()}).";
            return false;
        }

        keyboardHook = NativeInput.SetWindowsHookEx(NativeInput.LowLevelKeyboard, keyboardCallback, module, 0);
        if (keyboardHook == 0)
        {
            error = $"No se pudo detectar el teclado (error {Marshal.GetLastWin32Error()}).";
            Dispose();
            return false;
        }

        if (!NativeInput.TryGetLastInputTick(out lastSystemTick))
        {
            error = "Windows no pudo consultar la inactividad de la sesión.";
            Dispose();
            return false;
        }

        long now = Environment.TickCount64;
        lastRealInput = now - ElapsedFromInputTick(now, lastSystemTick);
        error = null;
        return true;
    }

    internal void RestartWait(long now)
    {
        lastRealInput = now;
    }

    internal bool TryReadIdle(long now, out long idleMilliseconds)
    {
        idleMilliseconds = Math.Max(0, now - lastRealInput);
        if (!NativeInput.TryGetLastInputTick(out uint systemTick))
        {
            return false;
        }

        if (systemTick != lastSystemTick)
        {
            lastSystemTick = systemTick;
            if (Array.IndexOf(ignoredTicks, systemTick, 0, ignoredCount) < 0)
            {
                long reportedInput = now - ElapsedFromInputTick(now, systemTick);
                lastRealInput = Math.Max(lastRealInput, reportedInput);
                idleMilliseconds = now - lastRealInput;
            }
        }

        return true;
    }

    internal void RememberInjectedTick(uint tick)
    {
        ignoredTicks[nextIgnoredTick] = tick;
        nextIgnoredTick = (nextIgnoredTick + 1) % ignoredTicks.Length;
        ignoredCount = Math.Min(ignoredCount + 1, ignoredTicks.Length);
    }

    internal static uint ElapsedFromInputTick(long now, uint inputTick)
    {
        // LASTINPUTINFO uses a wrapping 32-bit clock and can briefly be ahead of the sample.
        uint elapsed = unchecked((uint)now - inputTick);
        return elapsed >= uint.MaxValue - 1000 ? 0 : elapsed;
    }

    private nint OnMouse(int code, nint message, nint data)
    {
        if (code == 0)
        {
            var input = Marshal.PtrToStructure<NativeInput.MouseHookData>(data);

            // Synthetic input can update GetLastInputInfo. Its marker/flag keeps it
            // from counting as physical activity or stopping its own movement loop.
            if (input.ExtraInfo == NativeInput.OwnInputMarker || (input.Flags & NativeInput.MouseInjected) != 0)
            {
                RememberInjectedTick(input.Time);
            }
            else
            {
                RecordPhysicalInput();
            }
        }

        return NativeInput.CallNextHookEx(0, code, message, data);
    }

    private nint OnKeyboard(int code, nint message, nint data)
    {
        if (code == 0)
        {
            var input = Marshal.PtrToStructure<NativeInput.KeyboardHookData>(data);
            if ((input.Flags & NativeInput.KeyboardInjected) != 0)
            {
                RememberInjectedTick(input.Time);
            }
            else
            {
                RecordPhysicalInput();
            }
        }

        return NativeInput.CallNextHookEx(0, code, message, data);
    }

    private void RecordPhysicalInput()
    {
        // The hooks and movement timer run on the same message loop. Keep the callback
        // short and let the timer observe the version before any further injection.
        lastRealInput = Environment.TickCount64;
        PhysicalInputVersion++;
    }

    public void Dispose()
    {
        if (keyboardHook != 0)
        {
            NativeInput.UnhookWindowsHookEx(keyboardHook);
            keyboardHook = 0;
        }

        if (mouseHook != 0)
        {
            NativeInput.UnhookWindowsHookEx(mouseHook);
            mouseHook = 0;
        }
    }
}
