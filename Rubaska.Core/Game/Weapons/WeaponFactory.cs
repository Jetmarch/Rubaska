using System;
using Rubaska.Core.Config;

namespace Rubaska.Core.Weapons;

/// <summary>
/// Creates weapon instances from a config, picking the behavior class by the
/// config's "behavior" field.
/// </summary>
static class WeaponFactory
{
    public static Weapon Create(string type, WeaponConfig config)
    {
        switch (config.Behavior)
        {
            case "projectile":
                return new ProjectileWeapon(type, config);
            case "aura":
                return new AuraWeapon(type, config);
            case "groundZone":
                return new GroundZoneWeapon(type, config);
            case "orbital":
                return new OrbitalWeapon(type, config);
            case "sword":
                return new SwordWeapon(type, config);
            case "rifle":
                return new RifleWeapon(type, config);
            case "rayGun":
                return new RayGunWeapon(type, config);
            case "minigun":
                return new MinigunWeapon(type, config);
            default:
                Console.WriteLine($"Unknown weapon behavior '{config.Behavior}', falling back to projectile.");
                return new ProjectileWeapon(type, config);
        }
    }
}