using Rubaska.Core.Config;

namespace Rubaska.Core.Upgrades;

/// <summary>
/// One level-up card as offered to the player: the upgrade itself plus the
/// shape rolled for it, which must be placed on the run's
/// <see cref="UpgradeBoard"/> before the upgrade takes effect.
/// </summary>
class UpgradeOffer
{
    public UpgradeDefinition Upgrade { get; }
    public UpgradeShape Shape { get; }

    public UpgradeOffer(UpgradeDefinition upgrade, UpgradeShape shape)
    {
        Upgrade = upgrade;
        Shape = shape;
    }
}
