using System;
using Microsoft.Xna.Framework;

namespace Rubaska.Core.Config;

/// <summary>
/// Balance settings for a single weapon type. A weapon only reads the fields
/// relevant to its behavior; unused fields keep their defaults.
/// Angles are in degrees, times in seconds, distances in pixels.
/// </summary>
class WeaponConfig
{
    public string Name { get; set; } = "";
    public string Behavior { get; set; } = "projectile";
    public float Cooldown { get; set; } = 1f;
    public float Damage { get; set; } = 1f;
    public string Tint { get; set; } = "#FFFFFF";

    // Targeting for projectile and groundZone behaviors:
    // nearest | random | randomDirection | playerDirection | playerPosition
    public string Targeting { get; set; } = "nearest";

    // Projectile behavior
    public int ProjectileCount { get; set; } = 1;
    public float ProjectileSpeed { get; set; } = 500f;
    public float ProjectileRadius { get; set; } = 10f;
    public float ProjectileLifetime { get; set; } = 3f;
    public int Pierce { get; set; } = 0;
    public float SpreadDegrees { get; set; } = 0f;

    // Aura and groundZone behaviors
    public float Radius { get; set; } = 100f;
    public float TickInterval { get; set; } = 0.5f;
    public float Duration { get; set; } = 3f;

    // Orbital behavior
    public int OrbitalCount { get; set; } = 2;
    public float OrbitDistance { get; set; } = 90f;
    public float OrbitalSize { get; set; } = 14f;
    public float OrbitalAngularSpeedDegrees { get; set; } = 180f;
    public float OrbitalHitCooldown { get; set; } = 0.5f;

    public float Spread => MathHelper.ToRadians(SpreadDegrees);
    public float OrbitalAngularSpeed => MathHelper.ToRadians(OrbitalAngularSpeedDegrees);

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
            Console.WriteLine($"Invalid weapon tint '{hex}', falling back to white.");
            return Color.White;
        }
    }

    public void CopyFrom(WeaponConfig other)
    {
        Name = other.Name;
        Behavior = other.Behavior;
        Cooldown = other.Cooldown;
        Damage = other.Damage;
        Tint = other.Tint;
        cachedTint = null;
        Targeting = other.Targeting;
        ProjectileCount = other.ProjectileCount;
        ProjectileSpeed = other.ProjectileSpeed;
        ProjectileRadius = other.ProjectileRadius;
        ProjectileLifetime = other.ProjectileLifetime;
        Pierce = other.Pierce;
        SpreadDegrees = other.SpreadDegrees;
        Radius = other.Radius;
        TickInterval = other.TickInterval;
        Duration = other.Duration;
        OrbitalCount = other.OrbitalCount;
        OrbitDistance = other.OrbitDistance;
        OrbitalSize = other.OrbitalSize;
        OrbitalAngularSpeedDegrees = other.OrbitalAngularSpeedDegrees;
        OrbitalHitCooldown = other.OrbitalHitCooldown;
    }
}