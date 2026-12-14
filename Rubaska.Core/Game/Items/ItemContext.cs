using Microsoft.Xna.Framework;

namespace Rubaska.Core.Items;

/// <summary>
/// Per-frame input for the player's active item: world-space aim direction
/// (same aim as the active weapon) and whether the item input is held.
/// </summary>
struct ItemInput
{
    public Vector2 AimDirection;
    public bool UseItemHeld;
}

/// <summary>Everything an item needs each frame.</summary>
class ItemContext
{
    public Player Player { get; set; }
    public ItemInput Input { get; set; }
}
