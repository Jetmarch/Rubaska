using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Rubaska.Core.Weapons;

/// <summary>
/// A flying projectile. Moves straight, damages each enemy it touches once,
/// disappears on hit unless it still has pierce left.
/// </summary>
class Projectile
{
    private readonly float damage;
    private readonly HashSet<Enemy> hitEnemies = new HashSet<Enemy>();
    private int pierceRemaining;

    public Vector2 Position { get; private set; }
    public Vector2 Velocity { get; }
    public float Radius { get; }
    public Color Color { get; }

    private float lifetimeRemaining;
    public bool IsActive => lifetimeRemaining > 0f;

    public Projectile(Vector2 position, Vector2 direction, float speed, float damage,
        float radius, float lifetime, int pierce, Color color)
    {
        Position = position;
        Velocity = direction * speed;
        this.damage = damage;
        Radius = radius;
        lifetimeRemaining = lifetime;
        pierceRemaining = pierce;
        Color = color;
    }

    public void Update(GameTime gameTime)
    {
        float elapsed = (float)gameTime.ElapsedGameTime.TotalSeconds;

        Position += Velocity * elapsed;
        lifetimeRemaining -= elapsed;
    }

    /// <summary>
    /// Applies damage to the enemy. Returns false if this projectile already
    /// hit that enemy while piercing through it.
    /// </summary>
    public bool TryHit(Enemy enemy)
    {
        if (hitEnemies.Contains(enemy))
            return false;

        enemy.TakeDamage(damage);

        if (pierceRemaining > 0)
        {
            pierceRemaining--;
            hitEnemies.Add(enemy);
        }
        else
        {
            lifetimeRemaining = 0f;
        }

        return true;
    }

    public void Draw(SpriteBatch spriteBatch, Texture2D circleTexture)
    {
        float diameter = Radius * 2f;
        Vector2 origin = new Vector2(circleTexture.Width / 2f, circleTexture.Height / 2f);
        float scale = diameter / circleTexture.Width;

        spriteBatch.Draw(circleTexture, Position, null, Color, 0f, origin, scale, SpriteEffects.None, 0f);
    }
}