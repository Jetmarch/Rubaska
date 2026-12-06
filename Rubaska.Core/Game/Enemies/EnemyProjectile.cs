using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Rubaska.Core.Enemies;

/// <summary>
/// An enemy projectile. Moves straight, damages the player on contact and
/// disappears. Pooled: instances are reused via <see cref="Reset"/> instead
/// of being recreated.
/// </summary>
class EnemyProjectile
{
    private static readonly Color ProjectileColor = Color.OrangeRed;

    private float damage;
    private float lifetimeRemaining;

    public Vector2 Position { get; private set; }
    public Vector2 Velocity { get; private set; }
    public float Radius { get; private set; }

    public bool IsActive => lifetimeRemaining > 0f;

    public void Reset(Vector2 position, Vector2 direction, float speed, float damage, float radius, float lifetime)
    {
        Position = position;
        Velocity = direction * speed;
        this.damage = damage;
        Radius = radius;
        lifetimeRemaining = lifetime;
    }

    public void Update(GameTime gameTime)
    {
        float elapsed = (float)gameTime.ElapsedGameTime.TotalSeconds;

        Position += Velocity * elapsed;
        lifetimeRemaining -= elapsed;
    }

    /// <summary>
    /// Applies damage to the player if the projectile touches them and
    /// deactivates the projectile.
    /// </summary>
    public bool TryHit(Player player, float damageMultiplier)
    {
        Rectangle bounds = player.BoundingRectangle;

        float closestX = MathHelper.Clamp(Position.X, bounds.Left, bounds.Right);
        float closestY = MathHelper.Clamp(Position.Y, bounds.Top, bounds.Bottom);
        float dx = Position.X - closestX;
        float dy = Position.Y - closestY;

        if (dx * dx + dy * dy > Radius * Radius)
            return false;

        player.TakeDamage(damage * damageMultiplier);
        lifetimeRemaining = 0f;
        return true;
    }

    public void Draw(SpriteBatch spriteBatch, Texture2D circleTexture)
    {
        float diameter = Radius * 2f;
        Vector2 origin = new Vector2(circleTexture.Width / 2f, circleTexture.Height / 2f);
        float scale = diameter / circleTexture.Width;

        spriteBatch.Draw(circleTexture, Position, null, ProjectileColor, 0f, origin, scale, SpriteEffects.None, 0f);
    }
}
