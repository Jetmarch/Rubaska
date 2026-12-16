using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Rubaska.Core.Audio;
using Rubaska.Core.Config;
using Rubaska.Core.Rendering;

namespace Rubaska.Core.Weapons;

/// <summary>
/// Persistent weapon: orbs circle the player and damage enemies on contact.
/// Each enemy has its own hit cooldown so a single pass does not drain it
/// every frame.
/// </summary>
class OrbitalWeapon : Weapon
{
    private readonly Dictionary<Enemy, float> hitCooldowns = new Dictionary<Enemy, float>();
    private readonly List<Enemy> cooldownSnapshot = new List<Enemy>();

    private float angle;
    private Vector2 lastCenter;
    private float lastDistance;
    private int lastCount;
    private ISynthVoice loopVoice;

    public OrbitalWeapon(string type, WeaponConfig config) : base(type, config)
    {
    }

    public override void Update(GameTime gameTime, WeaponContext context)
    {
        float elapsed = (float)gameTime.ElapsedGameTime.TotalSeconds;

        loopVoice ??= context.Audio?.PlaySynth(SoundKey);

        angle += config.OrbitalAngularSpeed * elapsed;

        PlayerStats stats = context.Player.Stats;
        lastCenter = context.Player.Position;
        lastDistance = config.OrbitDistance * stats.AreaMultiplier * Stats.AreaMultiplier;
        lastCount = Math.Max(1, config.OrbitalCount + Stats.OrbitalCountBonus);
        float damage = config.Damage * stats.DamageMultiplier * Stats.DamageMultiplier;

        UpdateHitCooldowns(elapsed);

        for (int i = 0; i < lastCount; i++)
        {
            Vector2 orbitalPosition = GetOrbitalPosition(i);

            context.Grid.GetEnemiesNear(orbitalPosition, config.OrbitalSize + QueryPadding, context.QueryBuffer);
            foreach (Enemy enemy in context.QueryBuffer)
            {
                if (!enemy.IsAlive || hitCooldowns.ContainsKey(enemy))
                    continue;
                if (!enemy.IntersectsCircle(orbitalPosition, config.OrbitalSize))
                    continue;

                enemy.TakeDamage(CreateDamageInfo(damage, enemy.Position - orbitalPosition, orbitalPosition, context.EffectModifiers), context.Grid, context.ChainBuffer);
                hitCooldowns[enemy] = config.OrbitalHitCooldown * Stats.CooldownMultiplier;
            }
        }
    }

    private void UpdateHitCooldowns(float elapsed)
    {
        cooldownSnapshot.Clear();
        cooldownSnapshot.AddRange(hitCooldowns.Keys);

        foreach (Enemy enemy in cooldownSnapshot)
        {
            float remaining = hitCooldowns[enemy] - elapsed;
            if (remaining <= 0f || !enemy.IsAlive)
                hitCooldowns.Remove(enemy);
            else
                hitCooldowns[enemy] = remaining;
        }
    }

    private Vector2 GetOrbitalPosition(int index)
    {
        float orbitalAngle = angle + MathHelper.TwoPi * index / lastCount;
        Vector2 offset = new Vector2(MathF.Cos(orbitalAngle), MathF.Sin(orbitalAngle));

        return lastCenter + offset * lastDistance;
    }

    public override void DrawOver(GameTime gameTime, BillboardRenderer renderer, ArenaCamera camera, ArenaLighting lighting, Texture2D circleTexture)
    {
        if (lastDistance <= 0f)
            return;

        float diameter = config.OrbitalSize * 2f;
        Vector2 origin = new Vector2(0.5f);

        for (int i = 0; i < lastCount; i++)
        {
            Vector2 orbitalPosition = GetOrbitalPosition(i);
            renderer.DrawSprite(camera, circleTexture, null, orbitalPosition, 20f, diameter, diameter, origin, 0f, config.TintColor, additive: true);
            lighting.SubmitPointLight(orbitalPosition, 20f, config.TintColor, 70f, 0.6f);
        }
    }
}
