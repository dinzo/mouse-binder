namespace MouseBinder;

internal static class AppIcon
{
    internal static Icon Current { get; } =
        Icon.ExtractAssociatedIcon(Application.ExecutablePath) ??
        SystemIcons.Application;
}
