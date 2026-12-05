using Microsoft.Xna.Framework;

namespace Rubaska.Core.Config;

static class EnemyConstants
{
    public const float MaxHealth = 3f;
    public const float Speed = 180f;
    public const float TurnSpeed = MathHelper.Pi;
    public const float AttackConeHalfAngle = MathHelper.Pi / 4f;
    public const float ContactDamage = 1f;
    public const float DamageInterval = 1f;
    public const float SeparationRadius = 48f;
    public const float SeparationSpeed = 120f;
    public const float HitFlashTime = 0.15f;
    public const float XpReward = 1f;
}
