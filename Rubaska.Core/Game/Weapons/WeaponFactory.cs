using System;
using Rubaska.Core.Config;

namespace Rubaska.Core.Weapons;

/// <summary>
/// Creates weapon instances from a config, picking the behavior class by the
/// config's "behavior" field.
/// </summary>
static class WeaponFactory
{
    public static Weapon Create(WeaponConfig config)
    {
        switch (config.Behavior)
        {
            case "projectile":
                return new ProjectileWeapon(config);
            case "aura":
                return new AuraWeapon(config);
            case "groundZone":
                return new GroundZoneWeapon(config);
            case "orbital":
                return new OrbitalWeapon(config);
            default:
                Console.WriteLine($"Unknown weapon behavior '{config.Behavior}', falling back to projectile.");
                return new ProjectileWeapon(config);
        }
    }
}
