namespace Rubaska.Core.Effects;

/// <summary>
/// Plays a weapon hit effect. Implementations are discovered by
/// <see cref="HitEffectRegistry"/> via reflection and matched by
/// <see cref="Key"/> to Config/effects/hit/&lt;key&gt;.json (or the weapon's
/// "hitEffect" / "behavior"). New hit styles add a class without changing
/// <see cref="CombatEffectsSystem"/>.
/// </summary>
interface IHitEffect
{
    string Key { get; }

    void Play(CombatEffectsSystem effects, in CombatHitContext context);
}
