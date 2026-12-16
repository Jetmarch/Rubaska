namespace Rubaska.Core.Config;

/// <summary>
/// Balance data for a temporary arena time slowdown (loaded from player.json).
/// </summary>
class TimeSlowdownConfig
{
    /// <summary>Duration in real (unscaled) seconds.</summary>
    public float Duration { get; set; } = 0.25f;

    /// <summary>Slowdown fraction in [0, 1]: 0 = normal speed, 0.7 = 70% slower (0.3x speed), 1 = frozen.</summary>
    public float SlowdownFraction { get; set; } = 0.7f;

    public void CopyFrom(TimeSlowdownConfig other)
    {
        Duration = other.Duration;
        SlowdownFraction = other.SlowdownFraction;
    }
}
