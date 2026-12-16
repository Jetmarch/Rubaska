using System;
using Microsoft.Xna.Framework;

namespace Rubaska.Core;

/// <summary>
/// Owns temporary arena-wide time slowdowns requested via <see cref="TimeSlowdownRequested"/>.
/// The slowdown timer ticks in real (unscaled) time so even a full freeze ends on schedule;
/// callers pass the returned scaled <see cref="GameTime"/> to arena simulation and drawing.
/// </summary>
class TimeSlowdownSystem
{
    private float remaining;
    private float slowdownFraction;
    private double scaledTotalSeconds;

    public bool IsActive => remaining > 0f;

    /// <summary>Current simulation speed multiplier (1 = normal speed, 0.3 = 70% slower, 0 = frozen).</summary>
    public float TimeScale => IsActive ? MathHelper.Clamp(1f - slowdownFraction, 0f, 1f) : 1f;

    public void LoadContent()
    {
        EventBus.Subscribe<TimeSlowdownRequested>(OnTimeSlowdownRequested);
    }

    public void Unload()
    {
        EventBus.Unsubscribe<TimeSlowdownRequested>(OnTimeSlowdownRequested);
        Reset();
    }

    /// <summary>Starts or restarts the slowdown timer using real (unscaled) seconds.</summary>
    public void Request(float duration, float slowdownFraction)
    {
        if (duration <= 0f || slowdownFraction <= 0f)
            return;

        remaining = duration;
        this.slowdownFraction = slowdownFraction;
    }

    public void Reset()
    {
        remaining = 0f;
        slowdownFraction = 0f;
    }

    /// <summary>
    /// Advances the slowdown timer by the real frame delta and returns a <see cref="GameTime"/>
    /// with elapsed and total time scaled by <see cref="TimeScale"/>.
    /// </summary>
    public GameTime Update(GameTime realGameTime)
    {
        float realElapsed = (float)realGameTime.ElapsedGameTime.TotalSeconds;
        float scale = TimeScale;

        if (remaining > 0f)
        {
            remaining = Math.Max(0f, remaining - realElapsed);
            if (remaining <= 0f)
                slowdownFraction = 0f;
        }

        double scaledElapsed = realGameTime.ElapsedGameTime.TotalSeconds * scale;
        scaledTotalSeconds += scaledElapsed;
        return new GameTime(TimeSpan.FromSeconds(scaledTotalSeconds), TimeSpan.FromSeconds(scaledElapsed));
    }

    private void OnTimeSlowdownRequested(TimeSlowdownRequested evt)
    {
        Request(evt.Duration, evt.SlowdownFraction);
    }
}
