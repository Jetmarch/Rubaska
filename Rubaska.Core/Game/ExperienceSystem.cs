using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Rubaska.Core.Audio;
using Rubaska.Core.Rendering;

namespace Rubaska.Core;

/// <summary>
/// Owns the experience orbs dropped by killed enemies: spawns, magnet-pulls
/// them toward the player and grants experience on pickup.
/// </summary>
class ExperienceSystem
{
    private const int OrbTextureSize = 32;
    private const int PrewarmCount = 8;

    private readonly List<ExperienceOrb> orbs = new List<ExperienceOrb>();
    private ObjectPool<ExperienceOrb> orbPool;
    private Texture2D orbTexture;
    private float pickupSoundCooldown;

    public IAudioService Audio { get; set; }

    public void LoadContent(GraphicsDevice graphicsDevice)
    {
        orbTexture = CreateOrbTexture(graphicsDevice);
        orbPool = new ObjectPool<ExperienceOrb>(() => new ExperienceOrb(), PrewarmCount);
    }

    public void SpawnOrb(Vector2 position, float value)
    {
        ExperienceOrb orb = orbPool.Get();
        orb.Reset(position, value);
        orbs.Add(orb);
    }

    public void Update(GameTime gameTime, Player player)
    {
        if (!player.IsAlive)
            return;

        float elapsed = (float)gameTime.ElapsedGameTime.TotalSeconds;
        if (pickupSoundCooldown > 0f)
            pickupSoundCooldown = Math.Max(0f, pickupSoundCooldown - elapsed);

        for (int i = orbs.Count - 1; i >= 0; i--)
        {
            if (!orbs[i].Update(gameTime, player))
                continue;

            player.AddExperience(orbs[i].Value);
            if (pickupSoundCooldown <= 0f)
            {
                pickupSoundCooldown = 0.05f;
                Audio?.PlayCue("orbPickup", gain: 0.6f, pitch: (float)(Random.Shared.NextDouble() * 0.24 - 0.12));
            }
            orbPool.Return(orbs[i]);
            orbs.RemoveAt(i);
        }
    }

    public void Clear()
    {
        foreach (ExperienceOrb orb in orbs)
            orbPool.Return(orb);
        orbs.Clear();
    }

    public void Draw(GameTime gameTime, BillboardRenderer renderer, ArenaCamera camera)
    {
        foreach (ExperienceOrb orb in orbs)
            orb.Draw(gameTime, renderer, camera, orbTexture);
    }

    private static Texture2D CreateOrbTexture(GraphicsDevice graphicsDevice)
    {
        Texture2D texture = new Texture2D(graphicsDevice, OrbTextureSize, OrbTextureSize);

        Color[] data = new Color[OrbTextureSize * OrbTextureSize];
        Vector2 center = new Vector2(OrbTextureSize / 2f - 0.5f);
        float radius = OrbTextureSize / 2f;

        for (int y = 0; y < OrbTextureSize; y++)
        {
            for (int x = 0; x < OrbTextureSize; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), center);
                float alpha = MathHelper.Clamp(1f - distance / radius, 0f, 1f);
                alpha = alpha * alpha * (3f - 2f * alpha);
                data[y * OrbTextureSize + x] = Color.White * alpha;
            }
        }

        texture.SetData(data);
        return texture;
    }
}