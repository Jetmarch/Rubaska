using Microsoft.Xna.Framework;
using Rubaska.Core.Config;

namespace Rubaska.Core.Effects;

class IceShatterDeathEffect : IDeathEffect
{
    public string Key => "ice";

    public void Play(CombatEffectsSystem effects, in CombatDeathContext context)
    {
        DeathEffectConfig config = context.Config;
        Color color = ConfigColor.Parse(config.Tint, Color.Cyan);

        effects.EmitCone(context.Position, context.Direction, config.SpreadDegrees,
            config.ParticleCount, config.SpeedMin, config.SpeedMax,
            config.LifetimeMin, config.LifetimeMax, config.ScaleMin, config.ScaleMax,
            color, config.DragPerSecond);

        if (config.FlashDuration > 0f && config.FlashScale > 0f)
        {
            effects.SpawnFlash(context.Position, config.FlashScale * 0.7f, config.FlashScale * 1.1f,
                config.FlashDuration, color * 0.75f);
        }
    }
}
