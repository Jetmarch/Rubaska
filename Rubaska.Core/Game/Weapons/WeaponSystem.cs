using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Rubaska.Core.Config;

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
    private readonly List<Projectile> projectiles = new List<Projectile>();
    private readonly List<DamageZone> zones = new List<DamageZone>();
    private readonly ObjectPool<Projectile> projectilePool;
    private readonly ObjectPool<DamageZone> zonePool;

    private Texture2D circleTexture;
    private Texture2D ringTexture;

    public WeaponSystem(Player player)
    {
        this.player = player;

        projectilePool = new ObjectPool<Projectile>(() => new Projectile(), prewarmCount: 32);
        zonePool = new ObjectPool<DamageZone>(() => new DamageZone(), prewarmCount: 8);

        context = new WeaponContext
        {
            Player = player,
            Random = new Random(),
            Projectiles = projectiles,
            Zones = zones,
            QueryBuffer = new List<Enemy>(),
            ProjectilePool = projectilePool,
            ZonePool = zonePool,
        };
    }

    public void LoadContent(GraphicsDevice graphicsDevice)
    {
        circleTexture = CreateCircleTexture(graphicsDevice, 64, false);
        ringTexture = CreateCircleTexture(graphicsDevice, 64, true);
    }

    public void AddWeapon(string type)
    {
        WeaponConfig config = GameConfig.GetWeapon(type);
        if (config == null)
        {
            Console.WriteLine($"Unknown weapon type '{type}'.");
            return;
        }

        weapons.Add(WeaponFactory.Create(type, config));
    }

    public bool HasWeapon(string type)
    {
        return weapons.Exists(weapon => weapon.Type == type);
    }

    public IReadOnlyList<Weapon> GetWeapons(string type)
    {
        return weapons.FindAll(weapon => weapon.Type == type);
    }

    public void Update(GameTime gameTime, IReadOnlyList<Enemy> enemies, WorldGrid grid)
    {
        context.Enemies = enemies;
        context.Grid = grid;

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
        foreach (Projectile projectile in projectiles)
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

                projectile.TryHit(enemy);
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
            zone.Update(gameTime, context.Grid, context.QueryBuffer);

        for (int i = zones.Count - 1; i >= 0; i--)
        {
            if (!zones[i].IsExpired)
                continue;

            zonePool.Return(zones[i]);
            zones.RemoveAt(i);
        }
    }

    /// <summary>Zones and auras, drawn below enemies.</summary>
    public void DrawUnder(GameTime gameTime, SpriteBatch spriteBatch)
    {
        foreach (DamageZone zone in zones)
            zone.Draw(spriteBatch, circleTexture, ringTexture);

        foreach (Weapon weapon in weapons)
            weapon.DrawUnder(gameTime, spriteBatch, circleTexture, ringTexture);
    }

    /// <summary>Orbitals and projectiles, drawn above the player.</summary>
    public void DrawOver(GameTime gameTime, SpriteBatch spriteBatch)
    {
        foreach (Weapon weapon in weapons)
            weapon.DrawOver(gameTime, spriteBatch, circleTexture);

        foreach (Projectile projectile in projectiles)
            projectile.Draw(spriteBatch, circleTexture);
    }

    /// <summary>
    /// Generates a white circle (filled or ring) with antialiased edges.
    /// Pixels are premultiplied so the texture tints cleanly with the default
    /// alpha-blended SpriteBatch.
    /// </summary>
    private static Texture2D CreateCircleTexture(GraphicsDevice graphicsDevice, int size, bool ring)
    {
        Color[] data = new Color[size * size];

        float center = size / 2f;
        float outerRadius = center - 1f;
        float ringThickness = Math.Max(2f, size / 16f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x + 0.5f - center;
                float dy = y + 0.5f - center;
                float distance = MathF.Sqrt(dx * dx + dy * dy);

                float alpha;
                if (ring)
                {
                    float ringCenter = outerRadius - ringThickness / 2f;
                    alpha = MathHelper.Clamp(ringThickness / 2f + 0.5f - MathF.Abs(distance - ringCenter), 0f, 1f);
                }
                else
                {
                    alpha = MathHelper.Clamp(outerRadius + 0.5f - distance, 0f, 1f);
                }

                data[y * size + x] = Color.White * alpha;
            }
        }

        Texture2D texture = new Texture2D(graphicsDevice, size, size);
        texture.SetData(data);

        return texture;
    }
}
