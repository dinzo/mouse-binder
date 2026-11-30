using System.ComponentModel;
using System.Runtime.InteropServices;
using MouseBinder.Models;

namespace MouseBinder.Services;

internal sealed class GlobalInputBinding : IDisposable
{
    private readonly NativeMethods.HookProcedure _mouseCallback;
    private readonly NativeMethods.HookProcedure _keyboardCallback;
    private nint _mouseHook;
    private nint _keyboardHook;
    private BindingSettings _settings = new();
    private bool _sourceIsDown;
    private bool _targetIsDown;
    private bool _disposed;

    internal GlobalInputBinding()
    {
        NativeMethods.ValidateInputStructureSize();
        _mouseCallback = MouseHookCallback;
        _keyboardCallback = KeyboardHookCallback;
        InstallHooks();
    }

    private void InstallHooks()
    {
        var moduleHandle = NativeMethods.GetModuleHandle(null);
        _mouseHook = NativeMethods.SetWindowsHookEx(
            NativeMethods.WH_MOUSE_LL,
            _mouseCallback,
            moduleHandle,
            0);

        if (_mouseHook == nint.Zero)
        {
            throw new Win32Exception(
                Marshal.GetLastWin32Error(),
                "Windows did not allow the global mouse hook to be installed.");
        }

        _keyboardHook = NativeMethods.SetWindowsHookEx(
            NativeMethods.WH_KEYBOARD_LL,
            _keyboardCallback,
            moduleHandle,
            0);

        if (_keyboardHook == nint.Zero)
        {
            var error = Marshal.GetLastWin32Error();
            NativeMethods.UnhookWindowsHookEx(_mouseHook);
            _mouseHook = nint.Zero;
            throw new Win32Exception(
                error,
                "Windows did not allow the global keyboard hook to be installed.");
        }
    }

    internal event EventHandler<bool>? ActivationChanged;

    internal void Apply(BindingSettings settings)
    {
        ReleaseTarget();
        _sourceIsDown = false;
        _settings = settings.Copy();
    }

