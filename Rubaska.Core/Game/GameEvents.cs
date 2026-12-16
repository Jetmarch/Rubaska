using Microsoft.Xna.Framework;

namespace Rubaska.Core;

// Gameplay event payloads for EventBus. Payloads carry data snapshots only —
// never keep references to pooled objects (Enemy, projectiles) across frames.

/// <summary>Raised by <see cref="Enemy"/> when it dies.</summary>
class EnemyKilled
{
    public Vector2 Position { get; }
    public float XpReward { get; }
    public Vector2 Direction { get; }
    public string DeathEffectKey { get; }

    public EnemyKilled(Vector2 position, float xpReward, Vector2 direction, string deathEffectKey)
    {
        Position = position;
        XpReward = xpReward;
        Direction = direction;
        DeathEffectKey = deathEffectKey;
    }
}

/// <summary>Raised by <see cref="Enemy.TakeDamage(Effects.DamageInfo)"/> for non-lethal and lethal weapon hits.</summary>
class EnemyDamaged
{
    public Vector2 Position { get; }
    public Vector2 Direction { get; }
    public string HitEffectKey { get; }
    public bool PlayHitEffect { get; }

    public EnemyDamaged(Vector2 position, Vector2 direction, string hitEffectKey, bool playHitEffect)
    {
        Position = position;
        Direction = direction;
        HitEffectKey = hitEffectKey;
        PlayHitEffect = playHitEffect;
    }
}

/// <summary>Visual-only notification of a chain lightning jump between two world positions.</summary>
class LightningChainArc
{
    public Vector2 Start { get; }
    public Vector2 End { get; }

    public LightningChainArc(Vector2 start, Vector2 end)
    {
        Start = start;
        End = end;
    }
}

/// <summary>Raised by <see cref="Player.TakeDamage"/> for every hit the player takes.</summary>
class PlayerDamaged
{
    public float Damage { get; }

    public PlayerDamaged(float damage)
    {
        Damage = damage;
    }
}

/// <summary>Raised by <see cref="Player"/> once when its health reaches zero.</summary>
class PlayerDied { }

/// <summary>Raised by <see cref="Player.AddExperience"/> for each gained level.</summary>
class PlayerLeveledUp
{
    public int Level { get; }

    public PlayerLeveledUp(int level)
    {
        Level = level;
    }
}

/// <summary>Raised by <see cref="UpgradeManager.AddWorldSizeMultiplier"/>; listeners rebuild size-dependent state.</summary>
class WorldSizeChanged
{
    public float Width { get; }
    public float Height { get; }

    public WorldSizeChanged(float width, float height)
    {
        Width = width;
        Height = height;
    }
}

/// <summary>Requests a temporary slowdown of the whole arena simulation; restarts any active slowdown timer.</summary>
class TimeSlowdownRequested
{
    /// <summary>Duration in real (unscaled) seconds.</summary>
    public float Duration { get; }

    /// <summary>Slowdown fraction in [0, 1]: 0 = normal speed, 0.7 = 70% slower (0.3x speed), 1 = frozen.</summary>
    public float SlowdownFraction { get; }

    public TimeSlowdownRequested(float duration, float slowdownFraction)
    {
        Duration = duration;
        SlowdownFraction = slowdownFraction;
    }
}
