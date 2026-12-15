using System.Collections.Generic;

namespace Rubaska.Core.Config;

/// <summary>
/// Balance data for a single mission, loaded from Config/missions/&lt;id&gt;.json.
/// Carries display text plus the enemy spawn timeline that drives the arena
/// spawner for this mission.
/// </summary>
class MissionConfig
{
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";

    /// <summary>Spawn schedule; null (or no phases/events) falls back to the legacy constant-based spawner.</summary>
    public SpawnTimelineConfig Spawner { get; set; }

    /// <summary>Static arena obstacles that block movement and pathfinding.</summary>
    public List<ObstacleConfig> Obstacles { get; set; } = new List<ObstacleConfig>();

    public void CopyFrom(MissionConfig other)
    {
        Name = other.Name;
        Description = other.Description;
        Spawner = other.Spawner;
        Obstacles = other.Obstacles ?? new List<ObstacleConfig>();
    }
}
