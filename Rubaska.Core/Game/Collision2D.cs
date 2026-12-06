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
}
