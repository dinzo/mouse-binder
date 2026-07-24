using Microsoft.Win32;

namespace MouseBinder.Services;

internal static class StartupManager
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "MouseBinder";

    internal static bool IsEnabledForCurrentExecutable()
    {
        using var runKey = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: false);
        var command = runKey?.GetValue(ValueName) as string;
        if (string.IsNullOrWhiteSpace(command))
        {
            return false;
        }

        var expectedCommand = $"\"{Application.ExecutablePath}\" --minimized";
        return command.Equals(expectedCommand, StringComparison.OrdinalIgnoreCase);
    }

    internal static void SetEnabled(bool enabled)
    {
        using var runKey = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true)
                           ?? Registry.CurrentUser.CreateSubKey(RunKeyPath, writable: true);

        if (enabled)
        {
            var executablePath = Application.ExecutablePath;
            runKey.SetValue(ValueName, $"\"{executablePath}\" --minimized");
        }
        else
        {
            runKey.DeleteValue(ValueName, throwOnMissingValue: false);
        }
    }
}
