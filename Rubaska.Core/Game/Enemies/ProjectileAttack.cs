using Microsoft.Xna.Framework;
using Rubaska.Core.Audio;

namespace Rubaska.Core.Enemies;

/// <summary>
/// Keeps the contact damage of <see cref="ContactAttack"/> and additionally
/// fires a projectile straight at the player on a cooldown while the player
/// is within range.
/// </summary>
class ProjectileAttack : ContactAttack
{
    class ProjectileParams
    {
        public float Interval { get; set; } = 2.5f;
        public float Range { get; set; } = 420f;
        public float Speed { get; set; } = 260f;
        public float Damage { get; set; } = 1f;
        public float Radius { get; set; } = 8f;
        public float Lifetime { get; set; } = 3f;
    }

    public override string Attack => "projectile";

    private ProjectileParams projectileParams;
    private float fireCooldown;

    public override void Reset(EnemyContext context)
    {
        base.Reset(context);
        projectileParams = context.GetParams<ProjectileParams>("projectile");
        fireCooldown = projectileParams.Interval * (float)context.Random.NextDouble();
    }

    public override void Update(EnemyContext context)
    {
        base.Update(context);

        fireCooldown -= context.Elapsed;
        if (fireCooldown > 0f)
            return;

        Enemy enemy = context.Enemy;
        Player player = context.Player;

        if (!player.IsAlive)
            return;

        Vector2 toPlayer = player.Position - enemy.Position;
        float distanceSquared = toPlayer.LengthSquared();
        if (distanceSquared < 0.0001f || distanceSquared > projectileParams.Range * projectileParams.Range)
            return;

        context.Projectiles.Spawn(enemy.Position, Vector2.Normalize(toPlayer),
            projectileParams.Speed, projectileParams.Damage, projectileParams.Radius, projectileParams.Lifetime);
        fireCooldown = projectileParams.Interval;

        string cue = string.IsNullOrEmpty(enemy.Config.Sound) ? "enemyShoot" : enemy.Config.Sound;
        context.Audio?.PlayCue(cue, gain: 0.7f, pitch: (float)(context.Random.NextDouble() * 0.14 - 0.07));
    }
}
