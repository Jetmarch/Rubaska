namespace Rubaska.Core.Config;

/// <summary>
/// Aspect of the game an upgrade acts on. Used for card styling and future
/// filtering; the mechanical hook is <see cref="UpgradeDefinition.Effect"/>.
/// </summary>
enum UpgradeTarget
{
    Player,
    Arena,
    Enemy,
    Weapon,
    Projectile,
}

/// <summary>
/// Balance data for a single upgrade, loaded from Config/upgrades.json.
/// Upgrades stack without a limit: each pick applies the effect again.
/// </summary>
class UpgradeDefinition
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";

    public UpgradeTarget Target { get; set; }

    /// <summary>
    /// Optional weapon type key (e.g. "magicMissile"). For weapon-specific
    /// effects the upgrade is offered only while the player owns this weapon
    /// and applies to that weapon; for "grantWeapon" the weapon to add.
    /// </summary>
    public string Weapon { get; set; }

    /// <summary>
    /// Key of the registered effect handler that applies this upgrade
    /// (see UpgradeEffectsRegistry). Built-in keys: moveSpeed, maxHealth,
    /// damage, cooldown, area, projectileCount, projectileSpeed,
    /// enemySpeed, enemyDamage, worldSize.
    /// </summary>
    public string Effect { get; set; } = "";

    /// <summary>
    /// Effect magnitude. Multiplicative effects add it to a multiplier that
    /// starts at 1 (0.1 = +10%, -0.1 = -10%); flat effects add the raw value.
    /// The exact semantics are defined by the effect handler.
    /// </summary>
    public float Value { get; set; }

    public float Weight { get; set; } = 1f;
}
