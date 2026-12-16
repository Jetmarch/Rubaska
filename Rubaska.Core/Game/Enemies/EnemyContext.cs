using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Rubaska.Core.Audio;

namespace Rubaska.Core.Enemies;

/// <summary>
/// Per-frame state passed to enemy behaviors. ArenaScene owns a single
/// instance and mutates it per enemy (Enemy, PathDirection) instead of
/// allocating one per enemy per frame.
/// </summary>
class EnemyContext
{
    public Enemy Enemy { get; set; }
    public IAudioService Audio { get; set; }
    public Player Player { get; set; }
    public Vector2 PathDirection { get; set; }
    public IReadOnlyList<Enemy> Neighbors { get; set; }
    public UpgradeManager Upgrades { get; set; }
    public EnemyProjectileManager Projectiles { get; set; }
    public Random Random { get; set; }
    public float Elapsed { get; set; }

    /// <summary>Deserializes a behavior parameter section from the enemy config.</summary>
    public T GetParams<T>(string section) where T : new()
    {
        return Enemy.Config.GetBehaviorParams<T>(section);
    }
}
