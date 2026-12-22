namespace IdlePulse;

internal sealed class TrayContext : ApplicationContext
{
    private readonly SettingsStore store = new();
    private readonly MovementController controller;
    private readonly System.Windows.Forms.Timer timer;
    private readonly NotifyIcon tray;
    private readonly Icon trayIcon;
    private readonly ContextMenuStrip menu;
    private readonly ToolStripMenuItem pauseItem;
    private AppSettings settings;
    private SettingsForm? form;
    private bool disposed;

    internal TrayContext(EventWaitHandle openSettings)
    {
        settings = store.Load();
        controller = new MovementController(settings);

        using (var iconStream = typeof(TrayContext).Assembly.GetManifestResourceStream("IdlePulse.TrayIcon"))
        {
            trayIcon = iconStream is null
                ? (Icon)SystemIcons.Application.Clone()
                : new Icon(iconStream, SystemInformation.SmallIconSize);
        }
        pauseItem = new ToolStripMenuItem("Pausar", null, (_, _) => controller.TogglePause());
        menu = new ContextMenuStrip();
        menu.Items.Add(new ToolStripMenuItem("Abrir configuración", null, (_, _) => OpenSettings()));
        menu.Items.Add(pauseItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(new ToolStripMenuItem("Salir", null, (_, _) => ExitThread()));

        tray = new NotifyIcon
        {
            Icon = trayIcon,
            ContextMenuStrip = menu,
            Text = "IdlePulse · Esperando",
            Visible = true
        };

        tray.MouseDoubleClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left)
            {
                OpenSettings();
            }
        };

        timer = new System.Windows.Forms.Timer { Interval = 100 };
        timer.Tick += (_, _) =>
        {
            if (openSettings.WaitOne(0))
            {
                OpenSettings();
            }

            controller.Update();
        };
        controller.StatusChanged += UpdateStatus;
        controller.Start();
        UpdateStatus();
        timer.Start();
    }

    internal void OpenSettings()
    {
        if (form is null || form.IsDisposed)
        {
            form = new SettingsForm(settings, trayIcon);
            form.SaveRequested += Save;
            form.PreviewRequested += controller.Preview;
        }

        UpdateStatus();
        form.ShowConfiguration();
    }

    private void Save(AppSettings updated)
    {
        if (!store.TrySave(updated))
        {
            form?.SetFeedback("No se pudo guardar junto a la aplicación ni en %APPDATA%.");
            return;
        }

        settings = updated;
        controller.ApplySettings(updated);
        form?.SetFeedback("Configuración guardada.");
    }

    private void UpdateStatus()
    {
        string title = controller.State switch
        {
            MovementState.Waiting => "Esperando",
            MovementState.Moving => "Inactivo / Moviendo",
            MovementState.Testing => "Moviendo / Prueba",
            MovementState.Paused or MovementState.Faulted => "Pausado",
            _ => throw new InvalidOperationException()
        };

        bool paused = controller.State is MovementState.Paused or MovementState.Faulted;
        pauseItem.Text = paused ? "Reanudar" : "Pausar";
        tray.Text = $"IdlePulse · {title}";
        form?.UpdateStatus(title, controller.Error);

        timer.Interval = controller.State switch
        {
            MovementState.Moving or MovementState.Testing => 25,
            MovementState.Paused or MovementState.Faulted => 250,
            _ => 100
        };
    }

    protected override void ExitThreadCore()
    {
        ReleaseResources();
        base.ExitThreadCore();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            ReleaseResources();
        }

        base.Dispose(disposing);
    }

    private void ReleaseResources()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        timer.Dispose();
        controller.StatusChanged -= UpdateStatus;
        controller.Dispose();
        tray.Visible = false;
        tray.Dispose();
        form?.Dispose();
        menu.Dispose();
        trayIcon.Dispose();
    }
}
