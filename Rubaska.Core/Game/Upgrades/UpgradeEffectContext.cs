namespace Rubaska.Core.Upgrades;

/// <summary>
/// Everything an upgrade effect needs to apply itself: the player (with
/// <see cref="Player.Stats"/>) and the run's upgrade manager for
/// enemy/arena modifiers and plugin-defined per-run state.
/// </summary>
class UpgradeEffectContext
{
    public UpgradeManager Upgrades { get; }
    public Player Player { get; }

    public UpgradeEffectContext(UpgradeManager upgrades, Player player)
    {
        Upgrades = upgrades;
        Player = player;
    }
}