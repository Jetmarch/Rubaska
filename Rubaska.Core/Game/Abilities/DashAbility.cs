using System;
using Microsoft.Xna.Framework;
using Rubaska.Core.Config;

namespace Rubaska.Core.Abilities;

/// <summary>
/// Built-in player dash: a fixed-distance burst along a chosen direction with
/// a cooldown and invulnerability while active. Owns only dash timing and
/// velocity; reading input and applying movement stay with the caller.
/// </summary>
class DashAbility
{
    private readonly DashConfig config;

    private float dashTimeRemaining;
    private float cooldownRemaining;
    private float cooldownDuration;
    private Vector2 direction = Vector2.UnitX;

    public bool IsDashing => dashTimeRemaining > 0f;
    public bool IsInvulnerable => IsDashing;

    /// <summary>Fraction of the last dash cooldown still remaining (1 = just dashed, 0 = ready).</summary>
    public float CooldownRatio => cooldownDuration > 0f
        ? MathHelper.Clamp(cooldownRemaining / cooldownDuration, 0f, 1f)
        : 0f;

    public DashAbility(DashConfig config)
    {
        this.config = config;
    }

    public void Reset()
    {
        dashTimeRemaining = 0f;
        cooldownRemaining = 0f;
        cooldownDuration = 0f;
        direction = Vector2.UnitX;
    }

    public bool TryStart(Vector2 dashDirection, PlayerStats stats)
    {
        if (IsDashing || cooldownRemaining > 0f || dashDirection.LengthSquared() < 0.0001f)
            return false;

        direction = Vector2.Normalize(dashDirection);
        dashTimeRemaining = Math.Max(0.01f, config.Duration);
        cooldownDuration = Math.Max(0.01f, config.Cooldown * stats.DashCooldownMultiplier);
        cooldownRemaining = cooldownDuration;
        return true;
    }

    /// <summary>
    /// Advances dash and cooldown timers and returns the velocity for this frame:
    /// the dash burst while active, otherwise <paramref name="moveVelocity"/>.
    /// </summary>
    public Vector2 Update(float elapsed, Vector2 moveVelocity, PlayerStats stats)
    {
        if (cooldownRemaining > 0f)
            cooldownRemaining = Math.Max(0f, cooldownRemaining - elapsed);

        if (!IsDashing)
            return moveVelocity;

        dashTimeRemaining = Math.Max(0f, dashTimeRemaining - elapsed);
        float speed = config.Distance * Math.Max(0f, stats.DashDistanceMultiplier) / Math.Max(0.01f, config.Duration);
        return direction * speed;
    }
}
