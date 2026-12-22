namespace IdlePulse;

internal sealed class SettingsForm : Form
{
    private readonly NumericUpDown idleSeconds = new()
    {
        Minimum = AppSettings.MinIdleSeconds,
        Maximum = AppSettings.MaxIdleSeconds,
        Width = 86,
        Anchor = AnchorStyles.Left,
        TextAlign = HorizontalAlignment.Right,
        AccessibleName = "Inactividad en segundos"
    };

    private readonly TrackBar randomness = Slider("Aleatoriedad", 0, AppSettings.MaxRandomness);
    private readonly TrackBar amplitude = Slider("Amplitud máxima", AppSettings.MinAmplitude, AppSettings.MaxAmplitude);
    private readonly TrackBar interval = Slider("Intervalo de movimiento", AppSettings.MinInterval / AppSettings.IntervalStep,
        AppSettings.MaxInterval / AppSettings.IntervalStep);

    private readonly CheckBox smoothMovement = new()
    {
        Text = "Desplazamiento suave",
        AutoSize = true,
        Anchor = AnchorStyles.Left
    };

    private readonly Label status = new()
    {
        AutoSize = false,
        Dock = DockStyle.Fill,
        TextAlign = ContentAlignment.MiddleLeft,
        AccessibleName = "Estado de IdlePulse"
    };

    private readonly Label feedback = new()
    {
        AutoSize = false,
        Dock = DockStyle.Fill,
        TextAlign = ContentAlignment.MiddleLeft
    };

    internal SettingsForm(AppSettings settings, Icon icon)
    {
        SuspendLayout();
        Text = "IdlePulse";
        Icon = icon;
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(520, 398);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        MinimizeBox = true;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterScreen;

        idleSeconds.Value = settings.IdleSeconds;
        randomness.Value = settings.Randomness;
        amplitude.Value = settings.Amplitude;
        interval.Value = settings.IntervalMilliseconds / AppSettings.IntervalStep;
        smoothMovement.Checked = settings.SmoothMovement;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(22, 15, 22, 10),
            ColumnCount = 1,
            RowCount = 8
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        foreach (int height in new[] { 53, 39, 49, 49, 49, 36, 45, 45 })
        {
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, height));
        }

        layout.Controls.Add(status, 0, 0);
        var duration = new FlowLayoutPanel
        {
            Anchor = AnchorStyles.Left | AnchorStyles.Right,
            Height = 28,
            WrapContents = false
        };
        duration.Controls.Add(idleSeconds);
        duration.Controls.Add(new Label { Text = "s", AutoSize = true, Margin = new Padding(3, 7, 0, 0) });
        layout.Controls.Add(SettingRow("Inactividad", duration), 0, 1);
        layout.Controls.Add(SettingRow("Aleatoriedad", randomness, ValueLabel(randomness, value => $"{value} %")), 0, 2);
        layout.Controls.Add(SettingRow("Amplitud máxima", amplitude, ValueLabel(amplitude, value => $"{value} px")), 0, 3);
        layout.Controls.Add(SettingRow("Intervalo", interval,
            ValueLabel(interval, value => $"{value * AppSettings.IntervalStep} ms")), 0, 4);
        layout.Controls.Add(smoothMovement, 0, 5);

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false
        };
        var save = new Button { Text = "Guardar", AutoSize = true, MinimumSize = new Size(94, 32) };
        var test = new Button { Text = "Probar ahora", AutoSize = true, MinimumSize = new Size(108, 32) };
        save.Click += (_, _) => SaveRequested?.Invoke(ReadSettings());
        test.Click += (_, _) =>
        {
            SetFeedback("");
            PreviewRequested?.Invoke(ReadSettings());
        };
        buttons.Controls.Add(save);
        buttons.Controls.Add(test);
        layout.Controls.Add(buttons, 0, 6);
        layout.Controls.Add(feedback, 0, 7);
        Controls.Add(layout);
        ResumeLayout();
    }

    internal event Action<AppSettings>? SaveRequested;
    internal event Action<AppSettings>? PreviewRequested;

    internal void UpdateStatus(string text, string? error)
    {
        status.Text = error is null ? text : $"{text} · {error}";
    }

    internal void SetFeedback(string text)
    {
        feedback.Text = text;
    }

    internal void ShowConfiguration()
    {
        WindowState = FormWindowState.Normal;
        ShowInTaskbar = true;
        Show();
        BringToFront();
        Activate();
    }

    private void HideToTray()
    {
        Hide();
        ShowInTaskbar = false;
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (WindowState == FormWindowState.Minimized)
        {
            HideToTray();
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            HideToTray();
        }

        base.OnFormClosing(e);
    }

    private AppSettings ReadSettings()
    {
        return new AppSettings
        {
            IdleSeconds = (int)idleSeconds.Value,
            Randomness = randomness.Value,
            Amplitude = amplitude.Value,
            IntervalMilliseconds = interval.Value * AppSettings.IntervalStep,
            SmoothMovement = smoothMovement.Checked
        };
    }

    private static TrackBar Slider(string accessibleName, int min, int max)
    {
        return new TrackBar
        {
            AccessibleName = accessibleName,
            Minimum = min,
            Maximum = max,
            TickStyle = TickStyle.None,
            Dock = DockStyle.Fill,
            AutoSize = false,
            LargeChange = Math.Min(10, Math.Max(1, (max - min) / 4))
        };
    }

    private static Label ValueLabel(TrackBar scale, Func<int, string> formatValue)
    {
        var label = new Label { Text = formatValue(scale.Value), AutoSize = true };
        scale.ValueChanged += (_, _) => label.Text = formatValue(scale.Value);
        return label;
    }

    private static TableLayoutPanel SettingRow(string name, Control control, Label? value = null)
    {
        var row = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Margin = Padding.Empty,
            ColumnCount = 3,
            RowCount = 1
        };
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 146));
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 72));
        row.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        row.Controls.Add(new Label { Text = name, AutoSize = true, Anchor = AnchorStyles.Left }, 0, 0);
        row.Controls.Add(control, 1, 0);
        if (value is not null)
        {
            value.Anchor = AnchorStyles.Left;
            row.Controls.Add(value, 2, 0);
        }

        return row;
    }
}
