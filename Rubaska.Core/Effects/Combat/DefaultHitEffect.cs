using Microsoft.Xna.Framework;
using Rubaska.Core.Config;

namespace Rubaska.Core.Effects;

class DefaultHitEffect : IHitEffect
{
    public string Key => "default";

    public virtual void Play(CombatEffectsSystem effects, in CombatHitContext context)
    {
        HitEffectConfig config = context.Config;
        Color color = ConfigColor.Parse(config.Tint, Color.White);

        effects.EmitCone(context.Position, context.Direction, config.SpreadDegrees,
            config.ParticleCount, config.SpeedMin, config.SpeedMax,
            config.LifetimeMin, config.LifetimeMax, config.ScaleMin, config.ScaleMax,
            color, config.DragPerSecond);

        if (config.FlashDuration > 0f && config.FlashScale > 0f)
        {
            effects.SpawnFlash(context.Position, config.FlashScale * 0.6f, config.FlashScale,
                config.FlashDuration, color * 0.7f);
        }
    }
}
