using Rubaska.Core.Config;

namespace Rubaska.Core.Upgrades;

/// <summary>
/// Adds a new weapon (the definition's "weapon" field) to the player's
/// arsenal. Offered only while the weapon is not yet owned.
/// </summary>
class GrantWeaponEffect : IUpgradeEffect
{
    public string Effect => "grantWeapon";

    public bool IsAvailable(UpgradeDefinition upgrade, UpgradeEffectContext context)
    {
        return upgrade.Weapon != null && !context.Upgrades.HasWeapon(upgrade.Weapon);
    }

    public void Apply(UpgradeDefinition upgrade, UpgradeEffectContext context)
    {
        context.Upgrades.GrantWeapon(upgrade.Weapon);
    }
}