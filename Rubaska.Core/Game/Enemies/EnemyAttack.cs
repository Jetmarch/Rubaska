namespace Rubaska.Core.Enemies;

/// <summary>
/// Base class for attack behaviors.
/// </summary>
abstract class EnemyAttack : IEnemyAttack
{
    public abstract string Attack { get; }

    public virtual void Reset(EnemyContext context) { }

    public abstract void Update(EnemyContext context);
}
