namespace Rubaska.Core.Config;

/// <summary>
/// Numeric parameters of a weapon's on-hit status effect (burn, chill, shock).
/// Loaded from Config/effects/status/&lt;id&gt;.json or defined inline in a
/// weapon's "effect" object; each damage type reads only the fields it uses.
/// </summary>
class StatusEffectConfig
{
    // Chain lightning
    public float Damage { get; set; } = 1f;
    public float ChainRadius { get; set; } = 160f;
    public int MaxJumps { get; set; } = 3;
    public float Cooldown { get; set; } = 0.75f;

    // Burn
    public float DamagePerSecond { get; set; } = 1f;
    public float TickInterval { get; set; } = 0.5f;

    // Shared by burn and chill
    public float Duration { get; set; } = 3f;
    public int MaxStacks { get; set; } = 3;

    // Chill
    public float SlowPerStack { get; set; } = 0.2f;
    public float MinSpeedMultiplier { get; set; } = 0.15f;
    public float StunDuration { get; set; } = 1.5f;

    // Living-enemy status overlay
    public string Tint { get; set; } = "#FFFFFF";
    public float OverlayAlpha { get; set; } = 0.45f;

    public void CopyFrom(StatusEffectConfig other)
    {
        Damage = other.Damage;
        ChainRadius = other.ChainRadius;
        MaxJumps = other.MaxJumps;
        Cooldown = other.Cooldown;
        DamagePerSecond = other.DamagePerSecond;
        TickInterval = other.TickInterval;
        Duration = other.Duration;
        MaxStacks = other.MaxStacks;
        SlowPerStack = other.SlowPerStack;
        MinSpeedMultiplier = other.MinSpeedMultiplier;
        StunDuration = other.StunDuration;
        Tint = other.Tint;
        OverlayAlpha = other.OverlayAlpha;
    }
}
