using Rubaska.Core.Config;

namespace Rubaska.Core.Upgrades;

/// <summary>Adds the value (negative) to the enemy move speed multiplier.</summary>
class EnemySpeedEffect : IUpgradeEffect
{
    public string Effect => "enemySpeed";

    public void Apply(UpgradeDefinition upgrade, UpgradeEffectContext context)
    {
        context.Upgrades.AddEnemySpeedMultiplier(upgrade.Value);
    }
}

/// <summary>Adds the value (negative) to the enemy contact damage multiplier.</summary>
class EnemyDamageEffect : IUpgradeEffect
{
    public string Effect => "enemyDamage";

    public void Apply(UpgradeDefinition upgrade, UpgradeEffectContext context)
    {
        context.Upgrades.AddEnemyDamageMultiplier(upgrade.Value);
    }
}