using Rubaska.Core.Config;

namespace Rubaska.Core.Upgrades;

/// <summary>Adds the value to the number of projectiles fired per shot.</summary>
class ProjectileCountEffect : IUpgradeEffect
{
    public string Effect => "projectileCount";

    public void Apply(UpgradeDefinition upgrade, UpgradeEffectContext context)
    {
        context.Player.Stats.ProjectileCountBonus += (int)upgrade.Value;
    }
}

/// <summary>Adds the value to the projectile speed multiplier.</summary>
class ProjectileSpeedEffect : IUpgradeEffect
{
    public string Effect => "projectileSpeed";

    public void Apply(UpgradeDefinition upgrade, UpgradeEffectContext context)
    {
        context.Player.Stats.ProjectileSpeedMultiplier += upgrade.Value;
    }
}