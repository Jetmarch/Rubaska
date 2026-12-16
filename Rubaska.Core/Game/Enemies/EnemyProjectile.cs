using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Rubaska.Core.Audio;
using Rubaska.Core.Rendering;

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
    /// deactivates the projectile. Projectiles swallowed by a raised shield
    /// cone are deactivated without dealing damage.
    /// </summary>
    public bool TryHit(Player player, float damageMultiplier, IAudioService audio = null)
    {
        if (player.IsInvulnerable)
            return false;

        if (!Collision2D.IntersectsCircle(player.BoundingRectangle, Position, Radius))
            return false;

        if (player.IsDamageBlockedFrom(Position))
        {
            audio?.PlayCue("shieldBlock", gain: 0.7f);
            Deactivate();
            return true;
        }

        player.TakeDamage(Damage * damageMultiplier);
        Deactivate();
        return true;
    }

    public void Draw(BillboardRenderer renderer, ArenaCamera camera, ArenaLighting lighting, Texture2D circleTexture)
    {
        base.Draw(renderer, camera, lighting, circleTexture, ProjectileColor);
    }
}
