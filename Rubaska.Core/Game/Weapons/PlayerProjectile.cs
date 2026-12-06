using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace Rubaska.Core.Weapons;

/// <summary>
/// A player projectile. Damages each enemy it touches once, disappears on hit
/// unless it still has pierce left.
/// </summary>
class PlayerProjectile : Projectile
{
    private readonly HashSet<Enemy> hitEnemies = new HashSet<Enemy>();

    private int pierceRemaining;

    public Color Color { get; private set; }

    public void Reset(Vector2 position, Vector2 direction, float speed, float damage,
        float radius, float lifetime, int pierce, Color color)
    {
        base.Reset(position, direction, speed, damage, radius, lifetime);
        pierceRemaining = pierce;
        Color = color;
        hitEnemies.Clear();
    }

    /// <summary>
    /// Applies damage to the enemy. Returns false if this projectile already
    /// hit that enemy while piercing through it.
    /// </summary>
    public bool TryHit(Enemy enemy)
    {
        if (hitEnemies.Contains(enemy))
            return false;

        enemy.TakeDamage(Damage);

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
