using Microsoft.Xna.Framework;

namespace Rubaska.Core;

// Gameplay event payloads for EventBus. Payloads carry data snapshots only —
// never keep references to pooled objects (Enemy, projectiles) across frames.

/// <summary>Raised by <see cref="Enemy"/> when it dies.</summary>
class EnemyKilled
{
    public Vector2 Position { get; }
    public float XpReward { get; }

    public EnemyKilled(Vector2 position, float xpReward)
    {
        Position = position;
        XpReward = xpReward;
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
