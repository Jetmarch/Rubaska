using Microsoft.Xna.Framework;
using Rubaska.Core.Config;

namespace Rubaska.Core.Weapons;

/// <summary>
/// Base class for manually controlled weapons in the active slot. Ticks the
/// shared fire cooldown every frame and delegates input handling to
/// <see cref="OnActiveUpdate"/>.
/// </summary>
abstract class ActiveWeapon : Weapon
{
    protected ActiveWeapon(string type, WeaponConfig config) : base(type, config)
    {
    }

    public override void Update(GameTime gameTime, WeaponContext context)
    {
        TickCooldown((float)gameTime.ElapsedGameTime.TotalSeconds);
        OnActiveUpdate(gameTime, context);
    }

    protected virtual void OnActiveUpdate(GameTime gameTime, WeaponContext context)
    {
    }
}
