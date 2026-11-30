using System.Runtime.InteropServices;
using MouseBinder.Models;

namespace MouseBinder.Services;

internal static class InputSelfTest
{
    internal static bool Run()
    {
        try
        {
            using var context = new SelfTestContext();
            Application.Run(context);
            return context.Succeeded;
        }
        catch
        {
            return false;
        }
    }

    private sealed class SelfTestContext : ApplicationContext
    {
        private readonly NativeMethods.HookProcedure _keyboardCallback;
        private readonly GlobalInputBinding _binding;
        private readonly System.Windows.Forms.Timer _timer;
        private readonly HashSet<(ushort Key, bool Down)> _observedEvents = [];
        private nint _keyboardHook;
        private int _ticks;
        private int _testPass;
        private bool _inputSent;

        internal SelfTestContext()
        {
            _keyboardCallback = KeyboardHookCallback;
            _keyboardHook = NativeMethods.SetWindowsHookEx(
                NativeMethods.WH_KEYBOARD_LL,
                _keyboardCallback,
                NativeMethods.GetModuleHandle(null),
                0);

            if (_keyboardHook == nint.Zero)
            {
                throw new InvalidOperationException("Self-test keyboard hook failed.");
            }

            _binding = new GlobalInputBinding();
            _binding.Apply(
                new BindingSettings
                {
                    Source = InputSource.MouseBack,
                    Target = KeyboardShortcut.DefaultTarget,
                    Enabled = true,
                    SuppressOriginal = true
                });

            _timer = new System.Windows.Forms.Timer { Interval = 50 };
            _timer.Tick += TimerOnTick;
            _timer.Start();
        }

        internal bool Succeeded { get; private set; }

        private void TimerOnTick(object? sender, EventArgs eventArgs)
        {
            _ticks++;

            if (!_inputSent)
            {
                _inputSent = true;
                var mouseInputs = new[]
                {
                    CreateMouseInput(NativeMethods.MOUSEEVENTF_XDOWN),
                    CreateMouseInput(NativeMethods.MOUSEEVENTF_XUP)
                };

                var sent = NativeMethods.SendInput(
                    (uint)mouseInputs.Length,
                    mouseInputs,
                    Marshal.SizeOf<NativeMethods.Input>());
                if (sent != mouseInputs.Length)
                {
                    ExitThread();
                }

                return;
            }

            Succeeded =
                _observedEvents.Contains((NativeMethods.VK_LSHIFT, true)) &&
                _observedEvents.Contains(((ushort)Keys.F13, true)) &&
                _observedEvents.Contains(((ushort)Keys.F13, false)) &&
                _observedEvents.Contains((NativeMethods.VK_LSHIFT, false));

            if (Succeeded && _testPass == 0)
            {
                _binding.RefreshHooks();
                _observedEvents.Clear();
                _inputSent = false;
                _testPass++;
                Succeeded = false;
                return;
            }

            if (Succeeded || _ticks >= 40)
            {
                ExitThread();
            }
        }

        private nint KeyboardHookCallback(int nCode, nint wParam, nint lParam)
        {
            if (nCode >= 0)
            {
                var data =
                    Marshal.PtrToStructure<NativeMethods.KeyboardLowLevelHookData>(lParam);
                if (data.ExtraInfo == NativeMethods.MouseBinderInputTag)
                {
                    var isDown =
                        wParam == NativeMethods.WM_KEYDOWN ||
                        wParam == NativeMethods.WM_SYSKEYDOWN;
                    var isUp =
                        wParam == NativeMethods.WM_KEYUP ||
                        wParam == NativeMethods.WM_SYSKEYUP;

                    if (isDown || isUp)
                    {
                        _observedEvents.Add(((ushort)data.VirtualKeyCode, isDown));
                    }
                }
            }

            return NativeMethods.CallNextHookEx(_keyboardHook, nCode, wParam, lParam);
        }

        private static NativeMethods.Input CreateMouseInput(uint flags) =>
            new()
            {
                Type = NativeMethods.INPUT_MOUSE,
                Data = new NativeMethods.InputUnion
                {
                    Mouse = new NativeMethods.MouseInput
                    {
                        MouseData = NativeMethods.XBUTTON1,
                        Flags = flags
                    }
                }
            };

        protected override void ExitThreadCore()
        {
            _timer.Stop();
            base.ExitThreadCore();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _timer.Dispose();
                _binding.Dispose();

                if (_keyboardHook != nint.Zero)
                {
                    NativeMethods.UnhookWindowsHookEx(_keyboardHook);
                    _keyboardHook = nint.Zero;
                }
            }

            base.Dispose(disposing);
        }
    }
}
