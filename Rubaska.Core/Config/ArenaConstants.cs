using Microsoft.Xna.Framework;

namespace Rubaska.Core.Config;

static class ArenaConstants
{
    public const int WorldWidth = 4000;
    public const int WorldHeight = 4000;
    public const int GridCellSize = 128;
    public const int PathGridCellSize = 64;
    public const int BorderThickness = 3;

    public static readonly Color GridColor = new Color(255, 255, 255, 24);
    public static readonly Color BorderColor = new Color(255, 255, 255, 96);
}
