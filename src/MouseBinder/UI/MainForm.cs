using MouseBinder.Models;

namespace MouseBinder.UI;

internal sealed class MainForm : Form
{
    private readonly Action<BindingSettings> _applySettings;
    private readonly CheckBox _enabledCheckBox;
    private readonly ComboBox _sourceComboBox;
    private readonly TextBox _shortcutTextBox;
    private readonly CheckBox _suppressCheckBox;
    private readonly CheckBox _startupCheckBox;
    private readonly Label _statusLabel;
    private KeyboardShortcut _shortcut = KeyboardShortcut.DefaultTarget;
    private bool _allowClose;

    internal MainForm(BindingSettings settings, Action<BindingSettings> applySettings)
    {
        _applySettings = applySettings;

        Text = "Mouse Binder";
        ClientSize = new Size(590, 470);
        MinimumSize = new Size(606, 509);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9F);
        Icon = AppIcon.Current;

        var header = new Label
        {
            Text = "Mouse Binder",
            Font = new Font("Segoe UI Semibold", 18F),
            AutoSize = true,
            Location = new Point(28, 22)
        };

        var subheader = new Label
        {
            Text = "Replace a global mouse action with a Wispr Flow keyboard shortcut.",
            ForeColor = SystemColors.GrayText,
            AutoSize = true,
            Location = new Point(31, 59)
        };

        var divider = new Label
        {
            BorderStyle = BorderStyle.Fixed3D,
            AutoSize = false,
            Height = 2,
            Width = 530,
            Location = new Point(30, 88)
        };

        _enabledCheckBox = new CheckBox
        {
            Text = "Enable global binding",
            AutoSize = true,
            Font = new Font(Font, FontStyle.Bold),
            Location = new Point(33, 108)
        };

