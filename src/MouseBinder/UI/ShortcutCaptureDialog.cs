using System.ComponentModel;
using System.Runtime.InteropServices;
using MouseBinder.Models;

namespace MouseBinder.UI;

internal sealed class ShortcutCaptureDialog : Form
{
    private readonly Label _shortcutLabel;
    private readonly NativeMethods.HookProcedure _keyboardCallback;
    private readonly HashSet<ushort> _pressedKeys = [];
    private readonly List<ushort> _capturedKeys = [];
    private nint _keyboardHook;
    private bool _hasTooManyKeys;

    internal ShortcutCaptureDialog()
    {
        Text = "Record shortcut";
        ClientSize = new Size(430, 185);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Segoe UI", 9F);

        var title = new Label
        {
            Text = "Press and release the Flow shortcut",
            Font = new Font(Font, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(24, 22)
        };

        var hint = new Label
        {
            Text = "Up to three keys. Modifier-only shortcuts such as Ctrl + Win are supported.",
            AutoSize = false,
            Size = new Size(380, 36),
            Location = new Point(24, 52)
        };

        _shortcutLabel = new Label
        {
            Text = "Waiting for keys…",
            BorderStyle = BorderStyle.FixedSingle,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI Semibold", 11F),
            Size = new Size(380, 42),
            Location = new Point(24, 92)
        };

        var cancelButton = new Button
        {
            Text = "Cancel",
            DialogResult = DialogResult.Cancel,
            Size = new Size(88, 30),
            Location = new Point(316, 145)
        };

        Controls.AddRange([title, hint, _shortcutLabel, cancelButton]);
        CancelButton = cancelButton;
        _keyboardCallback = KeyboardHookCallback;
    }

    internal KeyboardShortcut? CapturedShortcut { get; private set; }

    protected override void OnShown(EventArgs eventArgs)
    {
        base.OnShown(eventArgs);
        _keyboardHook = NativeMethods.SetWindowsHookEx(
            NativeMethods.WH_KEYBOARD_LL,
            _keyboardCallback,
            NativeMethods.GetModuleHandle(null),
            0);

        if (_keyboardHook == nint.Zero)
        {
            var exception = new Win32Exception(Marshal.GetLastWin32Error());
            MessageBox.Show(
                $"Shortcut recording could not start.\n\n{exception.Message}",
                "Mouse Binder",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            DialogResult = DialogResult.Cancel;
            Close();
        }
    }

    private nint KeyboardHookCallback(int nCode, nint wParam, nint lParam)
    {
        if (nCode < 0)
        {
            return NativeMethods.CallNextHookEx(_keyboardHook, nCode, wParam, lParam);
        }

        var data = Marshal.PtrToStructure<NativeMethods.KeyboardLowLevelHookData>(lParam);
        var virtualKey = (ushort)data.VirtualKeyCode;
        var isDown = wParam == NativeMethods.WM_KEYDOWN || wParam == NativeMethods.WM_SYSKEYDOWN;
        var isUp = wParam == NativeMethods.WM_KEYUP || wParam == NativeMethods.WM_SYSKEYUP;

        if (!isDown && !isUp)
        {
            return NativeMethods.CallNextHookEx(_keyboardHook, nCode, wParam, lParam);
        }

        if (isDown && _pressedKeys.Add(virtualKey))
        {
            if (!_capturedKeys.Contains(virtualKey))
            {
                _capturedKeys.Add(virtualKey);
            }

            _hasTooManyKeys = _capturedKeys.Count > 3;
            UpdateShortcutLabel();
        }
        else if (isUp)
        {
            _pressedKeys.Remove(virtualKey);
            if (_pressedKeys.Count == 0 && _capturedKeys.Count > 0)
            {
                BeginInvoke(FinishCapture);
            }
        }

        // Recording must not launch Start, menus, or other global actions.
        return (nint)1;
    }

    private void UpdateShortcutLabel()
    {
        _shortcutLabel.Text = _hasTooManyKeys
            ? "Too many keys — release and try again"
            : string.Join(" + ", _capturedKeys.Select(KeyboardShortcut.GetFriendlyName));
        _shortcutLabel.ForeColor = _hasTooManyKeys ? Color.Firebrick : SystemColors.ControlText;
    }

    private void FinishCapture()
    {
        if (_hasTooManyKeys)
        {
            _capturedKeys.Clear();
            _hasTooManyKeys = false;
            _shortcutLabel.Text = "Waiting for keys…";
            _shortcutLabel.ForeColor = SystemColors.ControlText;
            return;
        }

        CapturedShortcut = new KeyboardShortcut(_capturedKeys);
        DialogResult = DialogResult.OK;
        Close();
    }

    protected override void Dispose(bool disposing)
    {
        if (_keyboardHook != nint.Zero)
        {
            NativeMethods.UnhookWindowsHookEx(_keyboardHook);
            _keyboardHook = nint.Zero;
        }

        base.Dispose(disposing);
    }
}

