using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Rubaska.Core.Rendering;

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

    public void Draw(BillboardRenderer renderer, ArenaCamera camera, ArenaLighting lighting,
        Texture2D circleTexture, Color color, float height = 16f)
    {
        float diameter = Radius * 2f;
        Vector2 origin = new Vector2(0.5f);
        renderer.DrawSprite(camera, circleTexture, null, Position, height, diameter, diameter, origin, 0f, color, additive: true);
        lighting?.SubmitPointLight(Position, height, color, MathHelper.Max(40f, diameter * 5f), 0.7f);
    }
}
