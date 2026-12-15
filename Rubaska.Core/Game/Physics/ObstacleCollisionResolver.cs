using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace Rubaska.Core.Physics;

/// <summary>
/// Pushes collision bodies out of static box obstacles on the ground plane
/// (circle-vs-AABB along the minimum penetration axis).
/// </summary>
class ObstacleCollisionResolver
{
    public void Resolve(ICollisionBody body, IReadOnlyList<Obstacle> obstacles, Rectangle worldBounds)
    {
        if (obstacles == null || obstacles.Count == 0)
            return;

        for (int i = 0; i < obstacles.Count; i++)
        {
            Rectangle bounds = obstacles[i].Bounds;
            GetBodyCircle(body, out Vector2 center, out float radius);

            float closestX = MathHelper.Clamp(center.X, bounds.Left, bounds.Right);
            float closestY = MathHelper.Clamp(center.Y, bounds.Top, bounds.Bottom);
            float dx = center.X - closestX;
            float dy = center.Y - closestY;
            float distanceSquared = dx * dx + dy * dy;

            Vector2 push;
            if (distanceSquared > 0.0001f)
            {
                float distance = MathF.Sqrt(distanceSquared);
                if (distance >= radius)
                    continue;

                float penetration = radius - distance;
                push = new Vector2(dx / distance, dy / distance) * penetration;
            }
            else if (center.X > bounds.Left && center.X < bounds.Right
                && center.Y > bounds.Top && center.Y < bounds.Bottom)
            {
                float left = center.X - bounds.Left + radius;
                float right = bounds.Right - center.X + radius;
                float top = center.Y - bounds.Top + radius;
                float bottom = bounds.Bottom - center.Y + radius;
                float min = MathF.Min(MathF.Min(left, right), MathF.Min(top, bottom));

                if (min == left) push = new Vector2(-left, 0f);
                else if (min == right) push = new Vector2(right, 0f);
                else if (min == top) push = new Vector2(0f, -top);
                else push = new Vector2(0f, bottom);
            }
            else
            {
                continue;
            }

            Vector2 position = body.Position + push;
            position.X = MathHelper.Clamp(position.X, worldBounds.Left, worldBounds.Right);
            position.Y = MathHelper.Clamp(position.Y, worldBounds.Top, worldBounds.Bottom);
            body.Position = position;
        }
    }

    private static void GetBodyCircle(ICollisionBody body, out Vector2 center, out float radius)
    {
        Rectangle bounds = body.BoundingRectangle;
        center = new Vector2(bounds.Center.X, bounds.Center.Y);
        radius = bounds.Width * 0.5f;
    }
}
