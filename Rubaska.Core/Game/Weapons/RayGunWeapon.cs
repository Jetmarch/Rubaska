using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Rubaska.Core.Audio;
using Rubaska.Core.Config;
using Rubaska.Core.Rendering;

namespace Rubaska.Core.Weapons;

/// <summary>
/// Manually aimed hitscan ray gun. Once spun up, damages every enemy along a
/// continuous beam on each tick.
/// </summary>
class RayGunWeapon : SpinUpWeapon
{
    private const float MuzzleOffset = 22f;
    private const float BeamHeight = 24f;

    private Player player;
    private float damageTickRemaining;
    private ISynthVoice loopVoice;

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
        loopVoice = Audio?.PlaySynth(SoundKey);
    }

    public override void OnUnequipped(Player player)
    {
        base.OnUnequipped(player);
        loopVoice?.Stop(0.08f);
        loopVoice = null;
        if (ReferenceEquals(this.player, player))
            this.player = null;
    }

    protected override void OnSpinUpdate(GameTime gameTime, WeaponContext context, float elapsed, float cooldownMultiplier)
    {
        visualTime += elapsed;
        UpdateBeamGeometry(context, elapsed);

        loopVoice?.SetParam("spin", SpinUp);
        loopVoice?.SetParam("firing", TriggerHeld && IsFullySpunUp ? 1f : 0f);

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

    private void UpdateBeamGeometry(WeaponContext context, float elapsed)
    {
        PlayerStats stats = context.Player.Stats;
        beamDirection = TrackAim(beamDirection, context, elapsed);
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
                enemy.TakeDamage(CreateDamageInfo(damage, beamDirection, origin, context.EffectModifiers), context.Grid, context.ChainBuffer);
        }
    }

    public override void DrawOver(GameTime gameTime, BillboardRenderer renderer, ArenaCamera camera, ArenaLighting lighting, Texture2D circleTexture)
    {
        if (player == null || !player.IsAlive || SpinUp <= 0f)
            return;

        Vector2 origin = new Vector2(0.5f);
        Vector2 muzzle = player.Position + beamDirection * MuzzleOffset;
        float jitter = MathF.Sin(visualTime * 47f) * 0.5f + MathF.Sin(visualTime * 83f) * 0.5f;

        if (!TriggerHeld || !IsFullySpunUp)
        {
            float chargeSize = 6f + 22f * SpinUp;
            renderer.DrawSprite(camera, circleTexture, null, muzzle, BeamHeight, chargeSize, chargeSize,
                origin, 0f, config.TintColor * (0.35f + 0.5f * SpinUp), additive: true);
            lighting.SubmitPointLight(muzzle, BeamHeight, config.TintColor, 50f + 60f * SpinUp, SpinUp * 0.8f);
            return;
        }

        Vector3 start3D = new Vector3(player.Position.X, BeamHeight, player.Position.Y);
        Vector2 end2D = player.Position + beamDirection * (beamRange + MuzzleOffset);
        Vector3 end3D = new Vector3(end2D.X, BeamHeight, end2D.Y);

        renderer.DrawBeam3D(camera, circleTexture, start3D, end3D, beamWidth * 2.6f, config.TintColor * 0.22f);
        renderer.DrawBeam3D(camera, circleTexture, start3D, end3D, beamWidth * (1.1f + jitter * 0.12f), config.TintColor * 0.75f);
        renderer.DrawBeam3D(camera, circleTexture, start3D, end3D, Math.Max(2f, beamWidth * 0.35f), Color.White * 0.85f);

        float flashSize = 18f + jitter * 5f;
        renderer.DrawSprite(camera, circleTexture, null, muzzle, BeamHeight, flashSize, flashSize,
            origin, 0f, config.TintColor * 0.85f, additive: true);

        lighting.SubmitPointLight(muzzle, BeamHeight, config.TintColor, 110f, 1.2f);
        lighting.SubmitPointLight((player.Position + end2D) * 0.5f, BeamHeight, config.TintColor, beamRange * 0.4f, 0.6f);
    }
}
