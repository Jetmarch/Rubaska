using System;
using Rubaska.Core.Config;
using Rubaska.Core.Items;

namespace Rubaska.Core.Upgrades;

/// <summary>
/// Base for shield upgrades: offered only while the player has a shield equipped.
/// </summary>
abstract class ShieldEffect : IUpgradeEffect
{
    public abstract string Effect { get; }

    public bool IsAvailable(UpgradeDefinition upgrade, UpgradeEffectContext context)
    {
        return context.Player.Item is ShieldItem;
    }

    public abstract void Apply(UpgradeDefinition upgrade, UpgradeEffectContext context);
}

/// <summary>Adds the value (negative) to the shield push cooldown multiplier, with a floor.</summary>
class ShieldCooldownEffect : ShieldEffect
{
    private const float MinCooldownMultiplier = 0.2f;

    public override string Effect => "shieldCooldown";

    public override void Apply(UpgradeDefinition upgrade, UpgradeEffectContext context)
    {
        PlayerStats stats = context.Player.Stats;
        stats.ShieldCooldownMultiplier = MathF.Max(MinCooldownMultiplier, stats.ShieldCooldownMultiplier + upgrade.Value);
    }
}

/// <summary>Adds the value to the shield push force multiplier.</summary>
class ShieldPushForceEffect : ShieldEffect
{
    public override string Effect => "shieldPushForce";

    public override void Apply(UpgradeDefinition upgrade, UpgradeEffectContext context)
    {
        PlayerStats stats = context.Player.Stats;
        stats.ShieldPushMultiplier = MathF.Max(0f, stats.ShieldPushMultiplier + upgrade.Value);
    }
}
