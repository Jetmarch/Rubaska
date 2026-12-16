using Microsoft.Xna.Framework;
using Rubaska.Core.Audio;
using Rubaska.Core.Config;

namespace Rubaska.Core.Weapons;

/// <summary>
/// Cooldown-fired weapon that places a stationary damage zone on the ground,
/// either at the player's position or at a targeted enemy.
/// </summary>
class GroundZoneWeapon : Weapon
{
    public GroundZoneWeapon(string type, WeaponConfig config) : base(type, config)
    {
    }

    protected override void Fire(WeaponContext context)
    {
        context.Audio?.PlayCue(SoundKey);

        PlayerStats stats = context.Player.Stats;

        float damage = config.Damage * stats.DamageMultiplier * Stats.DamageMultiplier;

        context.SpawnZone(
            PickPosition(context),
            config.Radius * stats.AreaMultiplier * Stats.AreaMultiplier,
            CreateDamageInfo(damage, Vector2.Zero, context.Player.Position, context.EffectModifiers),
            config.TickInterval,
            config.Duration * Stats.DurationMultiplier,
            config.TintColor);
    }

    private Vector2 PickPosition(WeaponContext context)
    {
        switch (config.Targeting)
        {
            case "nearest":
                Enemy nearest = FindNearestEnemy(context);
                return nearest != null ? nearest.Position : context.Player.Position;
            case "random":
                Enemy random = FindRandomEnemy(context);
                return random != null ? random.Position : context.Player.Position;
            default: // "playerPosition"
                return context.Player.Position;
        }
    }

    private static Enemy FindNearestEnemy(WeaponContext context)
    {
        Vector2 playerPosition = context.Player.Position;
        Enemy nearest = null;
        float nearestDistanceSquared = float.MaxValue;

        foreach (Enemy enemy in context.Enemies)
        {
            if (!enemy.IsAlive)
                continue;

            float distanceSquared = Vector2.DistanceSquared(enemy.Position, playerPosition);
            if (distanceSquared < nearestDistanceSquared)
            {
                nearestDistanceSquared = distanceSquared;
                nearest = enemy;
            }
        }

        return nearest;
    }

    private static Enemy FindRandomEnemy(WeaponContext context)
    {
        Enemy chosen = null;
        int aliveCount = 0;

        foreach (Enemy enemy in context.Enemies)
        {
            if (!enemy.IsAlive)
                continue;

            aliveCount++;
            if (context.Random.Next(aliveCount) == 0)
                chosen = enemy;
        }

        return chosen;
    }
}
