using Rubaska.Core.Config;

namespace Rubaska.Core.Upgrades;

/// <summary>Adds the value to the world size multiplier, resizing the arena.</summary>
class WorldSizeEffect : IUpgradeEffect
{
    public string Effect => "worldSize";

    public void Apply(UpgradeDefinition upgrade, UpgradeEffectContext context)
    {
        context.Upgrades.AddWorldSizeMultiplier(upgrade.Value);
    }
}