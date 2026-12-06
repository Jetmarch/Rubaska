namespace Rubaska.Core.Enemies;

/// <summary>
/// Movement strategy of an enemy. Implementations are discovered by
/// <see cref="EnemyBehaviorRegistry"/> through reflection and matched to the
/// "movement" key of an enemy config. New movement types (including
/// plugin-provided ones) are added by implementing this interface; no existing
/// code has to change. Unlike upgrade effects, behaviors are stateful: the
/// registry creates a fresh instance per enemy.
/// </summary>
interface IEnemyMovement
{
    /// <summary>Key matching the "movement" field of an enemy config.</summary>
    string Movement { get; }

    /// <summary>Called when the enemy (re)spawns; initializes behavior state.</summary>
    void Reset(EnemyContext context);

    void Update(EnemyContext context);

    /// <summary>Called when the enemy takes damage (e.g. teleport resets its cooldown).</summary>
    void OnDamaged() { }
}
