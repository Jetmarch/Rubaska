using System;
using Rubaska.Core.Config;

namespace Rubaska.Core.Upgrades;

/// <summary>Adds the value to the damage multiplier of all weapons.</summary>
class DamageEffect : IUpgradeEffect
{
    public string Effect => "damage";

    public void Apply(UpgradeDefinition upgrade, UpgradeEffectContext context)
    {
        context.Player.Stats.DamageMultiplier += upgrade.Value;
    }
}

/// <summary>Adds the value (negative) to the cooldown multiplier of all weapons, with a floor.</summary>
class CooldownEffect : IUpgradeEffect
{
    private const float MinCooldownMultiplier = 0.2f;

    public string Effect => "cooldown";

    public void Apply(UpgradeDefinition upgrade, UpgradeEffectContext context)
    {
        PlayerStats stats = context.Player.Stats;
        stats.CooldownMultiplier = MathF.Max(MinCooldownMultiplier, stats.CooldownMultiplier + upgrade.Value);
    }
}

/// <summary>Adds the value to the area multiplier of all weapons.</summary>
class AreaEffect : IUpgradeEffect
{
    public string Effect => "area";

    public void Apply(UpgradeDefinition upgrade, UpgradeEffectContext context)
    {
        context.Player.Stats.AreaMultiplier += upgrade.Value;
    }
}