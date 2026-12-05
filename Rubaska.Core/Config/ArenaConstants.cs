using Microsoft.Xna.Framework;

namespace Rubaska.Core.Config;

static class ArenaConstants
{
    public const int WorldWidth = 4000;
    public const int WorldHeight = 4000;
    public const int GridCellSize = 128;
    public const int PathGridCellSize = 64;
    public const int BorderThickness = 3;

    public const float EnemySpawnInterval = 2f;
    public const int EnemySpawnBatchSize = 3;
    public const int MaxEnemies = 150;
    public const float EnemySpawnRingRadius = 900f;

    public static readonly Color GridColor = new Color(255, 255, 255, 24);
    public static readonly Color BorderColor = new Color(255, 255, 255, 96);
}
