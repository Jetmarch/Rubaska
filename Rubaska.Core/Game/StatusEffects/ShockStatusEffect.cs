using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Rubaska.Core.Config;
using Rubaska.Core.Enemies;
using Rubaska.Core.Effects;

namespace Rubaska.Core.StatusEffects;

/// <summary>
/// Chain lightning with a per-enemy proc cooldown. On trigger, jumps instantly
/// to up to maxJumps nearest unvisited enemies within chainRadius for flat
/// damage without falloff. Chained hits do not trigger further chains.
/// </summary>
class ShockStatusEffect : IEnemyStatusEffect
{
    private readonly List<Enemy> visited = new List<Enemy>();
    private float cooldownRemaining;

    public bool IsActive => cooldownRemaining > 0f;

    public void Reset()
    {
        cooldownRemaining = 0f;
        visited.Clear();
    }

    public void Update(Enemy enemy, EnemyContext context, float elapsed)
    {
        if (cooldownRemaining > 0f)
            cooldownRemaining -= elapsed;
    }

    public void Apply(Enemy source, StatusEffectConfig config, EffectModifiers modifiers, WorldGrid grid, List<Enemy> chainBuffer)
    {
        if (config == null || cooldownRemaining > 0f || grid == null || chainBuffer == null)
            return;

        EffectModifiers mods = modifiers ?? EffectModifiers.Default;
        cooldownRemaining = mods.GetLightningCooldown(config);

        int maxJumps = mods.GetLightningMaxJumps(config);
        float radius = mods.GetLightningRadius(config);
        if (maxJumps <= 0 || radius <= 0f || config.Damage <= 0f)
            return;

        visited.Clear();
        visited.Add(source);

        Enemy current = source;
        for (int jump = 0; jump < maxJumps; jump++)
        {
            grid.GetEnemiesNear(current.Position, radius, chainBuffer);

            Enemy nearest = null;
            float nearestDistanceSquared = radius * radius;

            foreach (Enemy candidate in chainBuffer)
            {
                if (!candidate.IsAlive || visited.Contains(candidate))
                    continue;

                float distanceSquared = Vector2.DistanceSquared(current.Position, candidate.Position);
                if (distanceSquared <= nearestDistanceSquared)
                {
                    nearestDistanceSquared = distanceSquared;
                    nearest = candidate;
                }
            }

            if (nearest == null)
                break;

            visited.Add(nearest);
            EventBus.Raise(new LightningChainArc(current.Position, nearest.Position));
            nearest.TakeDamage(new DamageInfo(config.Damage, DamageType.Electricity,
                nearest.Position - current.Position, current.Position,
                null, mods, null, "electricity", playHitEffect: false), grid, chainBuffer);

            current = nearest;
        }
    }
}
