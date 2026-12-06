using System;
using Rubaska.Core.Config;
using Rubaska.Core.Weapons;

namespace Rubaska.Core.Upgrades;

/// <summary>
/// Base for upgrades that modify a single owned weapon (the definition's
/// "weapon" field). Offered only while the player owns that weapon; the
/// effect is applied to every matching weapon instance.
/// </summary>
abstract class WeaponEffect : IUpgradeEffect
{
    public abstract string Effect { get; }

    public bool IsAvailable(UpgradeDefinition upgrade, UpgradeEffectContext context)
    {
        return upgrade.Weapon != null && context.Upgrades.HasWeapon(upgrade.Weapon);
    }

    public void Apply(UpgradeDefinition upgrade, UpgradeEffectContext context)
    {
        foreach (Weapon weapon in context.Upgrades.GetWeapons(upgrade.Weapon))
            ApplyToWeapon(upgrade, weapon.Stats);
    }

    protected abstract void ApplyToWeapon(UpgradeDefinition upgrade, WeaponStats stats);
}

/// <summary>Adds the value to the weapon's damage multiplier.</summary>
class WeaponDamageEffect : WeaponEffect
{
    public override string Effect => "weaponDamage";

    protected override void ApplyToWeapon(UpgradeDefinition upgrade, WeaponStats stats)
    {
        stats.DamageMultiplier += upgrade.Value;
    }
}

/// <summary>Adds the value (negative) to the weapon's cooldown multiplier, with a floor.</summary>
class WeaponCooldownEffect : WeaponEffect
{
    private const float MinWeaponCooldownMultiplier = 0.2f;

    public override string Effect => "weaponCooldown";

    protected override void ApplyToWeapon(UpgradeDefinition upgrade, WeaponStats stats)
    {
        stats.CooldownMultiplier = MathF.Max(MinWeaponCooldownMultiplier, stats.CooldownMultiplier + upgrade.Value);
    }
}

/// <summary>Adds the value to the weapon's area multiplier.</summary>
class WeaponAreaEffect : WeaponEffect
{
    public override string Effect => "weaponArea";

    protected override void ApplyToWeapon(UpgradeDefinition upgrade, WeaponStats stats)
    {
        stats.AreaMultiplier += upgrade.Value;
    }
}

/// <summary>Adds the value to the number of projectiles the weapon fires per shot.</summary>
class WeaponProjectilesEffect : WeaponEffect
{
    public override string Effect => "weaponProjectiles";

    protected override void ApplyToWeapon(UpgradeDefinition upgrade, WeaponStats stats)
    {
        stats.ProjectileCountBonus += (int)upgrade.Value;
    }
}

/// <summary>Adds the value to the weapon's pierce count.</summary>
class WeaponPierceEffect : WeaponEffect
{
    public override string Effect => "weaponPierce";

    protected override void ApplyToWeapon(UpgradeDefinition upgrade, WeaponStats stats)
    {
        stats.PierceBonus += (int)upgrade.Value;
    }
}

/// <summary>Adds the value to the weapon's orbital count.</summary>
class WeaponOrbitalsEffect : WeaponEffect
{
    public override string Effect => "weaponOrbitals";

    protected override void ApplyToWeapon(UpgradeDefinition upgrade, WeaponStats stats)
    {
        stats.OrbitalCountBonus += (int)upgrade.Value;
    }
}

/// <summary>Adds the value to the weapon's zone duration multiplier.</summary>
class WeaponDurationEffect : WeaponEffect
{
    public override string Effect => "weaponDuration";

    protected override void ApplyToWeapon(UpgradeDefinition upgrade, WeaponStats stats)
    {
        stats.DurationMultiplier += upgrade.Value;
    }
}