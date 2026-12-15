namespace Rubaska.Core.Config;

/// <summary>
/// Placeholder particle burst played when a weapon hits an enemy.
/// Loaded from Config/effects/hit/&lt;key&gt;.json, matched by the weapon's
/// "hitEffect" key or its "behavior".
/// </summary>
class HitEffectConfig
{
    public string Tint { get; set; } = "#FFFFFF";
    public int ParticleCount { get; set; } = 6;
    public float SpeedMin { get; set; } = 60f;
    public float SpeedMax { get; set; } = 160f;
    public float LifetimeMin { get; set; } = 0.12f;
    public float LifetimeMax { get; set; } = 0.3f;
    public float ScaleMin { get; set; } = 3f;
    public float ScaleMax { get; set; } = 6f;

    /// <summary>Cone of emission around the hit direction, in degrees (360 = radial).</summary>
    public float SpreadDegrees { get; set; } = 70f;

    /// <summary>Per-enemy minimum delay between hit effects of this kind, in seconds.</summary>
    public float Cooldown { get; set; } = 0.08f;

    public float FlashScale { get; set; } = 14f;
    public float FlashDuration { get; set; } = 0.1f;
    public float DragPerSecond { get; set; } = 4f;

    public void CopyFrom(HitEffectConfig other)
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
        Cooldown = other.Cooldown;
        FlashScale = other.FlashScale;
        FlashDuration = other.FlashDuration;
        DragPerSecond = other.DragPerSecond;
    }
}
