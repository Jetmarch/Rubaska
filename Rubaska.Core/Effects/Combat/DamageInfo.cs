using Microsoft.Xna.Framework;
using Rubaska.Core.Config;

namespace Rubaska.Core.Effects;

/// <summary>
/// Immutable description of a single hit against an enemy. Carries only data
/// and shared config references (never pooled objects), so it is safe to store
/// on pooled projectiles and damage zones.
/// </summary>
readonly struct DamageInfo
{
    public float Amount { get; }
    public DamageType DamageType { get; }
    public Vector2 Direction { get; }
    public Vector2 SourcePosition { get; }
    public StatusEffectConfig StatusEffect { get; }
    public EffectModifiers Modifiers { get; }
    public string HitEffectKey { get; }
    public string DeathEffectKey { get; }
    public bool PlayHitEffect { get; }

    public DamageInfo(float amount, DamageType damageType, Vector2 direction, Vector2 sourcePosition,
        StatusEffectConfig statusEffect, EffectModifiers modifiers, string hitEffectKey, string deathEffectKey,
        bool playHitEffect = true)
    {
        Amount = amount;
        DamageType = damageType;
        Direction = direction;
        SourcePosition = sourcePosition;
        StatusEffect = statusEffect;
        Modifiers = modifiers;
        HitEffectKey = hitEffectKey;
        DeathEffectKey = deathEffectKey;
        PlayHitEffect = playHitEffect;
    }

    public DamageInfo WithSecondaryHit(string deathEffectKey) =>
        new DamageInfo(Amount, DamageType, Direction, SourcePosition, null, Modifiers, null, deathEffectKey, false);

    public static DamageInfo Direct(float amount) =>
        new DamageInfo(amount, DamageType.Physical, Vector2.Zero, Vector2.Zero, null, null, null, null, false);
}
