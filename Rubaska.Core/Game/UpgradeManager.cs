using System;
using System.Collections.Generic;
using Rubaska.Core.Config;
using Rubaska.Core.Upgrades;
using Rubaska.Core.Weapons;

namespace Rubaska.Core;

/// <summary>
/// Owns the upgrade state of a single run: which upgrades were taken and how
/// often, the resulting modifiers for enemies and the arena, and the pool of
/// choices offered on level-up (or from items). Applying an upgrade is
/// delegated to the effect handler registered for its key in
/// <see cref="UpgradeEffectsRegistry"/>; player, weapon and projectile
/// effects are written into <see cref="Player.Stats"/>.
/// </summary>
class UpgradeManager
{
    private const float MinEnemySpeedMultiplier = 0.2f;
    private const float MinWorldSizeMultiplier = 0.5f;

    private readonly Player player;
    private readonly WeaponSystem weaponSystem;
    private readonly Random random = new Random();
    private readonly Dictionary<string, int> stacks = new Dictionary<string, int>();
    private readonly Dictionary<string, float> customModifiers = new Dictionary<string, float>();
    private readonly UpgradeEffectContext context;

    public float EnemySpeedMultiplier { get; private set; } = 1f;
    public float EnemyDamageMultiplier { get; private set; } = 1f;
    public float WorldSizeMultiplier { get; private set; } = 1f;

    public float WorldWidth => ArenaConstants.WorldWidth * WorldSizeMultiplier;
    public float WorldHeight => ArenaConstants.WorldHeight * WorldSizeMultiplier;

    /// <summary>Raised when an upgrade changes the world size; listeners must rebuild size-dependent state.</summary>
    public event EventHandler WorldSizeChanged;

    public UpgradeManager(Player player, WeaponSystem weaponSystem)
    {
        this.player = player;
        this.weaponSystem = weaponSystem;
        context = new UpgradeEffectContext(this, player);
    }

    public bool HasWeapon(string weaponType)
    {
        return weaponSystem.HasWeapon(weaponType);
    }

    public IReadOnlyList<Weapon> GetWeapons(string weaponType)
    {
        return weaponSystem.GetWeapons(weaponType);
    }

    public void GrantWeapon(string weaponType)
    {
        weaponSystem.AddWeapon(weaponType);
    }

    public int GetStackCount(string upgradeId)
    {
        return stacks.TryGetValue(upgradeId, out int count) ? count : 0;
    }

    /// <summary>
    /// Picks up to <paramref name="count"/> distinct upgrades by weight from
    /// the upgrades that are currently available (e.g. weapon-specific
    /// upgrades require owning that weapon). Available upgrades stay in the
    /// pool no matter how often they were taken: stacking has no limit.
    /// </summary>
    public UpgradeDefinition[] GetChoices(int count)
    {
        List<UpgradeDefinition> pool = new List<UpgradeDefinition>();
        foreach (UpgradeDefinition candidate in GameConfig.Upgrades.Values)
        {
            if (UpgradeEffectsRegistry.TryGetEffect(candidate.Effect, out IUpgradeEffect handler)
                && handler.IsAvailable(candidate, context))
            {
                pool.Add(candidate);
            }
        }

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

    /// <summary>
    /// Applies one pick of the upgrade through its registered effect handler.
    /// An upgrade whose effect key has no handler is ignored (and not counted
    /// as taken), so a bad entry in upgrades.json cannot break a run.
    /// </summary>
    public void Apply(UpgradeDefinition upgrade)
    {
        if (!UpgradeEffectsRegistry.TryGetEffect(upgrade.Effect, out IUpgradeEffect effect))
        {
            Console.WriteLine($"No handler registered for upgrade effect '{upgrade.Effect}' (upgrade '{upgrade.Id}').");
            return;
        }

        stacks[upgrade.Id] = GetStackCount(upgrade.Id) + 1;
        effect.Apply(upgrade, context);
    }

    public void AddEnemySpeedMultiplier(float delta)
    {
        EnemySpeedMultiplier = MathF.Max(MinEnemySpeedMultiplier, EnemySpeedMultiplier + delta);
    }

    public void AddEnemyDamageMultiplier(float delta)
    {
        EnemyDamageMultiplier = MathF.Max(0f, EnemyDamageMultiplier + delta);
    }

    public void AddWorldSizeMultiplier(float delta)
    {
        WorldSizeMultiplier = MathF.Max(MinWorldSizeMultiplier, WorldSizeMultiplier + delta);
        WorldSizeChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Per-run numeric state for effects without a typed home on the manager
    /// (e.g. plugin-provided ones). Returns <paramref name="fallback"/> when
    /// the key was never set.
    /// </summary>
    public float GetModifier(string key, float fallback)
    {
        return customModifiers.TryGetValue(key, out float value) ? value : fallback;
    }

    public void SetModifier(string key, float value)
    {
        customModifiers[key] = value;
    }
}