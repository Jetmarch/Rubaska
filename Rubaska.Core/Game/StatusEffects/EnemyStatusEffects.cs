using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Rubaska.Core.Config;
using Rubaska.Core.Effects;
using Rubaska.Core.Enemies;

namespace Rubaska.Core.StatusEffects;

/// <summary>
/// Composes the status effects carried by a single <see cref="Enemy"/>.
/// Keeps elemental state and overlay drawing out of Enemy's core logic.
/// </summary>
class EnemyStatusEffects
{
    private readonly BurnStatusEffect burn = new BurnStatusEffect();
    private readonly ChillStatusEffect chill = new ChillStatusEffect();
    private readonly ShockStatusEffect shock = new ShockStatusEffect();

    public bool IsStunned => chill.IsStunned;

    public float SpeedMultiplier => chill.SpeedMultiplier;

    public void Reset()
    {
        burn.Reset();
        chill.Reset();
        shock.Reset();
    }

    public void Apply(Enemy enemy, in DamageInfo info, WorldGrid grid, List<Enemy> chainBuffer)
    {
        if (info.StatusEffect == null)
            return;

        switch (info.DamageType)
        {
            case DamageType.Fire:
                burn.Apply(info.StatusEffect, info.Modifiers);
                break;
            case DamageType.Ice:
                chill.Apply(info.StatusEffect, info.Modifiers);
                break;
            case DamageType.Electricity:
                shock.Apply(enemy, info.StatusEffect, info.Modifiers, grid, chainBuffer);
                break;
        }
    }

    public void Update(Enemy enemy, EnemyContext context, float elapsed)
    {
        shock.Update(enemy, context, elapsed);
        burn.Update(enemy, context, elapsed);
        chill.Update(enemy, context, elapsed);
    }

    public void DrawOverlay(AnimationPlayer sprite, SpriteBatch spriteBatch, Vector2 position, SpriteEffects flip)
    {
        burn.DrawOverlay(sprite, spriteBatch, position, flip);
        chill.DrawOverlay(sprite, spriteBatch, position, flip);
    }
}
