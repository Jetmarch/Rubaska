using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Rubaska.Core.Audio;
using Rubaska.Core.Config;
using Rubaska.Core.Rendering;

namespace Rubaska.Core.Weapons;

/// <summary>
/// Manually aimed melee weapon that damages every enemy inside a cone in
/// front of the player. The cone range scales with area modifiers.
/// </summary>
class SwordWeapon : ActiveWeapon
{
    private const float SwingVisualDuration = 0.16f;

    private Player player;
    private float swingTimeRemaining;
    private Vector2 swingDirection = Vector2.UnitX;
    private float swingRange;
    private float swingAngle;

    public SwordWeapon(string type, WeaponConfig config) : base(type, config)
    {
    }

    protected override void OnActiveUpdate(GameTime gameTime, WeaponContext context)
    {
        player = context.Player;

        float elapsed = (float)gameTime.ElapsedGameTime.TotalSeconds;
        if (swingTimeRemaining > 0f)
            swingTimeRemaining = Math.Max(0f, swingTimeRemaining - elapsed);

        if (!context.Input.AttackHeld || IsCoolingDown)
            return;

        StartCooldown(context);
        Swing(context);
    }

    private void Swing(WeaponContext context)
    {
        context.Audio?.PlayCue(SoundKey);

        Vector2 origin = context.Player.Position;
        Vector2 direction = context.Input.AimDirection;
        if (direction.LengthSquared() < 0.0001f)
            direction = Vector2.UnitX;
        else
            direction.Normalize();

        PlayerStats stats = context.Player.Stats;
        float range = Math.Max(8f, config.Radius * stats.AreaMultiplier * Stats.AreaMultiplier);
        float damage = config.Damage * stats.DamageMultiplier * Stats.DamageMultiplier;
        float halfAngle = config.ConeAngle * 0.5f;
        float cosHalfAngle = MathF.Cos(halfAngle);

        context.Grid.GetEnemiesNear(origin, range + QueryPadding, context.QueryBuffer);
        foreach (Enemy enemy in context.QueryBuffer)
        {
            if (!enemy.IsAlive)
                continue;
            if (IsInCone(origin, direction, range, cosHalfAngle, enemy))
                enemy.TakeDamage(CreateDamageInfo(damage, direction, origin, context.EffectModifiers), context.Grid, context.ChainBuffer);
        }

        swingDirection = direction;
        swingRange = range;
        swingAngle = config.ConeAngle;
        swingTimeRemaining = SwingVisualDuration;
    }

    private static bool IsInCone(Vector2 origin, Vector2 direction, float range, float cosHalfAngle, Enemy enemy)
    {
        if (!enemy.IntersectsCircle(origin, range))
            return false;

        if (IsWithinAngle(enemy.Position - origin, direction, cosHalfAngle))
            return true;

        Rectangle bounds = enemy.BoundingRectangle;
        Vector2 closest = new Vector2(
            MathHelper.Clamp(origin.X, bounds.Left, bounds.Right),
            MathHelper.Clamp(origin.Y, bounds.Top, bounds.Bottom));
        Vector2 toClosest = closest - origin;
        if (toClosest.LengthSquared() < 1f)
            return true;

        return IsWithinAngle(toClosest, direction, cosHalfAngle);
    }

    private static bool IsWithinAngle(Vector2 offset, Vector2 direction, float cosHalfAngle)
    {
        float lengthSquared = offset.LengthSquared();
        if (lengthSquared < 0.0001f)
            return true;

        float dot = Vector2.Dot(offset, direction) / MathF.Sqrt(lengthSquared);
        return dot >= cosHalfAngle;
    }

    public override void DrawOver(GameTime gameTime, BillboardRenderer renderer, ArenaCamera camera, ArenaLighting lighting, Texture2D circleTexture)
    {
        if (swingTimeRemaining <= 0f || player == null)
            return;

        float progress = 1f - swingTimeRemaining / SwingVisualDuration;
        float fade = 1f - progress;
        float baseAngle = MathF.Atan2(swingDirection.Y, swingDirection.X);
        float halfAngle = swingAngle * 0.5f;
        float sweep = MathHelper.Lerp(-halfAngle * 0.35f, halfAngle * 0.35f, progress);
        float radius = swingRange * (0.82f + 0.18f * progress);

        int segments = Math.Max(5, (int)MathF.Ceiling(MathHelper.ToDegrees(swingAngle) / 8f));
        float blobSize = swingRange * 0.42f;

        for (int i = 0; i <= segments; i++)
        {
            float t = i / (float)segments;
            float edge = MathHelper.Clamp(1f - MathF.Abs(t - progress) * 1.6f, 0f, 1f);
            if (edge <= 0f)
                continue;

            float angle = baseAngle - halfAngle + swingAngle * t + sweep * 0.4f;
            Vector2 position = player.Position + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * radius;

            renderer.DrawGroundDecal(circleTexture, null, position, 2.5f, blobSize, blobSize * 0.5f,
                angle, config.TintColor * (fade * edge * 0.8f), additive: true);
        }

        lighting.SubmitPointLight(player.Position + swingDirection * (radius * 0.7f), 18f, config.TintColor, radius, fade * 0.8f);
    }
}
