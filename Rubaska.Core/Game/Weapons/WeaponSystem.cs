using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Rubaska.Core.Audio;
using Rubaska.Core.Config;
using Rubaska.Core.Effects;
using Rubaska.Core.Rendering;

namespace Rubaska.Core.Weapons;

/// <summary>
/// Owns the player's weapons and everything they spawn. Updates weapons,
/// moves projectiles, ticks damage zones, resolves hits through the world
/// grid and draws it all (zones and auras under enemies, the rest above).
/// </summary>
class WeaponSystem
{
    private readonly Player player;
    private readonly WeaponContext context;

    private readonly List<Weapon> weapons = new List<Weapon>();
    private readonly List<PlayerProjectile> projectiles = new List<PlayerProjectile>();
    private readonly List<DamageZone> zones = new List<DamageZone>();
    private readonly ObjectPool<PlayerProjectile> projectilePool;
    private readonly ObjectPool<DamageZone> zonePool;

    private Weapon activeWeapon;
    public Weapon ActiveWeapon => activeWeapon;

    public EffectModifiers EffectModifiers
    {
        get => context.EffectModifiers;
        set => context.EffectModifiers = value;
    }

    private Texture2D circleTexture;
    private Texture2D ringTexture;

    public WeaponSystem(Player player, IAudioService audio = null)
    {
        this.player = player;

        projectilePool = new ObjectPool<PlayerProjectile>(() => new PlayerProjectile(), prewarmCount: 32);
        zonePool = new ObjectPool<DamageZone>(() => new DamageZone(), prewarmCount: 8);

        context = new WeaponContext
        {
            Player = player,
            Audio = audio,
            Random = new Random(),
            Projectiles = projectiles,
            Zones = zones,
            QueryBuffer = new List<Enemy>(),
            ChainBuffer = new List<Enemy>(),
            ProjectilePool = projectilePool,
            ZonePool = zonePool,
        };
    }

    public void LoadContent(GraphicsDevice graphicsDevice)
    {
        circleTexture = TextureFactory.CreateCircle(graphicsDevice, 64, false);
        ringTexture = TextureFactory.CreateCircle(graphicsDevice, 64, true);
    }

    public void AddWeapon(string type)
    {
        WeaponConfig config = GameConfig.GetWeapon(type);
        if (config == null)
        {
            Console.WriteLine($"Unknown weapon type '{type}'.");
            return;
        }

        Weapon weapon = WeaponFactory.Create(type, config);
        weapon.SetAudio(context.Audio);
        if (weapon.IsActive)
        {
            if (activeWeapon != null)
            {
                activeWeapon.OnUnequipped(player);
                weapons.Remove(activeWeapon);
            }
            activeWeapon = weapon;
            activeWeapon.OnEquipped(player);
        }

        weapons.Add(weapon);
    }

    public bool HasWeapon(string type)
    {
        return weapons.Exists(weapon => weapon.Type == type);
    }

    public bool HasDamageType(DamageType damageType)
    {
        for (int i = 0; i < weapons.Count; i++)
        {
            if (weapons[i].DamageType == damageType)
                return true;
        }

        return false;
    }

    public IReadOnlyList<Weapon> GetWeapons(string type)
    {
        return weapons.FindAll(weapon => weapon.Type == type);
    }

    public void Update(GameTime gameTime, WeaponInput input, IReadOnlyList<Enemy> enemies, WorldGrid grid)
    {
        context.Enemies = enemies;
        context.Grid = grid;
        context.Input = input;

        if (player.IsAlive)
        {
            foreach (Weapon weapon in weapons)
                weapon.Update(gameTime, context);
        }

        UpdateProjectiles(gameTime);
        UpdateZones(gameTime);
    }

    private void UpdateProjectiles(GameTime gameTime)
    {
        foreach (PlayerProjectile projectile in projectiles)
        {
            projectile.Update(gameTime);
            if (!projectile.IsActive)
                continue;

            context.Grid.GetEnemiesNear(projectile.Position,
                projectile.Radius + Weapon.QueryPadding, context.QueryBuffer);

            foreach (Enemy enemy in context.QueryBuffer)
            {
                if (!enemy.IsAlive)
                    continue;
                if (!enemy.IntersectsCircle(projectile.Position, projectile.Radius))
                    continue;

                projectile.TryHit(enemy, context.Grid, context.ChainBuffer);
                if (!projectile.IsActive)
                    break;
            }
        }

        for (int i = projectiles.Count - 1; i >= 0; i--)
        {
            if (projectiles[i].IsActive)
                continue;

            projectilePool.Return(projectiles[i]);
            projectiles.RemoveAt(i);
        }
    }

    private void UpdateZones(GameTime gameTime)
    {
        foreach (DamageZone zone in zones)
            zone.Update(gameTime, context.Grid, context.QueryBuffer, context.ChainBuffer);

        for (int i = zones.Count - 1; i >= 0; i--)
        {
            if (!zones[i].IsExpired)
                continue;

            zonePool.Return(zones[i]);
            zones.RemoveAt(i);
        }
    }

    public void Clear()
    {
        foreach (PlayerProjectile projectile in projectiles)
            projectilePool.Return(projectile);
        projectiles.Clear();

        foreach (DamageZone zone in zones)
            zonePool.Return(zone);
        zones.Clear();
    }

    /// <summary>Ground zones and auras, drawn below units.</summary>
    public void DrawUnder(GameTime gameTime, BillboardRenderer renderer, ArenaCamera camera)
    {
        foreach (DamageZone zone in zones)
            zone.Draw(renderer, camera, circleTexture, ringTexture);

        foreach (Weapon weapon in weapons)
            weapon.DrawUnder(gameTime, renderer, camera, circleTexture, ringTexture);
    }

    /// <summary>Orbitals, beams and projectiles, drawn above the ground.</summary>
    public void DrawOver(GameTime gameTime, BillboardRenderer renderer, ArenaCamera camera, ArenaLighting lighting)
    {
        foreach (Weapon weapon in weapons)
            weapon.DrawOver(gameTime, renderer, camera, lighting, circleTexture);

        foreach (PlayerProjectile projectile in projectiles)
            projectile.Draw(renderer, camera, lighting, circleTexture, projectile.Color);
    }
}
