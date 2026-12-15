namespace Rubaska.Core.Config;

/// <summary>
/// Static box obstacle on the arena floor (center X/Y in gameplay coordinates,
/// footprint width/depth and visual height in world units).
/// </summary>
class ObstacleConfig
{
    public float X { get; set; }
    public float Y { get; set; }
    public float Width { get; set; } = 96f;
    public float Depth { get; set; } = 96f;
    public float Height { get; set; } = 72f;
    public string Color { get; set; } = "#8A7F70";

    public void CopyFrom(ObstacleConfig other)
    {
        X = other.X;
        Y = other.Y;
        Width = other.Width;
        Depth = other.Depth;
        Height = other.Height;
        Color = other.Color;
    }
}
