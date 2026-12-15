using System;
using Microsoft.Xna.Framework;
using Rubaska.Core.Config;

namespace Rubaska.Core.Enemies;

/// <summary>
/// Slime-style movement: the enemy stands still for a pause, then hops in a
/// straight line toward the player's position (with spread), repeating the
/// cycle. The hop plays a visual arc via the enemy's draw offset; the
/// gameplay position moves linearly.
/// </summary>
class JumpMovement : EnemyMovement
{
    private enum Phase { Pause, Jump }

    class JumpParams
    {
        public float JumpSpeed { get; set; } = 400f;
        public float PauseDuration { get; set; } = 0.6f;
        public float PauseJitter { get; set; } = 0.4f;
        public float JumpHeight { get; set; } = 32f;
        public float Spread { get; set; } = 80f;
    }

    public override string Movement => "jump";

    private JumpParams jumpParams;
    private Phase phase;
    private float phaseTime;
    private Vector2 jumpStart;
    private Vector2 jumpTarget;
    private float jumpDuration;

    public override void Reset(EnemyContext context)
    {
        jumpParams = context.GetParams<JumpParams>("jump");
        phase = Phase.Pause;
        phaseTime = jumpParams.PauseDuration * (0.5f + (float)context.Random.NextDouble() * 0.5f);
        context.Enemy.VisualYOffset = 0f;
    }

    public override void Update(EnemyContext context)
    {
        if (phase == Phase.Pause)
            UpdatePause(context);
        else
            UpdateJump(context);
    }

    private void UpdatePause(EnemyContext context)
    {
        Enemy enemy = context.Enemy;
        EnemyConfig config = enemy.Config;

        enemy.Velocity = ComputeSeparation(enemy, context.Neighbors, config.SeparationRadius) * config.SeparationSpeed * enemy.StatusSpeedMultiplier;
        enemy.Position += enemy.Velocity * context.Elapsed;
        enemy.VisualYOffset = 0f;
        enemy.PlayIdleAnimation();

        phaseTime -= context.Elapsed;
        if (phaseTime > 0f)
            return;

        float angle = (float)(context.Random.NextDouble() * MathHelper.TwoPi);
        float spread = (float)context.Random.NextDouble() * jumpParams.Spread;

        jumpStart = enemy.Position;
        jumpTarget = context.Player.Position + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * spread;

        float distance = Vector2.Distance(jumpStart, jumpTarget);
        jumpDuration = Math.Max(distance / (jumpParams.JumpSpeed * context.Upgrades.EnemySpeedMultiplier * enemy.StatusSpeedMultiplier), 0.1f);

        phase = Phase.Jump;
        phaseTime = 0f;
    }

    private void UpdateJump(EnemyContext context)
    {
        Enemy enemy = context.Enemy;

        phaseTime += context.Elapsed;
        float t = Math.Min(phaseTime / jumpDuration, 1f);

        enemy.Position = Vector2.Lerp(jumpStart, jumpTarget, t);
        enemy.Velocity = (jumpTarget - jumpStart) / jumpDuration;
        enemy.VisualYOffset = -jumpParams.JumpHeight * MathF.Sin(MathHelper.Pi * t);
        enemy.PlayRunAnimation();

        Vector2 hop = jumpTarget - jumpStart;
        if (hop.LengthSquared() > 0.0001f)
            enemy.Heading = Vector2.Normalize(hop);

        if (t >= 1f)
        {
            phase = Phase.Pause;
            phaseTime = jumpParams.PauseDuration * (1f + (float)context.Random.NextDouble() * jumpParams.PauseJitter);
            enemy.VisualYOffset = 0f;
        }
    }
}
