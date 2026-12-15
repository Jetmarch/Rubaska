using Microsoft.Xna.Framework;
using Rubaska.Core.Config;

namespace Rubaska.Core.Effects;

class ExplosionDeathEffect : IDeathEffect
{
    public string Key => "explosion";

    public void Play(CombatEffectsSystem effects, in CombatDeathContext context)
    {
        DeathEffectConfig config = context.Config;
        Color color = ConfigColor.Parse(config.Tint, Color.Orange);

        effects.EmitCone(context.Position, context.Direction, config.SpreadDegrees,
            config.ParticleCount, config.SpeedMin, config.SpeedMax,
            config.LifetimeMin, config.LifetimeMax, config.ScaleMin, config.ScaleMax,
            color, config.DragPerSecond);

        if (config.FlashDuration > 0f && config.FlashScale > 0f)
        {
            effects.SpawnFlash(context.Position, config.FlashScale * 0.25f, config.FlashScale,
                config.FlashDuration, color);
            effects.SpawnFlash(context.Position, config.FlashScale * 0.1f, config.FlashScale * 0.65f,
                config.FlashDuration * 0.6f, Color.White * 0.9f);
        }
    }
}