    internal void RefreshHooks()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        ReleaseTarget();
        _sourceIsDown = false;
        UninstallHooks();
        InstallHooks();
    }

    private nint MouseHookCallback(int nCode, nint wParam, nint lParam)
    {
        if (nCode >= 0 &&
            _settings.Enabled &&
            TryGetButtonState((int)wParam, out var isDown) &&
            IsMouseSource(_settings.Source, lParam))
        {
            HandleSourceState(isDown);
            if (_settings.SuppressOriginal)
            {
                return (nint)1;
            }
        }

        return NativeMethods.CallNextHookEx(_mouseHook, nCode, wParam, lParam);
    }

    private nint KeyboardHookCallback(int nCode, nint wParam, nint lParam)
    {
        if (nCode >= 0 && _settings.Enabled && IsKeyboardSource(_settings.Source))
        {
            var data = Marshal.PtrToStructure<NativeMethods.KeyboardLowLevelHookData>(lParam);
            var isOwnInput = data.ExtraInfo == NativeMethods.MouseBinderInputTag;
            var targetVirtualKey = _settings.Source == InputSource.BrowserBackKey
                ? NativeMethods.VK_BROWSER_BACK
                : NativeMethods.VK_BROWSER_FORWARD;

            if (!isOwnInput &&
                data.VirtualKeyCode == targetVirtualKey &&
                TryGetKeyState((int)wParam, out var isDown))
            {
                HandleSourceState(isDown);
                if (_settings.SuppressOriginal)
                {
                    return (nint)1;
                }
            }
        }

        return NativeMethods.CallNextHookEx(_keyboardHook, nCode, wParam, lParam);
    }

    private static bool IsMouseSource(InputSource source, nint lParam)
    {
        if (source is not (InputSource.MouseBack or InputSource.MouseForward))
        {
            return false;
        }

        var data = Marshal.PtrToStructure<NativeMethods.MouseLowLevelHookData>(lParam);
        var button = (ushort)(data.MouseData >> 16);
        return button == (source == InputSource.MouseBack
            ? NativeMethods.XBUTTON1
            : NativeMethods.XBUTTON2);
    }

    private static bool IsKeyboardSource(InputSource source) =>
        source is InputSource.BrowserBackKey or InputSource.BrowserForwardKey;

    private static bool TryGetButtonState(int message, out bool isDown)
    {
        switch (message)
        {
            case NativeMethods.WM_XBUTTONDOWN:
            case NativeMethods.WM_NCXBUTTONDOWN:
                isDown = true;
                return true;
            case NativeMethods.WM_XBUTTONUP:
            case NativeMethods.WM_NCXBUTTONUP:
                isDown = false;
                return true;
            default:
                isDown = false;
                return false;
        }
    }

    private static bool TryGetKeyState(int message, out bool isDown)
    {
        switch (message)
        {
            case NativeMethods.WM_KEYDOWN:
            case NativeMethods.WM_SYSKEYDOWN:
                isDown = true;
                return true;
            case NativeMethods.WM_KEYUP:
            case NativeMethods.WM_SYSKEYUP:
                isDown = false;
                return true;
            default:
                isDown = false;
                return false;
        }
    }

    private void HandleSourceState(bool isDown)
    {
        if (isDown == _sourceIsDown)
        {
            return;
        }

        _sourceIsDown = isDown;
        if (isDown)
        {
            PressTarget();
        }
        else
        {
            ReleaseTarget();
        }

        ActivationChanged?.Invoke(this, isDown);
    }

    private void PressTarget()
    {
        if (_targetIsDown || _settings.Target.IsEmpty)
        {
            return;
        }

        SendShortcut(_settings.Target.VirtualKeys, keyUp: false);
        _targetIsDown = true;
    }

    private void ReleaseTarget()
    {
        if (!_targetIsDown)
        {
            return;
        }

        SendShortcut(_settings.Target.VirtualKeys.AsEnumerable().Reverse(), keyUp: true);
        _targetIsDown = false;
    }

    private static void SendShortcut(IEnumerable<ushort> virtualKeys, bool keyUp)
    {
        var inputs = virtualKeys
            .Select(virtualKey => new NativeMethods.Input
            {
                Type = NativeMethods.INPUT_KEYBOARD,
                Data = new NativeMethods.InputUnion
                {
                    Keyboard = new NativeMethods.KeyboardInput
                    {
                        VirtualKey = virtualKey,
                        Flags =
                            (keyUp ? NativeMethods.KEYEVENTF_KEYUP : 0) |
                            (NativeMethods.IsExtendedKey(virtualKey)
                                ? NativeMethods.KEYEVENTF_EXTENDEDKEY
                                : 0),
                        ExtraInfo = NativeMethods.MouseBinderInputTag
                    }
                }
            })
            .ToArray();

        if (inputs.Length == 0)
        {
            return;
        }

        var sent = NativeMethods.SendInput(
            (uint)inputs.Length,
            inputs,
            Marshal.SizeOf<NativeMethods.Input>());

        if (sent != inputs.Length)
        {
            // A later release attempt is still safe, so keep the hook callback fast and non-throwing.
            System.Diagnostics.Debug.WriteLine(
                $"SendInput sent {sent} of {inputs.Length} keyboard events.");
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        ReleaseTarget();
        UninstallHooks();
    }

    private void UninstallHooks()
    {
        if (_mouseHook != nint.Zero)
        {
            NativeMethods.UnhookWindowsHookEx(_mouseHook);
            _mouseHook = nint.Zero;
        }

        if (_keyboardHook != nint.Zero)
        {
            NativeMethods.UnhookWindowsHookEx(_keyboardHook);
            _keyboardHook = nint.Zero;
        }
    }
}
