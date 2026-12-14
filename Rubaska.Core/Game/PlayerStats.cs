namespace Rubaska.Core;

/// <summary>
/// Runtime stat modifiers of the player and their weapons. Upgrades modify
/// these values; by default everything is neutral (multipliers 1.0, bonuses 0).
/// Multipliers are additive deltas: +0.1 means +10% of the base value.
/// </summary>
class PlayerStats
{
    public float DamageMultiplier { get; set; } = 1f;
    public float CooldownMultiplier { get; set; } = 1f;
    public float AreaMultiplier { get; set; } = 1f;

    public float MoveSpeedMultiplier { get; set; } = 1f;
    public float MaxHealthBonus { get; set; }

    public int ProjectileCountBonus { get; set; }
    public float ProjectileSpeedMultiplier { get; set; } = 1f;

    public float DashCooldownMultiplier { get; set; } = 1f;
    public float DashDistanceMultiplier { get; set; } = 1f;
    public float MassMultiplier { get; set; } = 1f;

    public float ShieldCooldownMultiplier { get; set; } = 1f;
    public float ShieldPushMultiplier { get; set; } = 1f;

    public void CopyFrom(PlayerStats other)
    {
        DamageMultiplier = other.DamageMultiplier;
        CooldownMultiplier = other.CooldownMultiplier;
        AreaMultiplier = other.AreaMultiplier;
        MoveSpeedMultiplier = other.MoveSpeedMultiplier;
        MaxHealthBonus = other.MaxHealthBonus;
        ProjectileCountBonus = other.ProjectileCountBonus;
        ProjectileSpeedMultiplier = other.ProjectileSpeedMultiplier;
        DashCooldownMultiplier = other.DashCooldownMultiplier;
        DashDistanceMultiplier = other.DashDistanceMultiplier;
        MassMultiplier = other.MassMultiplier;
        ShieldCooldownMultiplier = other.ShieldCooldownMultiplier;
        ShieldPushMultiplier = other.ShieldPushMultiplier;
    }
}