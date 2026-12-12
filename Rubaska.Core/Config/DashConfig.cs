namespace Rubaska.Core.Config;

/// <summary>
/// Balance data for the built-in player dash ability. Defaults live in
/// player.json ("dash" section) and can be overridden per character via
/// <see cref="DashConfigOverride"/> in characters/&lt;type&gt;.json.
/// </summary>
class DashConfig
{
    public float Distance { get; set; } = 240f;
    public float Duration { get; set; } = 0.18f;
    public float Cooldown { get; set; } = 2.5f;

    /// <summary>Extra body mass added to the player while the dash is active.</summary>
    public float WeightBonus { get; set; } = 10f;

    public void CopyFrom(DashConfig other)
    {
        Distance = other.Distance;
        Duration = other.Duration;
        Cooldown = other.Cooldown;
        WeightBonus = other.WeightBonus;
    }
}

/// <summary>
/// Optional per-character dash overrides in characters/&lt;type&gt;.json.
/// Only fields present in JSON override the player.json defaults.
/// </summary>
class DashConfigOverride
{
    public float? Distance { get; set; }
    public float? Duration { get; set; }
    public float? Cooldown { get; set; }
    public float? WeightBonus { get; set; }

    public void CopyFrom(DashConfigOverride other)
    {
        Distance = other.Distance;
        Duration = other.Duration;
        Cooldown = other.Cooldown;
        WeightBonus = other.WeightBonus;
    }

    public void ApplyTo(DashConfig target, DashConfig defaults)
    {
        target.Distance = Distance ?? defaults.Distance;
        target.Duration = Duration ?? defaults.Duration;
        target.Cooldown = Cooldown ?? defaults.Cooldown;
        target.WeightBonus = WeightBonus ?? defaults.WeightBonus;
    }
}
