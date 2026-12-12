using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Rubaska.Core.Enemies;

/// <summary>
/// An enemy projectile. Moves straight, damages the player on contact and
/// disappears.
/// </summary>
class EnemyProjectile : Projectile
{
    private static readonly Color ProjectileColor = Color.OrangeRed;

    /// <summary>
    /// Applies damage to the player if the projectile touches them and
    /// deactivates the projectile.
    /// </summary>
    public bool TryHit(Player player, float damageMultiplier)
    {
        if (player.IsInvulnerable)
            return false;

        if (!Collision2D.IntersectsCircle(player.BoundingRectangle, Position, Radius))
            return false;

        player.TakeDamage(Damage * damageMultiplier);
        Deactivate();
        return true;
    }

    public void Draw(SpriteBatch spriteBatch, Texture2D circleTexture)
    {
        base.Draw(spriteBatch, circleTexture, ProjectileColor);
    }
}
