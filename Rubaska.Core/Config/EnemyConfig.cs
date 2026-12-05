using Microsoft.Xna.Framework;

namespace Rubaska.Core.Config;

class EnemyConfig
{
    public string SpriteFolder { get; set; } = "Sprites/MonsterA";
    public float MaxHealth { get; set; } = 3f;
    public float Speed { get; set; } = 180f;
    public float TurnSpeedDegrees { get; set; } = 180f;
    public float AttackConeHalfAngleDegrees { get; set; } = 45f;
    public float ContactDamage { get; set; } = 1f;
    public float DamageInterval { get; set; } = 1f;
    public float SeparationRadius { get; set; } = 48f;
    public float SeparationSpeed { get; set; } = 120f;
    public float HitFlashTime { get; set; } = 0.15f;
    public float XpReward { get; set; } = 1f;

    public float TurnSpeed => MathHelper.ToRadians(TurnSpeedDegrees);
    public float AttackConeHalfAngle => MathHelper.ToRadians(AttackConeHalfAngleDegrees);

    public void CopyFrom(EnemyConfig other)
    {
        SpriteFolder = other.SpriteFolder;
        MaxHealth = other.MaxHealth;
        Speed = other.Speed;
        TurnSpeedDegrees = other.TurnSpeedDegrees;
        AttackConeHalfAngleDegrees = other.AttackConeHalfAngleDegrees;
        ContactDamage = other.ContactDamage;
        DamageInterval = other.DamageInterval;
        SeparationRadius = other.SeparationRadius;
        SeparationSpeed = other.SeparationSpeed;
        HitFlashTime = other.HitFlashTime;
        XpReward = other.XpReward;
    }
}