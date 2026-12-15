using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Rubaska.Core.Effects;

namespace Rubaska.Core.Weapons;

/// <summary>
/// A player projectile. Damages each enemy it touches once, disappears on hit
/// unless it still has pierce left.
/// </summary>
class PlayerProjectile : Projectile
{
    private readonly HashSet<Enemy> hitEnemies = new HashSet<Enemy>();

    private int pierceRemaining;
    private DamageInfo hitInfo;

    public Color Color { get; private set; }

    public void Reset(Vector2 position, Vector2 direction, float speed, in DamageInfo info,
        float radius, float lifetime, int pierce, Color color)
    {
        base.Reset(position, direction, speed, info.Amount, radius, lifetime);
        hitInfo = info;
        pierceRemaining = pierce;
        Color = color;
        hitEnemies.Clear();
    }

    /// <summary>
    /// Applies damage to the enemy. Returns false if this projectile already
    /// hit that enemy while piercing through it.
    /// </summary>
    public bool TryHit(Enemy enemy, WorldGrid grid, List<Enemy> chainBuffer)
    {
        if (hitEnemies.Contains(enemy))
            return false;

        Vector2 direction = Velocity.LengthSquared() > 0.0001f ? Vector2.Normalize(Velocity) : hitInfo.Direction;
        enemy.TakeDamage(new DamageInfo(Damage, hitInfo.DamageType, direction, Position,
            hitInfo.StatusEffect, hitInfo.Modifiers, hitInfo.HitEffectKey, hitInfo.DeathEffectKey, hitInfo.PlayHitEffect),
            grid, chainBuffer);

        if (pierceRemaining > 0)
        {
            pierceRemaining--;
            hitEnemies.Add(enemy);
        }
        else
        {
            Deactivate();
        }

        return true;
    }
}