        var sourceLabel = CreateFieldLabel("Source input", 146);
        _sourceComboBox = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Location = new Point(170, 142),
            Size = new Size(388, 30)
        };
        _sourceComboBox.Items.AddRange(
        [
            new SourceOption(InputSource.MouseBack, "Mouse Back / Mouse 4 (XButton1)"),
            new SourceOption(InputSource.MouseForward, "Mouse Forward / Mouse 5 (XButton2)"),
            new SourceOption(InputSource.BrowserBackKey, "Browser Back key (emitted by mouse software)"),
            new SourceOption(InputSource.BrowserForwardKey, "Browser Forward key (emitted by mouse software)")
        ]);

        var targetLabel = CreateFieldLabel("Target shortcut", 193);
        _shortcutTextBox = new TextBox
        {
            ReadOnly = true,
            Location = new Point(170, 189),
            Size = new Size(174, 29),
            TabStop = false
        };
        var recordButton = new Button
        {
            Text = "Record…",
            Location = new Point(352, 187),
            Size = new Size(72, 31)
        };
        recordButton.Click += (_, _) => RecordShortcut();
        var shiftF13Button = new Button
        {
            Text = "Shift+F13",
            Location = new Point(430, 187),
            Size = new Size(72, 31)
        };
        shiftF13Button.Click += (_, _) =>
        {
            _shortcut = KeyboardShortcut.DefaultTarget;
            UpdateShortcutText();
        };
        var clearButton = new Button
        {
            Text = "Clear",
            Location = new Point(508, 187),
            Size = new Size(50, 31)
        };
        clearButton.Click += (_, _) =>
        {
            _shortcut = new KeyboardShortcut();
            UpdateShortcutText();
        };

        var behaviorGroup = new GroupBox
        {
            Text = "Behavior",
            Location = new Point(30, 239),
            Size = new Size(528, 104)
        };
        _suppressCheckBox = new CheckBox
        {
            Text = "Block the original Back/Forward action",
            AutoSize = true,
            Location = new Point(16, 28)
        };
        _startupCheckBox = new CheckBox
        {
            Text = "Start Mouse Binder with Windows (minimized to tray)",
            AutoSize = true,
            Location = new Point(16, 60)
        };
        behaviorGroup.Controls.AddRange([_suppressCheckBox, _startupCheckBox]);

        _statusLabel = new Label
        {
            AutoSize = false,
            Location = new Point(31, 360),
            Size = new Size(527, 38),
            BorderStyle = BorderStyle.FixedSingle,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(10, 0, 0, 0)
        };

        var saveButton = new Button
        {
            Text = "Save and apply",
            Size = new Size(118, 34),
            Location = new Point(440, 414)
        };
        saveButton.Click += (_, _) => SaveAndApply();

        var hideButton = new Button
        {
            Text = "Hide to tray",
            Size = new Size(105, 34),
            Location = new Point(327, 414)
        };
        hideButton.Click += (_, _) => Hide();

        Controls.AddRange(
        [
            header,
            subheader,
            divider,
            _enabledCheckBox,
            sourceLabel,
            _sourceComboBox,
            targetLabel,
            _shortcutTextBox,
            recordButton,
            shiftF13Button,
            clearButton,
            behaviorGroup,
            _statusLabel,
            hideButton,
            saveButton
        ]);

        LoadSettings(settings);
    }

    internal void LoadSettings(BindingSettings settings)
    {
        _enabledCheckBox.Checked = settings.Enabled;
        _suppressCheckBox.Checked = settings.SuppressOriginal;
        _startupCheckBox.Checked = settings.StartWithWindows;
        _shortcut = settings.Target.Copy();

        for (var index = 0; index < _sourceComboBox.Items.Count; index++)
        {
            if (_sourceComboBox.Items[index] is SourceOption option &&
                option.Source == settings.Source)
            {
                _sourceComboBox.SelectedIndex = index;
                break;
            }
        }

        UpdateShortcutText();
        UpdateStatus(active: false);
    }

    internal void SetActiveState(bool active)
    {
        if (!IsDisposed)
        {
            UpdateStatus(active);
        }
    }

    internal void AllowClose() => _allowClose = true;

    private Label CreateFieldLabel(string text, int top) =>
        new()
        {
            Text = text,
            AutoSize = true,
            Location = new Point(31, top + 4)
        };

    private void RecordShortcut()
    {
        using var dialog = new ShortcutCaptureDialog();
        if (dialog.ShowDialog(this) == DialogResult.OK && dialog.CapturedShortcut is not null)
        {
            _shortcut = dialog.CapturedShortcut;
            UpdateShortcutText();
        }
    }

    private void UpdateShortcutText()
    {
        _shortcutTextBox.Text = _shortcut.ToString();
    }

    private void SaveAndApply()
    {
        if (_sourceComboBox.SelectedItem is not SourceOption source)
        {
            MessageBox.Show(
                "Choose a source input.",
                "Mouse Binder",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        var settings = new BindingSettings
        {
            Enabled = _enabledCheckBox.Checked,
            SuppressOriginal = _suppressCheckBox.Checked,
            StartWithWindows = _startupCheckBox.Checked,
            Source = source.Source,
            Target = _shortcut.Copy()
        };

        try
        {
            _applySettings(settings);
            UpdateStatus(active: false);
        }
        catch
        {
            // The application context already displayed the actionable error.
        }
    }

    private void UpdateStatus(bool active)
    {
        if (!_enabledCheckBox.Checked)
        {
            _statusLabel.Text = "●  Disabled";
            _statusLabel.ForeColor = SystemColors.GrayText;
        }
        else if (active)
        {
            _statusLabel.Text = "●  Active — holding the target shortcut";
            _statusLabel.ForeColor = Color.ForestGreen;
        }
        else
        {
            _statusLabel.Text = _shortcut.IsEmpty
                ? "●  Listening — the source action will be blocked"
                : $"●  Listening — ready to send {_shortcut}";
            _statusLabel.ForeColor = Color.ForestGreen;
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs eventArgs)
    {
        if (!_allowClose && eventArgs.CloseReason == CloseReason.UserClosing)
        {
            eventArgs.Cancel = true;
            Hide();
            return;
        }

        base.OnFormClosing(eventArgs);
    }

    private sealed record SourceOption(InputSource Source, string Label)
    {
        public override string ToString() => Label;
    }
}
