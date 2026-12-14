using System;
using Microsoft.Xna.Framework;

namespace Rubaska.Core.Enemies;

/// <summary>
/// Default attack: damages the player on contact while the player is inside
/// the attack cone, limited by a cooldown.
/// </summary>
class ContactAttack : EnemyAttack
{
    public override string Attack => "contact";

    private float damageCooldown;

    public override void Reset(EnemyContext context)
    {
        damageCooldown = 0f;
    }

    public override void Update(EnemyContext context)
    {
        if (damageCooldown > 0f)
        {
            damageCooldown -= context.Elapsed;
            return;
        }

        Enemy enemy = context.Enemy;
        Player player = context.Player;

        if (!player.IsAlive || player.IsInvulnerable)
            return;

        if (!enemy.BoundingRectangle.Intersects(player.BoundingRectangle))
            return;

        if (!IsInAttackCone(enemy, player.Position))
            return;

        player.TakeDamage(enemy.Config.ContactDamage * context.Upgrades.EnemyDamageMultiplier, enemy.Position);
        damageCooldown = enemy.Config.DamageInterval;
    }

    private static bool IsInAttackCone(Enemy enemy, Vector2 targetPosition)
    {
        Vector2 toTarget = targetPosition - enemy.Position;

        if (toTarget.LengthSquared() < 0.0001f)
            return true;

        float angleToTarget = MathF.Atan2(toTarget.Y, toTarget.X);
        float headingAngle = MathF.Atan2(enemy.Heading.Y, enemy.Heading.X);

        return MathF.Abs(MathHelper.WrapAngle(angleToTarget - headingAngle)) <= enemy.Config.AttackConeHalfAngle;
    }
}
