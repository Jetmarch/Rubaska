using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Rubaska.Core.Config;

namespace Rubaska.Core.Weapons;

/// <summary>
/// Manually aimed hitscan ray gun. Once spun up, damages every enemy along a
/// continuous beam on each tick.
/// </summary>
class RayGunWeapon : SpinUpWeapon
{
    private const float MuzzleOffset = 22f;

    private Player player;
    private float damageTickRemaining;

    private Vector2 beamDirection = Vector2.UnitX;
    private float beamRange;
    private float beamWidth;
    private float visualTime;

    public RayGunWeapon(string type, WeaponConfig config) : base(type, config)
    {
    }

    public override void OnEquipped(Player player)
    {
        base.OnEquipped(player);
        this.player = player;
    }

    public override void OnUnequipped(Player player)
    {
        base.OnUnequipped(player);
        if (ReferenceEquals(this.player, player))
            this.player = null;
    }

    protected override void OnSpinUpdate(GameTime gameTime, WeaponContext context, float elapsed, float cooldownMultiplier)
    {
        visualTime += elapsed;
        UpdateBeamGeometry(context);

        if (!TriggerHeld || !IsFullySpunUp)
        {
            damageTickRemaining = 0f;
            return;
        }

        damageTickRemaining -= elapsed;
        if (damageTickRemaining <= 0f)
        {
            damageTickRemaining = Math.Max(0.01f, config.TickInterval * cooldownMultiplier);
            FireBeam(context);
        }
    }

    private void UpdateBeamGeometry(WeaponContext context)
    {
        Vector2 direction = context.Input.AimDirection;
        if (direction.LengthSquared() < 0.0001f)
            direction = Vector2.UnitX;
        else
            direction.Normalize();

        PlayerStats stats = context.Player.Stats;
        beamDirection = direction;
        beamRange = Math.Max(16f, config.Radius * stats.AreaMultiplier * Stats.AreaMultiplier);
        beamWidth = Math.Max(2f, config.BeamWidth * stats.AreaMultiplier * Stats.AreaMultiplier);
    }

    private void FireBeam(WeaponContext context)
    {
        Vector2 origin = context.Player.Position;
        Vector2 end = origin + beamDirection * beamRange;
        Vector2 midpoint = (origin + end) * 0.5f;
        float queryRadius = beamRange * 0.5f + beamWidth + QueryPadding;
        float halfWidth = beamWidth * 0.5f;

        float damage = config.Damage * context.Player.Stats.DamageMultiplier * Stats.DamageMultiplier;

        context.Grid.GetEnemiesNear(midpoint, queryRadius, context.QueryBuffer);
        foreach (Enemy enemy in context.QueryBuffer)
        {
            if (!enemy.IsAlive)
                continue;
            if (Collision2D.IntersectsSegment(enemy.BoundingRectangle, origin, end, halfWidth))
                enemy.TakeDamage(damage);
        }
    }

    public override void DrawOver(GameTime gameTime, SpriteBatch spriteBatch, Texture2D circleTexture)
    {
        if (player == null || !player.IsAlive || SpinUp <= 0f)
            return;

        Vector2 origin = new Vector2(circleTexture.Width / 2f);
        Vector2 muzzle = player.Position + beamDirection * MuzzleOffset;
        float angle = MathF.Atan2(beamDirection.Y, beamDirection.X);
        float jitter = MathF.Sin(visualTime * 47f) * 0.5f + MathF.Sin(visualTime * 83f) * 0.5f;

        if (!TriggerHeld || !IsFullySpunUp)
        {
            float chargeSize = 6f + 22f * SpinUp;
            spriteBatch.Draw(circleTexture, muzzle, null, config.TintColor * (0.35f + 0.5f * SpinUp),
                angle, origin, chargeSize / circleTexture.Width, SpriteEffects.None, 0f);
            return;
        }

        float beamLength = beamRange + MuzzleOffset;
        Vector2 beamCenter = player.Position + beamDirection * (beamLength * 0.5f);

        DrawBeamSegment(spriteBatch, circleTexture, beamCenter, angle, origin,
            beamLength, beamWidth * 2.6f, config.TintColor * 0.22f);
        DrawBeamSegment(spriteBatch, circleTexture, beamCenter, angle, origin,
            beamLength, beamWidth * (1.1f + jitter * 0.12f), config.TintColor * 0.75f);
        DrawBeamSegment(spriteBatch, circleTexture, beamCenter, angle, origin,
            beamLength, Math.Max(2f, beamWidth * 0.35f), Color.White * 0.85f);

        float flashSize = 18f + jitter * 5f;
        spriteBatch.Draw(circleTexture, muzzle, null, config.TintColor * 0.85f,
            angle, origin, flashSize / circleTexture.Width, SpriteEffects.None, 0f);
    }

    private static void DrawBeamSegment(SpriteBatch spriteBatch, Texture2D circleTexture,
        Vector2 center, float angle, Vector2 origin, float length, float thickness, Color color)
    {
        spriteBatch.Draw(circleTexture, center, null, color, angle,
            origin, new Vector2(length / circleTexture.Width, thickness / circleTexture.Height),
            SpriteEffects.None, 0f);
    }
}
