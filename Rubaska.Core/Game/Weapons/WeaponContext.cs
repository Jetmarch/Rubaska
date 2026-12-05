using System;
using System.Collections.Generic;

namespace Rubaska.Core.Weapons;

/// <summary>
/// Everything a weapon needs each frame: the player, the enemy list,
/// the spatial grid for broad-phase queries, and the shared collections
/// that fired projectiles and zones are added to.
/// </summary>
class WeaponContext
{
    public Player Player { get; set; }
    public IReadOnlyList<Enemy> Enemies { get; set; }
    public WorldGrid Grid { get; set; }
    public Random Random { get; set; }
    public List<Projectile> Projectiles { get; set; }
    public List<DamageZone> Zones { get; set; }
    public List<Enemy> QueryBuffer { get; set; }
}
