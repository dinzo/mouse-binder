using MouseBinder.Models;
using MouseBinder.UI;

namespace MouseBinder.Services;

internal sealed class MouseBinderApplicationContext : ApplicationContext
{
    private readonly SettingsStore _settingsStore = new();
    private readonly GlobalInputBinding _binding;
    private readonly MainForm _mainForm;
    private readonly NotifyIcon _notifyIcon;
    private readonly ToolStripMenuItem _enabledMenuItem;
    private BindingSettings _settings;
    private bool _disposed;

    internal MouseBinderApplicationContext(bool startMinimized)
    {
        var loaded = _settingsStore.Load();
        _settings = loaded.Settings;
        _settings.StartWithWindows = StartupManager.IsEnabledForCurrentExecutable();

        _binding = new GlobalInputBinding();
        _binding.Apply(_settings);

        _mainForm = new MainForm(_settings, ApplySettings);

        _enabledMenuItem = new ToolStripMenuItem("Enabled")
        {
            Checked = _settings.Enabled,
            CheckOnClick = true
        };
        _enabledMenuItem.CheckedChanged += EnabledMenuItemOnCheckedChanged;

        var menu = new ContextMenuStrip();
        menu.Items.Add("Open settings", null, (_, _) => ShowSettings());
        menu.Items.Add(_enabledMenuItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) => ExitApplication());

        _notifyIcon = new NotifyIcon
        {
            Text = BuildTrayText(),
            Icon = AppIcon.Current,
            Visible = true,
            ContextMenuStrip = menu
        };
        _notifyIcon.DoubleClick += (_, _) => ShowSettings();
        _binding.ActivationChanged += BindingOnActivationChanged;

        if (!string.IsNullOrWhiteSpace(loaded.Warning))
        {
            _notifyIcon.ShowBalloonTip(
                5000,
                "Mouse Binder settings",
                loaded.Warning,
                ToolTipIcon.Warning);
        }

        if (loaded.IsFirstRun || !startMinimized)
        {
            ShowSettings();
        }
    }

    private void ShowSettings()
    {
        if (_mainForm.Visible)
        {
            _mainForm.Activate();
            return;
        }

        _mainForm.LoadSettings(_settings);
        _mainForm.Show();
        _mainForm.WindowState = FormWindowState.Normal;
        _mainForm.Activate();
    }

    private void ApplySettings(BindingSettings settings)
    {
        try
        {
            StartupManager.SetEnabled(settings.StartWithWindows);
            _settingsStore.Save(settings);
            _settings = settings.Copy();
            _binding.Apply(_settings);
            _enabledMenuItem.CheckedChanged -= EnabledMenuItemOnCheckedChanged;
            _enabledMenuItem.Checked = _settings.Enabled;
            _enabledMenuItem.CheckedChanged += EnabledMenuItemOnCheckedChanged;
            _notifyIcon.Text = BuildTrayText();
        }
        catch (Exception exception)
        {
            MessageBox.Show(
                $"The settings could not be saved.\n\n{exception.Message}",
                "Mouse Binder",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            throw;
        }
    }

    private void EnabledMenuItemOnCheckedChanged(object? sender, EventArgs eventArgs)
    {
        var updated = _settings.Copy();
        updated.Enabled = _enabledMenuItem.Checked;

        try
        {
            ApplySettings(updated);
            _mainForm.LoadSettings(_settings);
        }
        catch
        {
            _enabledMenuItem.CheckedChanged -= EnabledMenuItemOnCheckedChanged;
            _enabledMenuItem.Checked = _settings.Enabled;
            _enabledMenuItem.CheckedChanged += EnabledMenuItemOnCheckedChanged;
        }
    }

    private void BindingOnActivationChanged(object? sender, bool active)
    {
        _notifyIcon.Text = active ? "Mouse Binder — active" : BuildTrayText();
        _mainForm.SetActiveState(active);
    }

    private string BuildTrayText() =>
        _settings.Enabled ? "Mouse Binder — listening" : "Mouse Binder — disabled";

    private void ExitApplication()
    {
        _mainForm.AllowClose();
        _mainForm.Close();
        ExitThread();
    }

    protected override void ExitThreadCore()
    {
        Dispose();
        base.ExitThreadCore();
    }

    protected override void Dispose(bool disposing)
    {
        if (!_disposed && disposing)
        {
            _disposed = true;
            _binding.Dispose();
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
            _mainForm.Dispose();
        }

        base.Dispose(disposing);
    }
}
