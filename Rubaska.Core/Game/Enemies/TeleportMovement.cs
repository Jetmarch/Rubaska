using System;
using Microsoft.Xna.Framework;
using Rubaska.Core.Audio;

namespace Rubaska.Core.Enemies;

/// <summary>
/// Walks like <see cref="WalkMovement"/> and additionally blinks to a random
/// point within a radius around its current position every few seconds.
/// Taking damage resets the cooldown, so the next update teleports immediately.
/// </summary>
class TeleportMovement : WalkMovement
{
    class TeleportParams
    {
        public float Interval { get; set; } = 3f;
        public float Radius { get; set; } = 240f;
        public float MinRadiusFraction { get; set; } = 0.3f;
    }

    public override string Movement => "teleport";

    private TeleportParams teleportParams;
    private float cooldown;

    public override void Reset(EnemyContext context)
    {
        base.Reset(context);
        teleportParams = context.GetParams<TeleportParams>("teleport");
        cooldown = teleportParams.Interval * (0.5f + (float)context.Random.NextDouble() * 0.5f);
    }

    public override void Update(EnemyContext context)
    {
        base.Update(context);

        cooldown -= context.Elapsed;
        if (cooldown > 0f)
            return;

        cooldown = teleportParams.Interval;

        float angle = (float)(context.Random.NextDouble() * MathHelper.TwoPi);
        float fraction = teleportParams.MinRadiusFraction
            + (float)context.Random.NextDouble() * (1f - teleportParams.MinRadiusFraction);

        context.Enemy.Position += new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * teleportParams.Radius * fraction;

        string cue = string.IsNullOrEmpty(context.Enemy.Config.Sound) ? "enemyTeleport" : context.Enemy.Config.Sound;
        context.Audio?.PlayCue(cue, gain: 0.7f, pitch: (float)(context.Random.NextDouble() * 0.1 - 0.05));
    }

    public override void OnDamaged()
    {
        cooldown = 0f;
    }
}
