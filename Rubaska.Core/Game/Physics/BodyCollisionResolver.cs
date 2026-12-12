using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Rubaska.Core.Config;

namespace Rubaska.Core.Physics;

/// <summary>
/// Resolves mass-based body collisions between the player and enemies.
/// Bodies cannot overlap: the heavier body pushes the lighter one (ties go to
/// the player). The push speed scales with the mass ratio, capped by
/// <see cref="CollisionConfig.MaxPushRatio"/>. A body pinned against the world
/// border transfers the remaining push back to the other body.
/// </summary>
class BodyCollisionResolver
{
    private const float QueryMargin = 64f;

    private readonly CollisionConfig config;
    private readonly List<Enemy> queryBuffer = new List<Enemy>();

    public BodyCollisionResolver(CollisionConfig config)
    {
        this.config = config;
    }

    public void ResolvePlayerEnemies(Player player, WorldGrid grid, Rectangle worldBounds, float elapsed)
    {
        if (!player.IsAlive)
            return;

        GetBodyCircle(player, out Vector2 playerCenter, out float playerRadius);
        grid.GetEnemiesNear(playerCenter, playerRadius + QueryMargin, queryBuffer);

        foreach (Enemy enemy in queryBuffer)
        {
            if (!enemy.IsAlive)
                continue;

            ResolvePair(player, enemy, worldBounds, elapsed);
        }
    }

    public void ResolvePair(ICollisionBody player, ICollisionBody enemy, Rectangle worldBounds, float elapsed)
    {
        GetBodyCircle(player, out Vector2 playerCenter, out float playerRadius);
        GetBodyCircle(enemy, out Vector2 enemyCenter, out float enemyRadius);

        Vector2 delta = enemyCenter - playerCenter;
        float minDistance = playerRadius + enemyRadius;
        float distanceSquared = delta.LengthSquared();
        if (distanceSquared >= minDistance * minDistance)
            return;

        float distance = MathF.Sqrt(distanceSquared);
        Vector2 normal = distance > 0.001f ? delta / distance : Vector2.UnitX;
        float penetration = minDistance - distance;

        if (player.Mass >= enemy.Mass)
        {
            float approachSpeed = MathF.Max(0f, Vector2.Dot(player.Velocity, normal));
            float pushRatio = ComputePushRatio(player.Mass, enemy.Mass);
            float pushDistance = penetration + approachSpeed * (pushRatio - 1f) * elapsed;

            MoveWithBorderFallback(enemy, player, normal * pushDistance, worldBounds);
        }
        else
        {
            float approachSpeed = MathF.Max(0f, Vector2.Dot(enemy.Velocity, -normal));
            float pushRatio = ComputePushRatio(enemy.Mass, player.Mass);
            float pushDistance = penetration + approachSpeed * (pushRatio - 1f) * elapsed;

            MoveWithBorderFallback(player, enemy, -normal * pushDistance, worldBounds);
        }
    }

    private float ComputePushRatio(float pusherMass, float targetMass)
    {
        if (targetMass <= 0f)
            return MathF.Max(1f, config.MaxPushRatio);

        return MathHelper.Clamp(pusherMass / targetMass, 1f, MathF.Max(1f, config.MaxPushRatio));
    }

    private static void MoveWithBorderFallback(ICollisionBody movable, ICollisionBody other, Vector2 displacement, Rectangle worldBounds)
    {
        movable.Position = ClampToWorld(movable.Position + displacement, worldBounds);

        GetBodyCircle(movable, out Vector2 movableCenter, out float movableRadius);
        GetBodyCircle(other, out Vector2 otherCenter, out float otherRadius);

        Vector2 delta = movableCenter - otherCenter;
        float minDistance = movableRadius + otherRadius;
        float distance = delta.Length();
        if (distance >= minDistance)
            return;

        Vector2 normal = distance > 0.001f ? delta / distance : Vector2.Zero;
        if (normal.LengthSquared() < 0.5f)
        {
            normal = displacement.LengthSquared() > 0.0001f ? Vector2.Normalize(displacement) : Vector2.UnitX;
        }

        float remaining = minDistance - distance;
        other.Position = ClampToWorld(other.Position - normal * remaining, worldBounds);
    }

    private static void GetBodyCircle(ICollisionBody body, out Vector2 center, out float radius)
    {
        Rectangle bounds = body.BoundingRectangle;
        center = new Vector2(bounds.Center.X, bounds.Center.Y);
        radius = bounds.Width * 0.5f;
    }

    private static Vector2 ClampToWorld(Vector2 position, Rectangle worldBounds)
    {
        position.X = MathHelper.Clamp(position.X, worldBounds.Left, worldBounds.Right);
        position.Y = MathHelper.Clamp(position.Y, worldBounds.Top, worldBounds.Bottom);
        return position;
    }
}
