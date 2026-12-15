using Rubaska.Core.Config;

namespace Rubaska.Core.Upgrades;

/// <summary>
/// Base class for elemental status effect upgrades: offered only while the
/// player owns at least one weapon dealing <see cref="RequiredDamageType"/>.
/// Mutates the run's <see cref="UpgradeManager.Effects"/> modifiers.
/// </summary>
abstract class DamageTypeUpgradeEffect : IUpgradeEffect
{
    protected abstract DamageType RequiredDamageType { get; }

    public abstract string Effect { get; }

    public bool IsAvailable(UpgradeDefinition upgrade, UpgradeEffectContext context) =>
        context.Upgrades.HasDamageType(RequiredDamageType);

    public abstract void Apply(UpgradeDefinition upgrade, UpgradeEffectContext context);
}

class BurnDamageEffect : DamageTypeUpgradeEffect
{
    protected override DamageType RequiredDamageType => DamageType.Fire;
    public override string Effect => "burnDamage";

    public override void Apply(UpgradeDefinition upgrade, UpgradeEffectContext context)
    {
        context.Upgrades.Effects.BurnDamageMultiplier += upgrade.Value;
    }
}

class BurnDurationEffect : DamageTypeUpgradeEffect
{
    protected override DamageType RequiredDamageType => DamageType.Fire;
    public override string Effect => "burnDuration";

    public override void Apply(UpgradeDefinition upgrade, UpgradeEffectContext context)
    {
        context.Upgrades.Effects.BurnDurationBonus += upgrade.Value;
    }
}

class BurnMaxStacksEffect : DamageTypeUpgradeEffect
{
    protected override DamageType RequiredDamageType => DamageType.Fire;
    public override string Effect => "burnMaxStacks";

    public override void Apply(UpgradeDefinition upgrade, UpgradeEffectContext context)
    {
        context.Upgrades.Effects.BurnMaxStacksBonus += (int)upgrade.Value;
    }
}

class IceSlowEffect : DamageTypeUpgradeEffect
{
    protected override DamageType RequiredDamageType => DamageType.Ice;
    public override string Effect => "iceSlow";

    public override void Apply(UpgradeDefinition upgrade, UpgradeEffectContext context)
    {
        context.Upgrades.Effects.IceSlowBonus += upgrade.Value;
    }
}

class IceDurationEffect : DamageTypeUpgradeEffect
{
    protected override DamageType RequiredDamageType => DamageType.Ice;
    public override string Effect => "iceDuration";

    public override void Apply(UpgradeDefinition upgrade, UpgradeEffectContext context)
    {
        context.Upgrades.Effects.IceDurationBonus += upgrade.Value;
    }
}

class IceStunDurationEffect : DamageTypeUpgradeEffect
{
    protected override DamageType RequiredDamageType => DamageType.Ice;
    public override string Effect => "iceStunDuration";

    public override void Apply(UpgradeDefinition upgrade, UpgradeEffectContext context)
    {
        context.Upgrades.Effects.IceStunDurationBonus += upgrade.Value;
    }
}

class LightningJumpsEffect : DamageTypeUpgradeEffect
{
    protected override DamageType RequiredDamageType => DamageType.Electricity;
    public override string Effect => "lightningJumps";

    public override void Apply(UpgradeDefinition upgrade, UpgradeEffectContext context)
    {
        context.Upgrades.Effects.LightningJumpsBonus += (int)upgrade.Value;
    }
}

class LightningRadiusEffect : DamageTypeUpgradeEffect
{
    protected override DamageType RequiredDamageType => DamageType.Electricity;
    public override string Effect => "lightningRadius";

    public override void Apply(UpgradeDefinition upgrade, UpgradeEffectContext context)
    {
        context.Upgrades.Effects.LightningRadiusMultiplier += upgrade.Value;
    }
}

class LightningCooldownEffect : DamageTypeUpgradeEffect
{
    protected override DamageType RequiredDamageType => DamageType.Electricity;
    public override string Effect => "lightningCooldown";

    public override void Apply(UpgradeDefinition upgrade, UpgradeEffectContext context)
    {
        context.Upgrades.Effects.LightningCooldownMultiplier += upgrade.Value;
    }
}
