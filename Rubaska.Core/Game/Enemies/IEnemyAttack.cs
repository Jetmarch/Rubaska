namespace Rubaska.Core.Enemies;

/// <summary>
/// Attack strategy of an enemy. Implementations are discovered by
/// <see cref="EnemyBehaviorRegistry"/> through reflection and matched to the
/// "attack" key of an enemy config. Ranged attacks extend the basic contact
/// damage instead of replacing it. Behaviors are stateful: the registry
/// creates a fresh instance per enemy.
/// </summary>
interface IEnemyAttack
{
    /// <summary>Key matching the "attack" field of an enemy config.</summary>
    string Attack { get; }

    /// <summary>Called when the enemy (re)spawns; initializes behavior state.</summary>
    void Reset(EnemyContext context);

    void Update(EnemyContext context);
}
