namespace MouseBinder.Models;

internal enum InputSource
{
    MouseBack,
    MouseForward,
    BrowserBackKey,
    BrowserForwardKey
}

internal sealed class BindingSettings
{
    public bool Enabled { get; set; } = true;

    public bool SuppressOriginal { get; set; } = true;

    public bool StartWithWindows { get; set; }

    public InputSource Source { get; set; } = InputSource.MouseBack;

    public KeyboardShortcut Target { get; set; } = KeyboardShortcut.DefaultTarget;

    public BindingSettings Copy() =>
        new()
        {
            Enabled = Enabled,
            SuppressOriginal = SuppressOriginal,
            StartWithWindows = StartWithWindows,
            Source = Source,
            Target = Target.Copy()
        };
}
