using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Rubaska.Core;

/// <summary>
/// A flying projectile. Moves straight and disappears when its lifetime ends.
/// Faction-specific hit logic lives in derived classes (PlayerProjectile in
/// Weapons, EnemyProjectile in Enemies). Pooled: instances are reused via
/// <see cref="Reset"/> instead of being recreated.
/// </summary>
abstract class Projectile
{
    private float lifetimeRemaining;

    protected float Damage { get; private set; }

    public Vector2 Position { get; protected set; }
    public Vector2 Velocity { get; protected set; }
    public float Radius { get; protected set; }

    public bool IsActive => lifetimeRemaining > 0f;

    public void Reset(Vector2 position, Vector2 direction, float speed, float damage, float radius, float lifetime)
    {
        Position = position;
        Velocity = direction * speed;
        Damage = damage;
        Radius = radius;
        lifetimeRemaining = lifetime;
    }

    public void Update(GameTime gameTime)
    {
        float elapsed = (float)gameTime.ElapsedGameTime.TotalSeconds;

        Position += Velocity * elapsed;
        lifetimeRemaining -= elapsed;
    }

    /// <summary>Ends the projectile; its manager returns it to the pool.</summary>
    protected void Deactivate()
    {
        lifetimeRemaining = 0f;
    }

    public void Draw(SpriteBatch spriteBatch, Texture2D circleTexture, Color color)
    {
        float diameter = Radius * 2f;
        Vector2 origin = new Vector2(circleTexture.Width / 2f, circleTexture.Height / 2f);
        float scale = diameter / circleTexture.Width;

        spriteBatch.Draw(circleTexture, Position, null, color, 0f, origin, scale, SpriteEffects.None, 0f);
    }
}
