using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Rubaska.Core.Config;
using Rubaska.Core.Enemies;
using Rubaska.Core.Effects;
using Rubaska.Core.Rendering;

namespace Rubaska.Core.StatusEffects;

/// <summary>
/// Additive movement slow per stack. Reaching maxStacks stuns the enemy for
/// stunDuration; ice hits during stun are ignored and stacks reset to zero
/// once the stun ends.
/// </summary>
class ChillStatusEffect : IEnemyStatusEffect
{
    private StatusEffectConfig config;
    private EffectModifiers modifiers = EffectModifiers.Default;
    private int stacks;
    private float timeRemaining;
    private float stunRemaining;

    public bool IsActive => stacks > 0 || stunRemaining > 0f;
    public bool IsStunned => stunRemaining > 0f;

    public float SpeedMultiplier
    {
        get
        {
            if (stacks <= 0 || config == null || IsStunned)
                return 1f;

            return Math.Max(config.MinSpeedMultiplier, 1f - modifiers.GetIceSlowPerStack(config) * stacks);
        }
    }

    public void Reset()
    {
        config = null;
        modifiers = EffectModifiers.Default;
        stacks = 0;
        timeRemaining = 0f;
        stunRemaining = 0f;
    }

    public void Apply(StatusEffectConfig config, EffectModifiers modifiers)
    {
        if (config == null || IsStunned)
            return;

        this.config = config;
        this.modifiers = modifiers ?? EffectModifiers.Default;

        int maxStacks = this.modifiers.GetIceMaxStacks(config);
        stacks = Math.Min(maxStacks, stacks + 1);
        timeRemaining = this.modifiers.GetIceDuration(config);

        if (stacks >= maxStacks)
            stunRemaining = this.modifiers.GetIceStunDuration(config);
    }

    public void Update(Enemy enemy, EnemyContext context, float elapsed)
    {
        if (IsStunned)
        {
            stunRemaining -= elapsed;
            if (stunRemaining <= 0f)
            {
                stunRemaining = 0f;
                stacks = 0;
                timeRemaining = 0f;
            }
            return;
        }

        if (stacks <= 0)
            return;

        timeRemaining -= elapsed;
        if (timeRemaining <= 0f)
            stacks = 0;
    }

    public void DrawOverlay(BillboardRenderer renderer, ArenaCamera camera, AnimationPlayer sprite,
        Vector2 groundPosition, float height, bool flipX)
    {
        if (!IsActive || config == null || sprite.Animation == null)
            return;

        float stackRatio = IsStunned ? 1f : stacks / (float)modifiers.GetIceMaxStacks(config);
        float alpha = config.OverlayAlpha * (0.45f + 0.55f * stackRatio);
        Color tint = ConfigColor.Parse(config.Tint, Color.Cyan) * alpha;
        float frameSize = sprite.Animation.FrameHeight;
        renderer.DrawSprite(camera, sprite.Animation.Texture, sprite.CurrentSourceRect, groundPosition,
            height, frameSize, frameSize, new Vector2(0.5f, 1f), 0f, tint);
    }
}
