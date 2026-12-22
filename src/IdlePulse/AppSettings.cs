namespace IdlePulse;

internal sealed record AppSettings
{
    internal const int MinIdleSeconds = 2;
    internal const int MaxIdleSeconds = 3600;
    internal const int MinAmplitude = 1;
    internal const int MaxAmplitude = 120;
    internal const int MinInterval = 50;
    internal const int MaxInterval = 250;
    internal const int IntervalStep = 25;
    internal const int MaxRandomness = 100;

    public int IdleSeconds { get; init; } = 120;
    public int Randomness { get; init; } = 0;
    public int Amplitude { get; init; } = 4;
    public int IntervalMilliseconds { get; init; } = 100;
    public bool SmoothMovement { get; init; } = true;

    internal AppSettings Normalize()
    {
        int interval = Math.Clamp(IntervalMilliseconds, MinInterval, MaxInterval);
        return this with
        {
            IdleSeconds = Math.Clamp(IdleSeconds, MinIdleSeconds, MaxIdleSeconds),
            Randomness = Math.Clamp(Randomness, 0, MaxRandomness),
            Amplitude = Math.Clamp(Amplitude, MinAmplitude, MaxAmplitude),
            IntervalMilliseconds = (interval + IntervalStep / 2) / IntervalStep * IntervalStep
        };
    }
}
