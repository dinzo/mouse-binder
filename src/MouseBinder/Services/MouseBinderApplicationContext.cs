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
    private readonly System.Windows.Forms.Timer? _startupHookRefreshTimer;
    private BindingSettings _settings;
    private int _startupRefreshNumber;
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

        if (startMinimized)
        {
            _startupHookRefreshTimer = new System.Windows.Forms.Timer
            {
                Interval = 10_000
            };
            _startupHookRefreshTimer.Tick += StartupHookRefreshTimerOnTick;
            _startupHookRefreshTimer.Start();
        }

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
            _binding.RefreshHooks();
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

    private void StartupHookRefreshTimerOnTick(object? sender, EventArgs eventArgs)
    {
        // Login programs do not start in a deterministic order. Reinstalling our
        // hooks after startup keeps Mouse Binder ahead of mouse-vendor software
        // that launches later and would otherwise consume Mouse4 first.
        try
        {
            _binding.RefreshHooks();
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine(
                $"The startup hook refresh failed: {exception.Message}");
        }

        _startupRefreshNumber++;
        switch (_startupRefreshNumber)
        {
            case 1:
                _startupHookRefreshTimer!.Interval = 20_000;
                break;
            case 2:
                _startupHookRefreshTimer!.Interval = 30_000;
                break;
            default:
                _startupHookRefreshTimer!.Stop();
                break;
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
            _startupHookRefreshTimer?.Stop();
            _startupHookRefreshTimer?.Dispose();
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
            _mainForm.Dispose();
        }

        base.Dispose(disposing);
    }
}
