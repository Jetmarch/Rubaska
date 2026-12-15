using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Rubaska.Core.Config;
using Rubaska.Core.Enemies;
using Rubaska.Core.Effects;

namespace Rubaska.Core.StatusEffects;

/// <summary>
/// Stacking damage-over-time. Reapplying adds a stack up to the cap and
/// refreshes the shared duration timer for all stacks. Burn damage is not
/// scaled by PlayerStats.DamageMultiplier.
/// </summary>
class BurnStatusEffect : IEnemyStatusEffect
{
    private StatusEffectConfig config;
    private EffectModifiers modifiers = EffectModifiers.Default;
    private int stacks;
    private float timeRemaining;
    private float tickRemaining;

    public bool IsActive => stacks > 0;

    public void Reset()
    {
        config = null;
        modifiers = EffectModifiers.Default;
        stacks = 0;
        timeRemaining = 0f;
        tickRemaining = 0f;
    }

    public void Apply(StatusEffectConfig config, EffectModifiers modifiers)
    {
        if (config == null)
            return;

        this.config = config;
        this.modifiers = modifiers ?? EffectModifiers.Default;

        int maxStacks = this.modifiers.GetBurnMaxStacks(config);
        stacks = Math.Min(maxStacks, stacks + 1);
        timeRemaining = this.modifiers.GetBurnDuration(config);
        tickRemaining = Math.Max(0.05f, config.TickInterval);
    }

    public void Update(Enemy enemy, EnemyContext context, float elapsed)
    {
        if (stacks <= 0 || config == null)
            return;

        timeRemaining -= elapsed;
        if (timeRemaining <= 0f)
        {
            stacks = 0;
            return;
        }

        tickRemaining -= elapsed;
        if (tickRemaining > 0f)
            return;

        float interval = Math.Max(0.05f, config.TickInterval);
        tickRemaining = interval;

        float damage = modifiers.GetBurnDamagePerSecond(config) * stacks * interval;
        enemy.TakeDamage(new DamageInfo(damage, DamageType.Fire, Vector2.Zero, enemy.Position,
            null, modifiers, null, "fire", playHitEffect: false));
    }

    public void DrawOverlay(AnimationPlayer sprite, SpriteBatch spriteBatch, Vector2 position, SpriteEffects flip)
    {
        if (stacks <= 0 || config == null)
            return;

        float stackRatio = stacks / (float)modifiers.GetBurnMaxStacks(config);
        float alpha = config.OverlayAlpha * (0.45f + 0.55f * stackRatio);
        Color tint = ConfigColor.Parse(config.Tint, Color.Orange) * alpha;
        sprite.DrawCurrentFrame(spriteBatch, position, flip, tint);
    }
}
