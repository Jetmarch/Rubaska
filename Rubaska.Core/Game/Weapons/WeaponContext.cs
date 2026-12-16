using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Rubaska.Core.Audio;
using Rubaska.Core.Effects;

namespace Rubaska.Core.Weapons;

/// <summary>
/// Per-frame input for the player's active weapon: world-space aim direction,
/// whether the attack input is held and whether reload was pressed this frame.
/// </summary>
struct WeaponInput
{
    public Vector2 AimDirection;
    public bool AttackHeld;
    public bool ReloadPressed;
}

/// <summary>
/// Everything a weapon needs each frame: the player, the enemy list,
/// the spatial grid for broad-phase queries, and the pools + collections
/// that fired projectiles and zones come from.
/// </summary>
class WeaponContext
{
    public Player Player { get; set; }
    public IAudioService Audio { get; set; }
    public IReadOnlyList<Enemy> Enemies { get; set; }
    public WorldGrid Grid { get; set; }
    public Random Random { get; set; }
    public List<PlayerProjectile> Projectiles { get; set; }
    public List<DamageZone> Zones { get; set; }
    public List<Enemy> QueryBuffer { get; set; }
    public List<Enemy> ChainBuffer { get; set; }
    public ObjectPool<PlayerProjectile> ProjectilePool { get; set; }
    public ObjectPool<DamageZone> ZonePool { get; set; }
    public WeaponInput Input { get; set; }
    public EffectModifiers EffectModifiers { get; set; }

    public PlayerProjectile SpawnProjectile(Vector2 position, Vector2 direction, float speed,
        in DamageInfo info, float radius, float lifetime, int pierce, Color color)
    {
        PlayerProjectile projectile = ProjectilePool.Get();
        projectile.Reset(position, direction, speed, info, radius, lifetime, pierce, color);
        Projectiles.Add(projectile);

        return projectile;
    }

    public DamageZone SpawnZone(Vector2 position, float radius, in DamageInfo info,
        float tickInterval, float duration, Color color)
    {
        DamageZone zone = ZonePool.Get();
        zone.Reset(position, radius, info, tickInterval, duration, color);
        Zones.Add(zone);

        return zone;
    }
}
