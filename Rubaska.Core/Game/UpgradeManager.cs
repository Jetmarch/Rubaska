using System;
using System.Collections.Generic;
using Rubaska.Core.Config;

namespace Rubaska.Core;

/// <summary>
/// Owns the upgrade state of a single run: which upgrades were taken and how
/// often, the resulting modifiers for enemies and the arena, and the pool of
/// choices offered on level-up (or from items). Player, weapon and projectile
/// effects are written into <see cref="Player.Stats"/>.
/// </summary>
class UpgradeManager
{
    private const float MinCooldownMultiplier = 0.2f;
    private const float MinEnemySpeedMultiplier = 0.2f;
    private const float MinWorldSizeMultiplier = 0.5f;

    private readonly Player player;
    private readonly Random random = new Random();
    private readonly Dictionary<string, int> stacks = new Dictionary<string, int>();

    public float EnemySpeedMultiplier { get; private set; } = 1f;
    public float EnemyDamageMultiplier { get; private set; } = 1f;
    public float WorldSizeMultiplier { get; private set; } = 1f;

    public float WorldWidth => ArenaConstants.WorldWidth * WorldSizeMultiplier;
    public float WorldHeight => ArenaConstants.WorldHeight * WorldSizeMultiplier;

    /// <summary>Raised when an upgrade changes the world size; listeners must rebuild size-dependent state.</summary>
    public event EventHandler WorldSizeChanged;

    public UpgradeManager(Player player)
    {
        this.player = player;
    }

    public int GetStackCount(string upgradeId)
    {
        return stacks.TryGetValue(upgradeId, out int count) ? count : 0;
    }

    /// <summary>
    /// Picks up to <paramref name="count"/> distinct upgrades by weight.
    /// Every defined upgrade stays in the pool: stacking has no limit.
    /// </summary>
    public UpgradeDefinition[] GetChoices(int count)
    {
        List<UpgradeDefinition> pool = new List<UpgradeDefinition>(GameConfig.Upgrades.Values);
        UpgradeDefinition[] choices = new UpgradeDefinition[Math.Min(count, pool.Count)];

        for (int i = 0; i < choices.Length; i++)
        {
            float totalWeight = 0f;
            foreach (UpgradeDefinition candidate in pool)
                totalWeight += MathF.Max(0f, candidate.Weight);

            UpgradeDefinition picked = pool[^1];
            float roll = (float)random.NextDouble() * totalWeight;
            foreach (UpgradeDefinition candidate in pool)
            {
                roll -= MathF.Max(0f, candidate.Weight);
                if (roll <= 0f)
                {
                    picked = candidate;
                    break;
                }
            }

            choices[i] = picked;
            pool.Remove(picked);
        }

        return choices;
    }

    // TODO: Remake Apply method taking into account open/closed principle
    // It is also worth considering the possibility of future modifications via plugins.
    // In such a scenario, identifying a specific enhancement would need to be handled using a reflection mechanism.
    public void Apply(UpgradeDefinition upgrade)
    {
        stacks[upgrade.Id] = GetStackCount(upgrade.Id) + 1;

        PlayerStats stats = player.Stats;
        switch (upgrade.Effect)
        {
            case UpgradeEffect.MoveSpeed:
                stats.MoveSpeedMultiplier += upgrade.Value;
                break;
            case UpgradeEffect.MaxHealth:
                stats.MaxHealthBonus += upgrade.Value;
                player.Heal(upgrade.Value);
                break;
            case UpgradeEffect.Damage:
                stats.DamageMultiplier += upgrade.Value;
                break;
            case UpgradeEffect.Cooldown:
                stats.CooldownMultiplier = MathF.Max(MinCooldownMultiplier, stats.CooldownMultiplier + upgrade.Value);
                break;
            case UpgradeEffect.Area:
                stats.AreaMultiplier += upgrade.Value;
                break;
            case UpgradeEffect.ProjectileCount:
                stats.ProjectileCountBonus += (int)upgrade.Value;
                break;
            case UpgradeEffect.ProjectileSpeed:
                stats.ProjectileSpeedMultiplier += upgrade.Value;
                break;
            case UpgradeEffect.EnemySpeed:
                EnemySpeedMultiplier = MathF.Max(MinEnemySpeedMultiplier, EnemySpeedMultiplier + upgrade.Value);
                break;
            case UpgradeEffect.EnemyDamage:
                EnemyDamageMultiplier = MathF.Max(0f, EnemyDamageMultiplier + upgrade.Value);
                break;
            case UpgradeEffect.WorldSize:
                WorldSizeMultiplier = MathF.Max(MinWorldSizeMultiplier, WorldSizeMultiplier + upgrade.Value);
                WorldSizeChanged?.Invoke(this, EventArgs.Empty);
                break;
        }
    }
}
