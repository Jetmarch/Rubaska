using Microsoft.Xna.Framework;
using Rubaska.Core.Config;

namespace Rubaska.Core.Effects;

class DefaultDeathEffect : IDeathEffect
{
    public string Key => "default";

    public virtual void Play(CombatEffectsSystem effects, in CombatDeathContext context)
    {
        DeathEffectConfig config = context.Config;
        Color color = ConfigColor.Parse(config.Tint, Color.White);

        effects.EmitCone(context.Position, context.Direction, config.SpreadDegrees,
            config.ParticleCount, config.SpeedMin, config.SpeedMax,
            config.LifetimeMin, config.LifetimeMax, config.ScaleMin, config.ScaleMax,
            color, config.DragPerSecond);

        if (config.FlashDuration > 0f && config.FlashScale > 0f)
        {
            effects.SpawnFlash(context.Position, config.FlashScale * 0.4f, config.FlashScale,
                config.FlashDuration, color * 0.8f);
        }
    }
}
