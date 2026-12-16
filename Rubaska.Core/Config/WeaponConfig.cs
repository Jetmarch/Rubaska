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

    /// <summary>
    /// When true, the weapon goes into the single manually aimed and fired
    /// active slot instead of firing automatically.
    /// </summary>
    public bool Active { get; set; }

    public float Cooldown { get; set; } = 1f;
    public float Damage { get; set; } = 1f;
    public string Tint { get; set; } = "#FFFFFF";

    public DamageType DamageType { get; set; } = DamageType.Physical;

    /// <summary>Visual death effect key; falls back to DamageType when omitted.</summary>
    public string DeathEffect { get; set; }

    /// <summary>Visual hit effect key; falls back to Behavior when omitted.</summary>
    public string HitEffect { get; set; }

    /// <summary>Audio sound key; falls back to Behavior when omitted.</summary>
    public string Sound { get; set; }

    /// <summary>Status effect id from Config/effects/status/ or an inline config object.</summary>
    public WeaponEffectReference Effect { get; set; }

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

    // Sword behavior (uses Radius as the cone range)
    public float ConeAngleDegrees { get; set; } = 80f;

    // Rifle behavior
    public int MagazineSize { get; set; } = 25;
    public float ReloadTime { get; set; } = 1.5f;

    // Spin-up beam behaviors: rayGun (uses Radius as range, BeamWidth as thickness,
    // TickInterval as damage tick) and minigun (uses Cooldown as shot interval)
    public float BeamWidth { get; set; } = 18f;
    // How fast the aim follows the cursor, in degrees per second
    public float AimTurnSpeedDegrees { get; set; } = 360f;
    public float SpinUpTime { get; set; } = 0.5f;
    public float SpinDownTime { get; set; } = 0.3f;
    public float HolsterSpeedMultiplier { get; set; } = 0.85f;
    public float FiringSpeedMultiplier { get; set; } = 0.25f;

    public float Spread => MathHelper.ToRadians(SpreadDegrees);
    public float OrbitalAngularSpeed => MathHelper.ToRadians(OrbitalAngularSpeedDegrees);
    public float ConeAngle => MathHelper.ToRadians(ConeAngleDegrees);
    public float AimTurnSpeed => MathHelper.ToRadians(AimTurnSpeedDegrees);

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
        Active = other.Active;
        Cooldown = other.Cooldown;
        Damage = other.Damage;
        Tint = other.Tint;
        DamageType = other.DamageType;
        DeathEffect = other.DeathEffect;
        HitEffect = other.HitEffect;
        Sound = other.Sound;
        Effect = other.Effect;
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
        ConeAngleDegrees = other.ConeAngleDegrees;
        MagazineSize = other.MagazineSize;
        ReloadTime = other.ReloadTime;
        BeamWidth = other.BeamWidth;
        AimTurnSpeedDegrees = other.AimTurnSpeedDegrees;
        SpinUpTime = other.SpinUpTime;
        SpinDownTime = other.SpinDownTime;
        HolsterSpeedMultiplier = other.HolsterSpeedMultiplier;
        FiringSpeedMultiplier = other.FiringSpeedMultiplier;
    }
}