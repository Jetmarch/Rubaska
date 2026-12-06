using Rubaska.Core.Config;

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