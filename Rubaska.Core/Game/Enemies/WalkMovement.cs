using Microsoft.Xna.Framework;
using Rubaska.Core.Config;

namespace Rubaska.Core.Enemies;

/// <summary>
/// Default movement: steers toward the player through the flow field with a
/// limited turn rate, plus neighbor separation.
/// </summary>
class WalkMovement : EnemyMovement
{
    public override string Movement => "walk";

    public override void Update(EnemyContext context)
    {
        Enemy enemy = context.Enemy;
        EnemyConfig config = enemy.Config;

        Vector2 desiredDirection = GetChaseDirection(context);

        if (enemy.Heading == Vector2.Zero)
            enemy.Heading = desiredDirection != Vector2.Zero ? desiredDirection : Vector2.UnitX;

        if (desiredDirection != Vector2.Zero)
            enemy.Heading = RotateToward(enemy.Heading, desiredDirection, config.TurnSpeed * context.Elapsed);

        enemy.Velocity = enemy.Heading * config.Speed * context.Upgrades.EnemySpeedMultiplier * enemy.StatusSpeedMultiplier
            + ComputeSeparation(enemy, context.Neighbors, config.SeparationRadius) * config.SeparationSpeed * enemy.StatusSpeedMultiplier;
        enemy.Position += enemy.Velocity * context.Elapsed;

        enemy.PlayRunAnimation();
    }
}
