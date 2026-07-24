using MouseBinder.Services;

namespace MouseBinder;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        ApplicationConfiguration.Initialize();

        if (args.Any(
                argument => argument.Equals(
                    "--input-self-test",
                    StringComparison.OrdinalIgnoreCase)))
        {
            return InputSelfTest.Run() ? 0 : 2;
        }

        using var singleInstance = new Mutex(
            initiallyOwned: true,
            name: @"Local\MouseBinder.4F523AD2-6F0B-43F9-A7B2-9A3BE8C632B8",
            createdNew: out var createdNew);

        if (!createdNew)
        {
            MessageBox.Show(
                "Mouse Binder is already running. Open it from the system tray.",
                "Mouse Binder",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return 0;
        }

        var startMinimized = args.Any(
            argument => argument.Equals("--minimized", StringComparison.OrdinalIgnoreCase));

        try
        {
            using var context = new MouseBinderApplicationContext(startMinimized);
            Application.Run(context);
            return 0;
        }
        catch (Exception exception)
        {
            MessageBox.Show(
                $"Mouse Binder could not start.\n\n{exception.Message}",
                "Mouse Binder",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            return 1;
        }
    }
}
