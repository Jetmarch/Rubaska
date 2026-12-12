using System;
using Microsoft.Xna.Framework;
using Rubaska.Core.Config;

namespace Rubaska.Core.Weapons;

/// <summary>
/// Base class for heavy active weapons that ramp up before firing and slow
/// the player both while carried and while the trigger is held. Subclasses
/// implement the actual attack in <see cref="OnSpinUpdate"/>.
/// </summary>
abstract class SpinUpWeapon : ActiveWeapon
{
    private bool triggerHeld;

    protected float SpinUp { get; private set; }
    protected bool TriggerHeld => triggerHeld;
    protected bool IsFullySpunUp => SpinUp >= 1f;

    public override float CooldownRatio => triggerHeld && SpinUp < 1f ? 1f - SpinUp : 0f;

    protected SpinUpWeapon(string type, WeaponConfig config) : base(type, config)
    {
    }

    public override void OnEquipped(Player player)
    {
        player.SpeedModifiers.Set(this, config.HolsterSpeedMultiplier);
    }

    public override void OnUnequipped(Player player)
    {
        player.SpeedModifiers.Remove(this);
    }

    public override void Update(GameTime gameTime, WeaponContext context)
    {
        float elapsed = (float)gameTime.ElapsedGameTime.TotalSeconds;

        triggerHeld = context.Input.AttackHeld;
        context.Player.SpeedModifiers.Set(this,
            triggerHeld ? config.FiringSpeedMultiplier : config.HolsterSpeedMultiplier);

        float cooldownMultiplier = context.Player.Stats.CooldownMultiplier * Stats.CooldownMultiplier;
        float spinUpDuration = Math.Max(0.01f, config.SpinUpTime * cooldownMultiplier);
        float spinDownDuration = Math.Max(0.01f, config.SpinDownTime);

        if (triggerHeld)
            SpinUp = Math.Min(1f, SpinUp + elapsed / spinUpDuration);
        else
            SpinUp = Math.Max(0f, SpinUp - elapsed / spinDownDuration);

        OnSpinUpdate(gameTime, context, elapsed, cooldownMultiplier);
    }

    protected virtual void OnSpinUpdate(GameTime gameTime, WeaponContext context, float elapsed, float cooldownMultiplier)
    {
    }

    /// <summary>
    /// Rotates the current aim toward the input direction by at most the
    /// configured "aimTurnSpeed" per second, taking the shortest arc. The
    /// weapon fires along the current aim, so it can lag behind the cursor.
    /// A near-zero input keeps the current aim.
    /// </summary>
    protected Vector2 TrackAim(Vector2 currentAim, WeaponContext context, float elapsed)
    {
        Vector2 target = context.Input.AimDirection;
        if (target.LengthSquared() < 0.0001f)
            return currentAim;

        target.Normalize();
        float currentAngle = MathF.Atan2(currentAim.Y, currentAim.X);
        float delta = MathHelper.WrapAngle(MathF.Atan2(target.Y, target.X) - currentAngle);
        float turn = MathHelper.Clamp(delta, -config.AimTurnSpeed * elapsed, config.AimTurnSpeed * elapsed);
        float angle = currentAngle + turn;
        return new Vector2(MathF.Cos(angle), MathF.Sin(angle));
    }
}
