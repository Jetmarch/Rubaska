namespace Rubaska.Core.Weapons;

/// <summary>
/// Runtime stat modifiers of a single weapon instance, stacked by
/// weapon-specific upgrades. Combined multiplicatively with the global
/// <see cref="PlayerStats"/> at fire time; by default everything is neutral.
/// </summary>
class WeaponStats
{
    public float DamageMultiplier { get; set; } = 1f;

    /// <summary>Scales the fire cooldown, the aura tick interval and the orbital re-hit delay.</summary>
    public float CooldownMultiplier { get; set; } = 1f;

    /// <summary>Scales the aura/zone radius, the orbit distance and the projectile size.</summary>
    public float AreaMultiplier { get; set; } = 1f;

    public int ProjectileCountBonus { get; set; }
    public int PierceBonus { get; set; }
    public int OrbitalCountBonus { get; set; }
    public float DurationMultiplier { get; set; } = 1f;
}