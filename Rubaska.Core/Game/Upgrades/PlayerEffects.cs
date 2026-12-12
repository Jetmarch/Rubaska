using Rubaska.Core.Config;

using System;

namespace Rubaska.Core.Upgrades;

/// <summary>Adds the value to the player's move speed multiplier.</summary>
class MoveSpeedEffect : IUpgradeEffect
{
    public string Effect => "moveSpeed";

    public void Apply(UpgradeDefinition upgrade, UpgradeEffectContext context)
    {
        context.Player.Stats.MoveSpeedMultiplier += upgrade.Value;
    }
}

/// <summary>Adds the value to the player's max health and heals by the same amount.</summary>
class MaxHealthEffect : IUpgradeEffect
{
    public string Effect => "maxHealth";

    public void Apply(UpgradeDefinition upgrade, UpgradeEffectContext context)
    {
        context.Player.Stats.MaxHealthBonus += upgrade.Value;
        context.Player.Heal(upgrade.Value);
    }
}

/// <summary>Adds the value (negative) to the dash cooldown multiplier, with a floor.</summary>
class DashCooldownEffect : IUpgradeEffect
{
    private const float MinCooldownMultiplier = 0.2f;

    public string Effect => "dashCooldown";

    public void Apply(UpgradeDefinition upgrade, UpgradeEffectContext context)
    {
        PlayerStats stats = context.Player.Stats;
        stats.DashCooldownMultiplier = MathF.Max(MinCooldownMultiplier, stats.DashCooldownMultiplier + upgrade.Value);
    }
}

/// <summary>Adds the value to the player's dash distance multiplier.</summary>
class DashDistanceEffect : IUpgradeEffect
{
    private const float MinDistanceMultiplier = 0.2f;

    public string Effect => "dashDistance";

    public void Apply(UpgradeDefinition upgrade, UpgradeEffectContext context)
    {
        PlayerStats stats = context.Player.Stats;
        stats.DashDistanceMultiplier = MathF.Max(MinDistanceMultiplier, stats.DashDistanceMultiplier + upgrade.Value);
    }
}

/// <summary>Adds the value to the player's body mass multiplier.</summary>
class MassEffect : IUpgradeEffect
{
    private const float MinMassMultiplier = 0.2f;

    public string Effect => "mass";

    public void Apply(UpgradeDefinition upgrade, UpgradeEffectContext context)
    {
        PlayerStats stats = context.Player.Stats;
        stats.MassMultiplier = MathF.Max(MinMassMultiplier, stats.MassMultiplier + upgrade.Value);
    }
}