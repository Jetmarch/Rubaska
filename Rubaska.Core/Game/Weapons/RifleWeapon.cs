using System;
using Microsoft.Xna.Framework;
using Rubaska.Core.Audio;
using Rubaska.Core.Config;

namespace Rubaska.Core.Weapons;

/// <summary>
/// Manually aimed automatic weapon. Fires a stream of projectiles toward the
/// aim point while the attack input is held, consuming magazine ammo and
/// reloading automatically when empty or on demand.
/// </summary>
class RifleWeapon : ActiveWeapon
{
    private static readonly float DefaultSpreadPerExtraShot = MathHelper.ToRadians(8f);

    private int ammoInMagazine;
    private float reloadRemaining;
    private float reloadDuration = 1f;

    public override (int Current, int Max)? Ammo => (ammoInMagazine, Math.Max(1, config.MagazineSize));

    public override float ReloadRatio => reloadRemaining > 0f
        ? MathHelper.Clamp(reloadRemaining / reloadDuration, 0f, 1f)
        : 0f;

    public RifleWeapon(string type, WeaponConfig config) : base(type, config)
    {
        ammoInMagazine = Math.Max(1, config.MagazineSize);
    }

    protected override void OnActiveUpdate(GameTime gameTime, WeaponContext context)
    {
        float elapsed = (float)gameTime.ElapsedGameTime.TotalSeconds;

        if (reloadRemaining > 0f)
        {
            reloadRemaining = Math.Max(0f, reloadRemaining - elapsed);
            if (reloadRemaining <= 0f)
                ammoInMagazine = Math.Max(1, config.MagazineSize);
            return;
        }

        if (context.Input.ReloadPressed && ammoInMagazine < Math.Max(1, config.MagazineSize))
        {
            StartReload(context);
            return;
        }

        if (!context.Input.AttackHeld || IsCoolingDown)
            return;

        if (ammoInMagazine <= 0)
        {
            StartReload(context);
            return;
        }

        StartCooldown(context);
        Fire(context);
        ammoInMagazine--;

        if (ammoInMagazine <= 0)
            StartReload(context);
    }

    private void StartReload(WeaponContext context)
    {
        context.Audio?.PlayCue("rifleReload");
        reloadDuration = Math.Max(0.05f,
            config.ReloadTime * context.Player.Stats.CooldownMultiplier * Stats.CooldownMultiplier);
        reloadRemaining = reloadDuration;
    }

    protected override void Fire(WeaponContext context)
    {
        context.Audio?.PlayCue(SoundKey, pitch: (float)(context.Random.NextDouble() * 0.12 - 0.06));

        Vector2 direction = context.Input.AimDirection;
        if (direction.LengthSquared() < 0.0001f)
            direction = Vector2.UnitX;
        else
            direction.Normalize();

        PlayerStats stats = context.Player.Stats;
        float damage = config.Damage * stats.DamageMultiplier * Stats.DamageMultiplier;

        int count = Math.Max(1, config.ProjectileCount + stats.ProjectileCountBonus + Stats.ProjectileCountBonus);
        float fanSpread = DefaultSpreadPerExtraShot * (count - 1);

        for (int i = 0; i < count; i++)
        {
            float jitter = ((float)context.Random.NextDouble() - 0.5f) * config.Spread;
            float fanOffset = count > 1 ? (i / (float)(count - 1) - 0.5f) * fanSpread : 0f;
            Vector2 shotDirection = Rotate(direction, jitter + fanOffset);

            context.SpawnProjectile(
                context.Player.Position,
                shotDirection,
                config.ProjectileSpeed * stats.ProjectileSpeedMultiplier,
                CreateDamageInfo(damage, shotDirection, context.Player.Position, context.EffectModifiers),
                config.ProjectileRadius * stats.AreaMultiplier * Stats.AreaMultiplier,
                config.ProjectileLifetime,
                config.Pierce + Stats.PierceBonus,
                config.TintColor);
        }
    }

    private static Vector2 Rotate(Vector2 vector, float radians)
    {
        float cos = MathF.Cos(radians);
        float sin = MathF.Sin(radians);

        return new Vector2(
            vector.X * cos - vector.Y * sin,
            vector.X * sin + vector.Y * cos);
    }
}
