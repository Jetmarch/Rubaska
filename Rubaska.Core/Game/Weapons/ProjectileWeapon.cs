using System;
using Microsoft.Xna.Framework;
using Rubaska.Core.Audio;
using Rubaska.Core.Config;

namespace Rubaska.Core.Weapons;

/// <summary>
/// Cooldown-fired weapon that launches projectiles. Supports several
/// targeting modes and an even spread when firing multiple projectiles.
/// </summary>
class ProjectileWeapon : Weapon
{
    /// <summary>Fan angle per extra projectile when the config defines no spread of its own.</summary>
    private static readonly float DefaultSpreadPerExtraShot = MathHelper.ToRadians(8f);

    public ProjectileWeapon(string type, WeaponConfig config) : base(type, config)
    {
    }

    protected override void Fire(WeaponContext context)
    {
        Vector2 direction = PickDirection(context);
        if (direction == Vector2.Zero)
            return;

        context.Audio?.PlayCue(SoundKey, pitch: (float)(context.Random.NextDouble() * 0.1 - 0.05));

        PlayerStats stats = context.Player.Stats;
        float damage = config.Damage * stats.DamageMultiplier * Stats.DamageMultiplier;

        int count = Math.Max(1, config.ProjectileCount + stats.ProjectileCountBonus + Stats.ProjectileCountBonus);
        float spread = config.Spread > 0f ? config.Spread : DefaultSpreadPerExtraShot * (count - 1);

        for (int i = 0; i < count; i++)
        {
            Vector2 shotDirection = direction;
            if (count > 1)
            {
                float spreadOffset = (i / (float)(count - 1) - 0.5f) * spread;
                shotDirection = Rotate(direction, spreadOffset);
            }

            context.SpawnProjectile(
                context.Player.Position,
                shotDirection,
                config.ProjectileSpeed * stats.ProjectileSpeedMultiplier,
                CreateDamageInfo(damage, shotDirection, context.Player.Position, context.EffectModifiers),
                config.ProjectileRadius * stats.AreaMultiplier * Stats.AreaMultiplier,
                config.ProjectileLifetime,
                config.Pierce + Stats.PierceBonus,
                config.TintColor);
        }
    }

    private Vector2 PickDirection(WeaponContext context)
    {
        switch (config.Targeting)
        {
            case "random":
                return DirectionToRandomEnemy(context);
            case "randomDirection":
                float angle = (float)(context.Random.NextDouble() * MathHelper.TwoPi);
                return new Vector2(MathF.Cos(angle), MathF.Sin(angle));
            case "playerDirection":
                Vector2 velocity = context.Player.Velocity;
                if (velocity.LengthSquared() > 0.0001f)
                    return Vector2.Normalize(velocity);
                return DirectionToNearestEnemy(context);
            default: // "nearest"
                return DirectionToNearestEnemy(context);
        }
    }

    private Vector2 DirectionToNearestEnemy(WeaponContext context)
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

        if (nearest == null)
            return Vector2.Zero;

        return Vector2.Normalize(nearest.Position - playerPosition);
    }

    private Vector2 DirectionToRandomEnemy(WeaponContext context)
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

        if (chosen == null)
            return Vector2.Zero;

        return Vector2.Normalize(chosen.Position - context.Player.Position);
    }

    private static Vector2 Rotate(Vector2 vector, float radians)
    {
        float cos = MathF.Cos(radians);
        float sin = MathF.Sin(radians);

        return new Vector2(
            vector.X * cos - vector.Y * sin,
            vector.X * sin + vector.Y * cos);
    }
}
