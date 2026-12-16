using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Rubaska.Core.Audio;
using Rubaska.Core.Rendering;

namespace Rubaska.Core.Enemies;

/// <summary>
/// Owns enemy projectiles: spawning, movement, hits against the player and
/// drawing. Mirrors the projectile part of WeaponSystem.
/// </summary>
class EnemyProjectileManager
{
    private readonly List<EnemyProjectile> projectiles = new List<EnemyProjectile>();
    private readonly ObjectPool<EnemyProjectile> pool = new ObjectPool<EnemyProjectile>(() => new EnemyProjectile(), prewarmCount: 16);

    private Texture2D circleTexture;

    public void LoadContent(GraphicsDevice graphicsDevice)
    {
        circleTexture = TextureFactory.CreateCircle(graphicsDevice, 32, false);
    }

    public void Spawn(Vector2 position, Vector2 direction, float speed, float damage, float radius, float lifetime)
    {
        EnemyProjectile projectile = pool.Get();
        projectile.Reset(position, direction, speed, damage, radius, lifetime);
        projectiles.Add(projectile);
    }

    public void Update(GameTime gameTime, Player player, UpgradeManager upgrades, IAudioService audio = null)
    {
        foreach (EnemyProjectile projectile in projectiles)
        {
            projectile.Update(gameTime);
            if (!projectile.IsActive)
                continue;

            if (player.IsAlive)
                projectile.TryHit(player, upgrades.EnemyDamageMultiplier, audio);
        }

        for (int i = projectiles.Count - 1; i >= 0; i--)
        {
            if (projectiles[i].IsActive)
                continue;

            pool.Return(projectiles[i]);
            projectiles.RemoveAt(i);
        }
    }

    public void Clear()
    {
        foreach (EnemyProjectile projectile in projectiles)
            pool.Return(projectile);
        projectiles.Clear();
    }

    public void Draw(BillboardRenderer renderer, ArenaCamera camera, ArenaLighting lighting)
    {
        foreach (EnemyProjectile projectile in projectiles)
            projectile.Draw(renderer, camera, lighting, circleTexture);
    }
}
