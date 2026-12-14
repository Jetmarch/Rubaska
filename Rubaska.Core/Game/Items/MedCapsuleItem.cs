using Rubaska.Core.Config;

namespace Rubaska.Core.Items;

/// <summary>
/// Passive item: one-shot. When the player's health drops to 0, the capsule
/// is consumed to restore a fraction of max health and save the player from
/// death; the item slot empties afterwards.
/// </summary>
class MedCapsuleItem : Item
{
    public MedCapsuleItem(string type, ItemConfig config) : base(type, config)
    {
    }

    public override bool TryPreventDeath(Player player)
    {
        player.Heal(player.MaxHealth * config.HealFraction);
        player.PowerUp();
        player.ConsumeItem();
        return true;
    }
}
