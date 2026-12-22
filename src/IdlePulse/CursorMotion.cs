namespace IdlePulse;

internal sealed class CursorMotion
{
    private readonly AppSettings settings;
    private readonly Point origin;
    private readonly Rectangle monitor;
    private Point lastTarget;
    private int frame;
    private int pauseTicks;

    internal CursorMotion(AppSettings settings, Point origin, Rectangle monitor)
    {
        this.settings = settings;
        this.origin = origin;
        this.monitor = monitor;
        lastTarget = origin;
    }

    internal Point? Next()
    {
        if (pauseTicks > 0)
        {
            pauseTicks--;
            return null;
        }

        double x;
        double y;
        switch (settings.Randomness)
        {
            case 0:
                x = frame % 2 == 0 ? Math.Min(2, settings.Amplitude) : -Math.Min(2, settings.Amplitude);
                y = 0;
                break;
            case AppSettings.MaxRandomness:
                double angle = Random.Shared.NextDouble() * Math.Tau;
                double radius = settings.Amplitude * (0.5 + Random.Shared.NextDouble() * 0.5);
                x = Math.Cos(angle) * radius;
                y = Math.Sin(angle) * radius;
                pauseTicks = Random.Shared.Next(4) == 0 ? Random.Shared.Next(1, 4) : 0;
                break;
            default:
                double variability = settings.Randomness / 100.0;
                double phase = frame * (0.28 + variability * 0.45);
                double micro = Math.Min(2, settings.Amplitude);
                double span = micro + (settings.Amplitude - micro) * variability;
                x = span * (0.77 * Math.Cos(phase) + 0.23 * Math.Sin(phase * 1.7));
                y = span * (0.74 * Math.Sin(phase) + 0.26 * Math.Cos(phase * 1.3));
                break;
        }

        frame++;
        var target = new Point(
            Math.Clamp(origin.X + (int)Math.Round(x), monitor.Left, monitor.Right - 1),
            Math.Clamp(origin.Y + (int)Math.Round(y), monitor.Top, monitor.Bottom - 1));

        if (target == lastTarget)
        {
            return null;
        }

        lastTarget = target;
        return target;
    }
}
