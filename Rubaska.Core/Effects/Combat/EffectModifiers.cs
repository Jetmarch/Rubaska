using System;
using Rubaska.Core.Config;

namespace Rubaska.Core.Effects;

/// <summary>
/// Per-run upgrade modifiers for elemental status effects, owned by
/// <see cref="UpgradeManager"/>. PlayerStats.DamageMultiplier intentionally
/// affects only direct weapon hits, never status effect damage.
/// </summary>
class EffectModifiers
{
    private const float MinLightningCooldownMultiplier = 0.2f;

    public static readonly EffectModifiers Default = new EffectModifiers();

    public float BurnDamageMultiplier { get; set; } = 1f;
    public float BurnDurationBonus { get; set; }
    public int BurnMaxStacksBonus { get; set; }

    public float IceSlowBonus { get; set; }
    public float IceDurationBonus { get; set; }
    public float IceStunDurationBonus { get; set; }

    public int LightningJumpsBonus { get; set; }
    public float LightningRadiusMultiplier { get; set; } = 1f;
    public float LightningCooldownMultiplier { get; set; } = 1f;

    public float GetBurnDamagePerSecond(StatusEffectConfig config) =>
        config.DamagePerSecond * BurnDamageMultiplier;

    public float GetBurnDuration(StatusEffectConfig config) =>
        Math.Max(0.1f, config.Duration + BurnDurationBonus);

    public int GetBurnMaxStacks(StatusEffectConfig config) =>
        Math.Max(1, config.MaxStacks + BurnMaxStacksBonus);

    public int GetIceMaxStacks(StatusEffectConfig config) =>
        Math.Max(1, config.MaxStacks);

    public float GetIceSlowPerStack(StatusEffectConfig config) =>
        Math.Max(0f, config.SlowPerStack + IceSlowBonus);

    public float GetIceDuration(StatusEffectConfig config) =>
        Math.Max(0.1f, config.Duration + IceDurationBonus);

    public float GetIceStunDuration(StatusEffectConfig config) =>
        Math.Max(0.1f, config.StunDuration + IceStunDurationBonus);

    public int GetLightningMaxJumps(StatusEffectConfig config) =>
        Math.Max(0, config.MaxJumps + LightningJumpsBonus);

    public float GetLightningRadius(StatusEffectConfig config) =>
        Math.Max(0f, config.ChainRadius * LightningRadiusMultiplier);

    public float GetLightningCooldown(StatusEffectConfig config) =>
        Math.Max(0.05f, config.Cooldown * Math.Max(MinLightningCooldownMultiplier, LightningCooldownMultiplier));
}
