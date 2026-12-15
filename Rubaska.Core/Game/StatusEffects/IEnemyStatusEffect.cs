using Rubaska.Core.Enemies;

namespace Rubaska.Core.StatusEffects;

/// <summary>
/// Stateful per-enemy status effect (burn, chill, shock). Instances live on
/// <see cref="EnemyStatusEffects"/> and are reset when the enemy is pooled.
/// </summary>
interface IEnemyStatusEffect
{
    bool IsActive { get; }

    void Reset();

    void Update(Enemy enemy, EnemyContext context, float elapsed);
}
