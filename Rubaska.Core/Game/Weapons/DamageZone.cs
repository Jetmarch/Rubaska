using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Rubaska.Core.Effects;
using Rubaska.Core.Rendering;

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
    private DamageInfo hitInfo;
    private float tickInterval;
    private float duration;
    private Color color;

    private float tickRemaining;
    private float age;

    public bool IsExpired => age >= duration;

    public void Reset(Vector2 position, float radius, in DamageInfo info,
        float tickInterval, float duration, Color color)
    {
        this.position = position;
        this.radius = radius;
        hitInfo = info;
        this.tickInterval = tickInterval;
        this.duration = duration;
        this.color = color;
        tickRemaining = 0f;
        age = 0f;
    }

    public void Update(GameTime gameTime, WorldGrid grid, List<Enemy> queryBuffer, List<Enemy> chainBuffer)
    {
        float elapsed = (float)gameTime.ElapsedGameTime.TotalSeconds;

        age += elapsed;
        tickRemaining -= elapsed;

        if (tickRemaining > 0f || IsExpired)
            return;

        tickRemaining = tickInterval;
        DamageEnemiesInside(grid, queryBuffer, chainBuffer);
    }

    private void DamageEnemiesInside(WorldGrid grid, List<Enemy> queryBuffer, List<Enemy> chainBuffer)
    {
        grid.GetEnemiesNear(position, radius + Weapon.QueryPadding, queryBuffer);

        foreach (Enemy enemy in queryBuffer)
        {
            if (!enemy.IsAlive || !enemy.IntersectsCircle(position, radius))
                continue;

            Vector2 direction = enemy.Position - position;
            enemy.TakeDamage(new DamageInfo(hitInfo.Amount, hitInfo.DamageType, direction, position,
                hitInfo.StatusEffect, hitInfo.Modifiers, hitInfo.HitEffectKey, hitInfo.DeathEffectKey, hitInfo.PlayHitEffect),
                grid, chainBuffer);
        }
    }

    public void Draw(BillboardRenderer renderer, ArenaCamera camera, Texture2D circleTexture, Texture2D ringTexture)
    {
        float alpha = 1f;
        float remaining = duration - age;
        if (remaining < FadeOutTime)
            alpha = remaining / FadeOutTime;

        float diameter = radius * 2f;
        renderer.DrawGroundDecal(circleTexture, null, position, 0.5f, diameter, diameter,
            0f, color * (0.25f * alpha), additive: true);
        renderer.DrawGroundDecal(ringTexture, null, position, 0.7f, diameter, diameter,
            0f, color * (0.7f * alpha), additive: true);
    }
}
