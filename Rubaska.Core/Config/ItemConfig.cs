using System;
using Microsoft.Xna.Framework;

namespace Rubaska.Core.Config;

/// <summary>
/// Balance settings for a single equippable item (the player's additional
/// item slot). An item only reads the fields relevant to its behavior;
/// unused fields keep their defaults. Angles are in degrees, distances in pixels.
/// </summary>
class ItemConfig
{
    public string Name { get; set; } = "";

    /// <summary>Behavior key picked by ItemFactory (e.g. "shield", "medCapsule").</summary>
    public string Behavior { get; set; } = "";

    /// <summary>
    /// When true, the item is an active item used through the item input
    /// (held to engage); when false, the item is passive and works while equipped.
    /// </summary>
    public bool Active { get; set; }

    public string Tint { get; set; } = "#FFFFFF";

    /// <summary>Audio sound key; falls back to Behavior when omitted.</summary>
    public string Sound { get; set; }

    // Shield behavior: cone in front of the player that blocks incoming damage
    public float Radius { get; set; } = 120f;
    public float ConeAngleDegrees { get; set; } = 100f;

    // Shield push: pressing attack while the shield is raised knocks enemies
    // in the cone away and chains to neighbors standing behind them
    public float PushCooldown { get; set; } = 2.5f;
    public float PushForce { get; set; } = 600f;
    public float PushDuration { get; set; } = 0.25f;
    public float PushMassReference { get; set; } = 10f;
    public float PushChainRadius { get; set; } = 64f;
    public float PushChainFalloff { get; set; } = 0.8f;

    // MedCapsule behavior: fraction of max health restored when the capsule
    // saves the player from death
    public float HealFraction { get; set; } = 0.5f;

    public float ConeAngle => MathHelper.ToRadians(ConeAngleDegrees);

    private Color? cachedTint;
    public Color TintColor => cachedTint ??= ParseTint(Tint);

    private static Color ParseTint(string hex)
    {
        try
        {
            string value = hex.TrimStart('#');
            if (value.Length == 6)
                value += "FF";

            return new Color(
                Convert.ToByte(value.Substring(0, 2), 16),
                Convert.ToByte(value.Substring(2, 2), 16),
                Convert.ToByte(value.Substring(4, 2), 16),
                Convert.ToByte(value.Substring(6, 2), 16));
        }
        catch (Exception ex) when (ex is FormatException or ArgumentOutOfRangeException or ArgumentNullException)
        {
            Console.WriteLine($"Invalid item tint '{hex}', falling back to white.");
            return Color.White;
        }
    }

    public void CopyFrom(ItemConfig other)
    {
        Name = other.Name;
        Behavior = other.Behavior;
        Active = other.Active;
        Tint = other.Tint;
        Sound = other.Sound;
        cachedTint = null;
        Radius = other.Radius;
        ConeAngleDegrees = other.ConeAngleDegrees;
        PushCooldown = other.PushCooldown;
        PushForce = other.PushForce;
        PushDuration = other.PushDuration;
        PushMassReference = other.PushMassReference;
        PushChainRadius = other.PushChainRadius;
        PushChainFalloff = other.PushChainFalloff;
        HealFraction = other.HealFraction;
    }
}
