using System;
using Microsoft.Xna.Framework;

namespace Rubaska.Core;

static class Collision2D
{
    /// <summary>
    /// Circle-vs-rectangle overlap test using the closest point on the rectangle.
    /// Shared by enemies, the player and both projectile factions.
    /// </summary>
    public static bool IntersectsCircle(Rectangle bounds, Vector2 center, float radius)
    {
        float closestX = MathHelper.Clamp(center.X, bounds.Left, bounds.Right);
        float closestY = MathHelper.Clamp(center.Y, bounds.Top, bounds.Bottom);
        float dx = center.X - closestX;
        float dy = center.Y - closestY;

        return dx * dx + dy * dy <= radius * radius;
    }

    /// <summary>
    /// Point-in-cone test: <paramref name="direction"/> must be normalized,
    /// <paramref name="cosHalfAngle"/> is the cosine of the cone half-angle.
    /// Used by cone-shaped effects such as the shield item.
    /// </summary>
    public static bool IsPointInCone(Vector2 origin, Vector2 direction, float range, float cosHalfAngle, Vector2 point)
    {
        Vector2 offset = point - origin;
        float distanceSquared = offset.LengthSquared();
        if (distanceSquared > range * range)
            return false;

        if (distanceSquared < 0.0001f)
            return true;

        return Vector2.Dot(offset, direction) / MathF.Sqrt(distanceSquared) >= cosHalfAngle;
    }

    /// <summary>
    /// Thick segment (capsule of half-width <paramref name="radius"/>) against
    /// a rectangle. Used by beam weapons such as the ray gun and minigun.
    /// </summary>
    public static bool IntersectsSegment(Rectangle bounds, Vector2 start, Vector2 end, float radius)
    {
        float tMin = 0f;
        float tMax = 1f;
        if (!ClipAxis(start.X, end.X - start.X, bounds.Left - radius, bounds.Right + radius, ref tMin, ref tMax) ||
            !ClipAxis(start.Y, end.Y - start.Y, bounds.Top - radius, bounds.Bottom + radius, ref tMin, ref tMax))
        {
            return false;
        }

        float innerMin = 0f;
        float innerMax = 1f;
        if (ClipAxis(start.X, end.X - start.X, bounds.Left, bounds.Right, ref innerMin, ref innerMax) &&
            ClipAxis(start.Y, end.Y - start.Y, bounds.Top, bounds.Bottom, ref innerMin, ref innerMax))
        {
            return true;
        }

        Vector2 delta = end - start;
        float lengthSquared = delta.LengthSquared();
        if (lengthSquared < 0.0001f)
            return IntersectsCircle(bounds, start, radius);

        return CornerWithinRadius(new Vector2(bounds.Left, bounds.Top), start, delta, lengthSquared, tMin, tMax, radius)
            || CornerWithinRadius(new Vector2(bounds.Right, bounds.Top), start, delta, lengthSquared, tMin, tMax, radius)
            || CornerWithinRadius(new Vector2(bounds.Left, bounds.Bottom), start, delta, lengthSquared, tMin, tMax, radius)
            || CornerWithinRadius(new Vector2(bounds.Right, bounds.Bottom), start, delta, lengthSquared, tMin, tMax, radius);
    }

    private static bool CornerWithinRadius(Vector2 corner, Vector2 start, Vector2 delta,
        float lengthSquared, float tMin, float tMax, float radius)
    {
        float t = MathHelper.Clamp(Vector2.Dot(corner - start, delta) / lengthSquared, tMin, tMax);
        Vector2 closest = start + delta * t;
        return Vector2.DistanceSquared(closest, corner) <= radius * radius;
    }

    private static bool ClipAxis(float origin, float delta, float min, float max, ref float tMin, ref float tMax)
    {
        if (MathF.Abs(delta) < 1e-6f)
            return origin >= min && origin <= max;

        float inv = 1f / delta;
        float t1 = (min - origin) * inv;
        float t2 = (max - origin) * inv;
        if (t1 > t2)
            (t1, t2) = (t2, t1);

        tMin = MathF.Max(tMin, t1);
        tMax = MathF.Min(tMax, t2);
        return tMin <= tMax;
    }
}
