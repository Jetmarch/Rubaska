using System;
using Microsoft.Xna.Framework;
using Rubaska.Core.Audio;
using Rubaska.Core.Config;

namespace Rubaska.Core.Enemies;

/// <summary>
/// Bull-charge movement: slowly accelerates toward the player; once past a
/// speed threshold the heading locks and the enemy rushes straight for a
/// fixed time, then stops to recover and starts a new cycle.
/// </summary>
class ChargeMovement : EnemyMovement
{
    private enum Phase { Accelerate, Rush, Recover }

    class ChargeParams
    {
        public float Acceleration { get; set; } = 300f;
        public float MaxSpeed { get; set; } = 560f;
        public float RushDuration { get; set; } = 1.1f;
        public float RecoverDuration { get; set; } = 0.8f;
        public float TurnLockFraction { get; set; } = 0.5f;
    }

    public override string Movement => "charge";

    private ChargeParams chargeParams;
    private Phase phase;
    private float speed;
    private float phaseTime;
    private Vector2 lockedHeading;

    public override void Reset(EnemyContext context)
    {
        chargeParams = context.GetParams<ChargeParams>("charge");
        phase = Phase.Accelerate;
        speed = 0f;
        phaseTime = 0f;
    }

    public override void Update(EnemyContext context)
    {
        switch (phase)
        {
            case Phase.Accelerate:
                UpdateAccelerate(context);
                break;
            case Phase.Rush:
                UpdateRush(context);
                break;
            case Phase.Recover:
                UpdateRecover(context);
                break;
        }
    }

    private void UpdateAccelerate(EnemyContext context)
    {
        Enemy enemy = context.Enemy;
        EnemyConfig config = enemy.Config;

        Vector2 desiredDirection = GetChaseDirection(context);

        if (enemy.Heading == Vector2.Zero)
            enemy.Heading = desiredDirection != Vector2.Zero ? desiredDirection : Vector2.UnitX;

        if (desiredDirection != Vector2.Zero)
            enemy.Heading = RotateToward(enemy.Heading, desiredDirection, config.TurnSpeed * context.Elapsed);

        speed = MathF.Min(speed + chargeParams.Acceleration * context.Elapsed * enemy.StatusSpeedMultiplier, chargeParams.MaxSpeed);
        enemy.Velocity = enemy.Heading * speed * context.Upgrades.EnemySpeedMultiplier * enemy.StatusSpeedMultiplier
            + ComputeSeparation(enemy, context.Neighbors, config.SeparationRadius) * config.SeparationSpeed * enemy.StatusSpeedMultiplier;
        enemy.Position += enemy.Velocity * context.Elapsed;
        enemy.PlayRunAnimation();

        if (speed >= chargeParams.MaxSpeed * chargeParams.TurnLockFraction)
        {
            phase = Phase.Rush;
            phaseTime = chargeParams.RushDuration;
            lockedHeading = enemy.Heading;

            string cue = string.IsNullOrEmpty(config.Sound) ? "enemyCharge" : config.Sound;
            context.Audio?.PlayCue(cue, gain: 0.7f);
        }
    }

    private void UpdateRush(EnemyContext context)
    {
        Enemy enemy = context.Enemy;

        speed = MathF.Min(speed + chargeParams.Acceleration * context.Elapsed * enemy.StatusSpeedMultiplier, chargeParams.MaxSpeed);
        enemy.Heading = lockedHeading;
        enemy.Velocity = lockedHeading * speed * context.Upgrades.EnemySpeedMultiplier * enemy.StatusSpeedMultiplier;
        enemy.Position += enemy.Velocity * context.Elapsed;
        enemy.PlayRunAnimation();

        phaseTime -= context.Elapsed;
        if (phaseTime <= 0f)
        {
            phase = Phase.Recover;
            phaseTime = chargeParams.RecoverDuration;
            speed = 0f;
        }
    }

    private void UpdateRecover(EnemyContext context)
    {
        Enemy enemy = context.Enemy;

        enemy.Velocity = Vector2.Zero;
        enemy.PlayIdleAnimation();

        phaseTime -= context.Elapsed;
        if (phaseTime <= 0f)
            phase = Phase.Accelerate;
    }
}
