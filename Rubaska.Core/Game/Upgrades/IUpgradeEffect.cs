using Rubaska.Core.Config;

namespace Rubaska.Core.Upgrades;

/// <summary>
/// Applies one upgrade effect. Implementations are discovered by
/// <see cref="UpgradeEffectsRegistry"/> through reflection and matched to
/// upgrades by <see cref="Effect"/> — the "effect" key in upgrades.json.
/// New effects (including plugin-provided ones) are added by implementing
/// this interface; no existing code has to change.
/// Handlers are shared across runs and must be stateless: per-run state
/// lives on the <see cref="UpgradeManager"/> (typed properties or its
/// generic modifier store).
/// </summary>
interface IUpgradeEffect
{
    /// <summary>Key matching the "effect" field of an upgrade definition.</summary>
    string Effect { get; }

    /// <summary>
    /// Whether the upgrade can currently be offered (e.g. weapon-specific
    /// upgrades require owning that weapon). The default is always offered.
    /// </summary>
    bool IsAvailable(UpgradeDefinition upgrade, UpgradeEffectContext context) => true;

    void Apply(UpgradeDefinition upgrade, UpgradeEffectContext context);
}