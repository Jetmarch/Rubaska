using Microsoft.Xna.Framework;
using Rubaska.Core.Audio;

namespace Rubaska.Core.Items;

/// <summary>
/// Per-frame input for the player's active item: world-space aim direction
/// (same aim as the active weapon), whether the item input is held and
/// whether the attack input was newly pressed.
/// </summary>
struct ItemInput
{
    public Vector2 AimDirection;
    public bool UseItemHeld;
    public bool AttackPressed;
}

/// <summary>Everything an item needs each frame.</summary>
class ItemContext
{
    public Player Player { get; set; }
    public IAudioService Audio { get; set; }
    public ItemInput Input { get; set; }
    public WorldGrid Grid { get; set; }
}
