namespace IdlePulse;

internal enum MovementState
{
    Waiting,
    Moving,
    Paused,
    Testing,
    Faulted
}

internal sealed class MovementController(AppSettings settings) : IDisposable
{
    private const int PreviewMilliseconds = 8000;
    private readonly InputMonitor input = new();
    private AppSettings savedSettings = settings;
    private AppSettings movementSettings = settings;
    private CursorMotion? motion;
    private Rectangle desktop;
    private long activityAtStart;
    private long nextMove;
    private long previewEnds;
    private bool returnToPause;

    internal event Action? StatusChanged;
    internal MovementState State { get; private set; } = MovementState.Waiting;
    internal string? Error { get; private set; }

    internal void Start()
    {
        if (!input.Start(out string? error))
        {
            Fail(error!);
            return;
        }

        SetState(MovementState.Waiting);
    }

    internal void TogglePause()
    {
        switch (State)
        {
            case MovementState.Faulted:
                Start();
                if (State == MovementState.Waiting)
                {
                    input.RestartWait(Environment.TickCount64);
                }
                break;
            case MovementState.Paused:
                input.RestartWait(Environment.TickCount64);
                SetState(MovementState.Waiting);
                break;
            default:
                motion = null;
                SetState(MovementState.Paused);
                break;
        }
    }

    internal void ApplySettings(AppSettings settings)
    {
        savedSettings = settings;
        if (State == MovementState.Testing)
        {
            EndMovement(Environment.TickCount64, restartWait: true);
        }
        else if (State == MovementState.Moving)
        {
            input.RestartWait(Environment.TickCount64);
            motion = null;
            SetState(MovementState.Waiting);
        }
    }

    internal void Preview(AppSettings settings)
    {
        if (State == MovementState.Faulted)
        {
            Start();
            if (State == MovementState.Faulted)
            {
                return;
            }
        }

        returnToPause = State == MovementState.Paused ||
            (State == MovementState.Testing && returnToPause);
        BeginMovement(settings, Environment.TickCount64, testing: true);
    }

    internal void Update()
    {
        if (State is MovementState.Paused or MovementState.Faulted)
        {
            return;
        }

        long now = Environment.TickCount64;
        if (motion is not null && input.PhysicalInputVersion != activityAtStart)
        {
            EndMovement(now, restartWait: false);
            return;
        }

        if (State == MovementState.Testing && now >= previewEnds)
        {
            EndMovement(now, restartWait: true);
            return;
        }

        if (State == MovementState.Waiting)
        {
            if (!input.TryReadIdle(now, out long idle))
            {
                Fail("Windows no pudo consultar la inactividad de la sesión.");
                return;
            }

            if (idle < savedSettings.IdleSeconds * 1000L)
            {
                return;
            }

            BeginMovement(savedSettings, now, testing: false);
        }

        if (motion is null || now < nextMove)
        {
            return;
        }

        if (input.PhysicalInputVersion != activityAtStart)
        {
            EndMovement(now, restartWait: false);
            return;
        }

        nextMove += movementSettings.IntervalMilliseconds;
        if (nextMove <= now)
        {
            nextMove = now + movementSettings.IntervalMilliseconds;
        }
        if (motion.Next() is Point target)
        {
            uint tick = unchecked((uint)now);
            input.RememberInjectedTick(tick);
            if (!NativeInput.TryMove(target, desktop, tick))
            {
                Fail("Windows no aceptó el movimiento. Volvé a una ventana normal y elegí Reanudar.");
            }
        }
    }

    private void BeginMovement(AppSettings settings, long now, bool testing)
    {
        activityAtStart = input.PhysicalInputVersion;
        Point origin = Cursor.Position;
        Rectangle monitor = Screen.FromPoint(origin).Bounds;
        desktop = SystemInformation.VirtualScreen;

        if (desktop.Width <= 0 || desktop.Height <= 0 || monitor.Width <= 0 || monitor.Height <= 0)
        {
            Fail("No se pudo identificar la pantalla del cursor.");
            return;
        }

        movementSettings = settings;
        motion = new CursorMotion(settings, origin, monitor);
        nextMove = now;
        previewEnds = testing ? now + PreviewMilliseconds : 0;
        SetState(testing ? MovementState.Testing : MovementState.Moving);
    }

    private void EndMovement(long now, bool restartWait)
    {
        bool paused = State == MovementState.Testing && returnToPause;
        motion = null;
        if (restartWait)
        {
            input.RestartWait(now);
        }

        SetState(paused ? MovementState.Paused : MovementState.Waiting);
    }

    private void Fail(string error)
    {
        motion = null;
        input.Dispose();
        SetState(MovementState.Faulted, error);
    }

    private void SetState(MovementState state, string? error = null)
    {
        if (State == state && Error == error)
        {
            return;
        }

        State = state;
        Error = error;
        StatusChanged?.Invoke();
    }

    public void Dispose()
    {
        motion = null;
        input.Dispose();
    }
}
