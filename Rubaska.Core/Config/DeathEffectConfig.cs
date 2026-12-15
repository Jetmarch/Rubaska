namespace Rubaska.Core.Config;

/// <summary>
/// Placeholder particle burst played when an enemy dies.
/// Loaded from Config/effects/death/&lt;key&gt;.json, matched by the weapon's
/// "deathEffect" key or its "damageType".
/// </summary>
class DeathEffectConfig
{
    public string Tint { get; set; } = "#FFFFFF";
    public int ParticleCount { get; set; } = 18;
    public float SpeedMin { get; set; } = 90f;
    public float SpeedMax { get; set; } = 260f;
    public float LifetimeMin { get; set; } = 0.25f;
    public float LifetimeMax { get; set; } = 0.6f;
    public float ScaleMin { get; set; } = 4f;
    public float ScaleMax { get; set; } = 9f;
    public float SpreadDegrees { get; set; } = 360f;
    public float FlashScale { get; set; } = 42f;
    public float FlashDuration { get; set; } = 0.22f;
    public float DragPerSecond { get; set; } = 3f;

    /// <summary>Skip the Die flipbook animation and return the enemy to the pool immediately.</summary>
    public bool HideBody { get; set; }

    public void CopyFrom(DeathEffectConfig other)
    {
        Tint = other.Tint;
        ParticleCount = other.ParticleCount;
        SpeedMin = other.SpeedMin;
        SpeedMax = other.SpeedMax;
        LifetimeMin = other.LifetimeMin;
        LifetimeMax = other.LifetimeMax;
        ScaleMin = other.ScaleMin;
        ScaleMax = other.ScaleMax;
        SpreadDegrees = other.SpreadDegrees;
        FlashScale = other.FlashScale;
        FlashDuration = other.FlashDuration;
        DragPerSecond = other.DragPerSecond;
        HideBody = other.HideBody;
    }
}
