namespace Rubaska.Core;

/// <summary>
/// Runtime stat multipliers applied to all weapons. Level-ups and passive
/// items will modify these values; by default everything is neutral (1.0).
/// </summary>
class PlayerStats
{
    public float DamageMultiplier { get; set; } = 1f;
    public float CooldownMultiplier { get; set; } = 1f;
    public float AreaMultiplier { get; set; } = 1f;
}
