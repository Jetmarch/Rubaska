using System.Collections.Generic;

namespace Rubaska.Core.Config;

/// <summary>
/// Spawn schedule of a mission, loaded from the "spawner" section of
/// Config/missions/&lt;id&gt;.json. Interval phases spawn batches while they
/// are active; events fire once at their scheduled time. When the section is
/// absent or empty, the arena falls back to the legacy constant-based spawner
/// (see ArenaConstants).
/// </summary>
class SpawnTimelineConfig
{
    public List<SpawnPhaseConfig> Phases { get; set; } = new List<SpawnPhaseConfig>();
    public List<SpawnEventConfig> Events { get; set; } = new List<SpawnEventConfig>();
}

/// <summary>
/// Repeated spawning window in mission seconds: between <see cref="From"/> and
/// <see cref="To"/> a batch of <see cref="BatchSize"/> enemies of one type
/// spawns every <see cref="Interval"/> seconds.
/// </summary>
class SpawnPhaseConfig
{
    /// <summary>Enemy type key (Config/enemies/&lt;type&gt;.json); unknown types fall back to the default enemy.</summary>
    public string EnemyType { get; set; }

    public float From { get; set; }
    public float To { get; set; }
    public float Interval { get; set; } = 1f;
    public int BatchSize { get; set; } = 1;

    /// <summary>Spawn ring radius in pixels around the player; null uses the arena default.</summary>
    public float? RingRadius { get; set; }

    /// <summary>Optional per-stat multipliers applied on top of the enemy type's base config.</summary>
    public EnemyStatMultipliers StatMultipliers { get; set; }
}

/// <summary>One-shot spawn of <see cref="Count"/> enemies at a fixed mission time.</summary>
class SpawnEventConfig
{
    public float Time { get; set; }

    /// <summary>Enemy type key (Config/enemies/&lt;type&gt;.json); unknown types fall back to the default enemy.</summary>
    public string EnemyType { get; set; }

    public int Count { get; set; } = 1;

    /// <summary>Spawn ring radius in pixels around the player; null uses the arena default.</summary>
    public float? RingRadius { get; set; }

    /// <summary>Optional per-stat multipliers applied on top of the enemy type's base config.</summary>
    public EnemyStatMultipliers StatMultipliers { get; set; }
}
