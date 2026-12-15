namespace Rubaska.Core.Effects;

/// <summary>
/// Plays an enemy death effect. Implementations are discovered by
/// <see cref="DeathEffectRegistry"/> via reflection and matched by
/// <see cref="Key"/> to Config/effects/death/&lt;key&gt;.json (or the weapon's
/// "deathEffect" / "damageType").
/// </summary>
interface IDeathEffect
{
    string Key { get; }

    void Play(CombatEffectsSystem effects, in CombatDeathContext context);
}
