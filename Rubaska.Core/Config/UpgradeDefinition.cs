namespace Rubaska.Core.Config;

/// <summary>
/// Aspect of the game an upgrade acts on. Used for card styling and future
/// filtering; the mechanical hook is <see cref="UpgradeEffect"/>.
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
/// What an upgrade changes. Multiplicative effects add <see cref="UpgradeDefinition.Value"/>
/// to a multiplier that starts at 1 (0.1 = +10%, -0.1 = -10%); flat effects
/// (MaxHealth, ProjectileCount) add the raw value.
/// </summary>
enum UpgradeEffect
{
    // Player
    MoveSpeed,
    MaxHealth,

    // Weapon
    Damage,
    Cooldown,
    Area,

    // Projectile
    ProjectileCount,
    ProjectileSpeed,

    // Enemy
    EnemySpeed,
    EnemyDamage,

    // Arena
    WorldSize,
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
    public UpgradeEffect Effect { get; set; }
    public float Value { get; set; }
    public float Weight { get; set; } = 1f;
}
