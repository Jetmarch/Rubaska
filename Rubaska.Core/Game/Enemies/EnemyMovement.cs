using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace Rubaska.Core.Enemies;

/// <summary>
/// Base class for movement behaviors with shared steering helpers.
/// </summary>
abstract class EnemyMovement : IEnemyMovement
{
    public abstract string Movement { get; }

    public virtual void Reset(EnemyContext context) { }

    public virtual void OnDamaged() { }

    public abstract void Update(EnemyContext context);

    /// <summary>Flow-field direction, falling back to the straight line to the player.</summary>
    protected static Vector2 GetChaseDirection(EnemyContext context)
    {
        if (context.PathDirection != Vector2.Zero)
            return context.PathDirection;

        Vector2 toPlayer = context.Player.Position - context.Enemy.Position;
        return toPlayer.LengthSquared() > 0.0001f ? Vector2.Normalize(toPlayer) : Vector2.Zero;
    }

    protected static Vector2 RotateToward(Vector2 current, Vector2 target, float maxRadians)
    {
        float currentAngle = MathF.Atan2(current.Y, current.X);
        float targetAngle = MathF.Atan2(target.Y, target.X);
        float difference = MathHelper.WrapAngle(targetAngle - currentAngle);

        if (MathF.Abs(difference) <= maxRadians)
            return target;

        float angle = currentAngle + Math.Sign(difference) * maxRadians;
        return new Vector2(MathF.Cos(angle), MathF.Sin(angle));
    }

    protected static Vector2 ComputeSeparation(Enemy self, IReadOnlyList<Enemy> neighbors, float radius)
    {
        Vector2 separation = Vector2.Zero;

        foreach (Enemy other in neighbors)
        {
            if (other == self || !other.IsAlive)
                continue;

            Vector2 offset = self.Position - other.Position;
            float distance = offset.Length();

            if (distance > 0.001f && distance < radius)
                separation += Vector2.Normalize(offset) * (1f - distance / radius);
        }

        return separation;
    }
}
