using Microsoft.Xna.Framework;

namespace Rubaska.Core.Physics;

/// <summary>
/// Minimal physical body contract needed by <see cref="BodyCollisionResolver"/>:
/// world position, current velocity, hitbox bounds and body mass.
/// </summary>
interface ICollisionBody
{
    Vector2 Position { get; set; }
    Vector2 Velocity { get; }
    Rectangle BoundingRectangle { get; }
    float Mass { get; }
}
