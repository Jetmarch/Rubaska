using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Rubaska.Core.Config;

namespace Rubaska.Core;

/// <summary>
/// Static arena obstacle: a 2D footprint on the ground plane with a visual 3D
/// height. Blocks navigation through <see cref="WorldGrid"/> and pushes bodies
/// out through <see cref="ObstacleCollisionResolver"/>.
/// </summary>
class Obstacle
{
    public Rectangle Bounds { get; }
    public float Height { get; }
    public Color Color { get; }

    public Vector3 Center3D => new Vector3(Bounds.Center.X, Height * 0.5f, Bounds.Center.Y);

    public Obstacle(ObstacleConfig config)
    {
        int width = (int)MathHelper.Max(4f, config.Width);
        int depth = (int)MathHelper.Max(4f, config.Depth);
        Bounds = new Rectangle(
            (int)System.MathF.Round(config.X - width * 0.5f),
            (int)System.MathF.Round(config.Y - depth * 0.5f),
            width, depth);
        Height = MathHelper.Max(4f, config.Height);
        Color = ConfigColor.Parse(config.Color, new Color(138, 127, 112));
    }

    public void ApplyToGrid(WorldGrid grid, float agentRadius)
    {
        int pad = (int)System.MathF.Ceiling(agentRadius);
        grid.SetWalkable(new Rectangle(
            Bounds.X - pad, Bounds.Y - pad,
            Bounds.Width + pad * 2, Bounds.Height + pad * 2), false);
    }

    public static List<Obstacle> BuildList(IReadOnlyList<ObstacleConfig> configs)
    {
        List<Obstacle> obstacles = new List<Obstacle>();
        if (configs == null)
            return obstacles;

        foreach (ObstacleConfig config in configs)
        {
            if (config != null)
                obstacles.Add(new Obstacle(config));
        }

        return obstacles;
    }
}
