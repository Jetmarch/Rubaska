namespace Rubaska.Core.Config;

/// <summary>
/// Settings for mass-based body collisions between the player and enemies
/// (loaded from the "collision" section of player.json).
/// </summary>
class CollisionConfig
{
    /// <summary>Upper cap on the mass ratio used to scale the push force.</summary>
    public float MaxPushRatio { get; set; } = 3f;

    public void CopyFrom(CollisionConfig other)
    {
        MaxPushRatio = other.MaxPushRatio;
    }
}
