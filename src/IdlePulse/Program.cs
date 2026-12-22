namespace IdlePulse;

internal static class Program
{
    private const string InstanceName = @"Local\IdlePulse.Desktop";
    private const string OpenSettingsEventName = @"Local\IdlePulse.OpenSettings";

    [STAThread]
    private static void Main(string[] args)
    {
        try
        {
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
            ApplicationConfiguration.Initialize();
            Run(args.Contains("--settings", StringComparer.OrdinalIgnoreCase));
        }
        catch (Exception error)
        {
            MessageBox.Show($"IdlePulse se cerró por un error.\n\n{error.GetType().Name}: {error.Message}",
                "IdlePulse", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static void Run(bool openOnStartup)
    {
        using var instance = new Mutex(true, InstanceName, out bool firstInstance);
        if (!firstInstance)
        {
            ShowExistingSettings();
            return;
        }

        try
        {
            using var openSettings = new EventWaitHandle(false, EventResetMode.AutoReset, OpenSettingsEventName);
            using var context = new TrayContext(openSettings);
            if (openOnStartup)
            {
                context.OpenSettings();
            }

            Application.Run(context);
        }
        finally
        {
            instance.ReleaseMutex();
        }
    }

    private static void ShowExistingSettings()
    {
        // A second launch can reach this point while the first is still initializing.
        long deadline = Environment.TickCount64 + 1000;
        do
        {
            if (EventWaitHandle.TryOpenExisting(OpenSettingsEventName, out var request))
            {
                using (request)
                {
                    request.Set();
                }

                return;
            }

            Thread.Sleep(50);
        }
        while (Environment.TickCount64 < deadline);

        MessageBox.Show("Hay otra instancia de IdlePulse abierta. Si es la versión anterior, cerrala desde "
            + "la bandeja o finalizá IdlePulse.exe en el Administrador de tareas y volvé a abrir esta versión.",
            "IdlePulse", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }
}
