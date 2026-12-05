using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Rubaska.Core.Weapons;

/// <summary>
/// A stationary damage zone on the ground. Deals damage to every enemy inside
/// on a fixed tick interval until its duration runs out. Pooled: instances are
/// reused via <see cref="Reset"/> instead of being recreated.
/// </summary>
class DamageZone
{
    private const float FadeOutTime = 0.4f;

    private Vector2 position;
    private float radius;
    private float damage;
    private float tickInterval;
    private float duration;
    private Color color;

    private float tickRemaining;
    private float age;

    public bool IsExpired => age >= duration;

    public void Reset(Vector2 position, float radius, float damage,
        float tickInterval, float duration, Color color)
    {
        this.position = position;
        this.radius = radius;
        this.damage = damage;
        this.tickInterval = tickInterval;
        this.duration = duration;
        this.color = color;
        tickRemaining = 0f;
        age = 0f;
    }

    public void Update(GameTime gameTime, WorldGrid grid, List<Enemy> queryBuffer)
    {
        float elapsed = (float)gameTime.ElapsedGameTime.TotalSeconds;

        age += elapsed;
        tickRemaining -= elapsed;

        if (tickRemaining > 0f || IsExpired)
            return;

        tickRemaining = tickInterval;
        DamageEnemiesInside(grid, queryBuffer);
    }

    private void DamageEnemiesInside(WorldGrid grid, List<Enemy> queryBuffer)
    {
        grid.GetEnemiesNear(position, radius + Weapon.QueryPadding, queryBuffer);

        foreach (Enemy enemy in queryBuffer)
        {
            if (enemy.IsAlive && enemy.IntersectsCircle(position, radius))
                enemy.TakeDamage(damage);
        }
    }

    public void Draw(SpriteBatch spriteBatch, Texture2D circleTexture, Texture2D ringTexture)
    {
        float alpha = 1f;
        float remaining = duration - age;
        if (remaining < FadeOutTime)
            alpha = remaining / FadeOutTime;

        float originX = circleTexture.Width / 2f;
        float scale = radius * 2f / circleTexture.Width;

        spriteBatch.Draw(circleTexture, position, null, color * (0.25f * alpha),
            0f, new Vector2(originX), scale, SpriteEffects.None, 0f);
        spriteBatch.Draw(ringTexture, position, null, color * (0.7f * alpha),
            0f, new Vector2(originX), scale, SpriteEffects.None, 0f);
    }
}
