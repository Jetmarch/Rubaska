using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Rubaska.Core.Config;

namespace Rubaska.Screens;

/// <summary>
/// Shared per-target accent colors for upgrade UI: the level-up cards tint
/// their target strip with them, the placement screen tints placed board
/// cells the same way.
/// </summary>
static class UpgradeTargetColors
{
    private static readonly Dictionary<UpgradeTarget, Color> colors = new Dictionary<UpgradeTarget, Color>
    {
        { UpgradeTarget.Player, new Color(120, 220, 120) },
        { UpgradeTarget.Weapon, new Color(255, 200, 90) },
        { UpgradeTarget.Projectile, new Color(110, 200, 255) },
        { UpgradeTarget.Enemy, new Color(255, 110, 110) },
        { UpgradeTarget.Arena, new Color(190, 140, 255) },
    };

    public static Color For(UpgradeTarget target)
    {
        return colors.TryGetValue(target, out Color color) ? color : Color.White;
    }

    /// <summary>Color of a placed board cell; gray when the upgrade id is unknown (e.g. after a config reload).</summary>
    public static Color ForUpgrade(string upgradeId)
    {
        if (upgradeId != null && GameConfig.Upgrades.TryGetValue(upgradeId, out UpgradeDefinition upgrade))
            return For(upgrade.Target);

        return Color.Gray;
    }
}
