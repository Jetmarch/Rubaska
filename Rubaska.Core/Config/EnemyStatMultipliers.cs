using System;

namespace Rubaska.Core.Config;

/// <summary>
/// Optional per-stat multipliers for a spawn phase or event ("statMultipliers").
/// Omitted stats default to 1 and keep the base <see cref="EnemyConfig"/> value.
/// </summary>
class EnemyStatMultipliers : IEquatable<EnemyStatMultipliers>
{
    public float MaxHealth { get; set; } = 1f;
    public float Speed { get; set; } = 1f;
    public float TurnSpeedDegrees { get; set; } = 1f;
    public float AttackConeHalfAngleDegrees { get; set; } = 1f;
    public float ContactDamage { get; set; } = 1f;
    public float DamageInterval { get; set; } = 1f;
    public float SeparationRadius { get; set; } = 1f;
    public float SeparationSpeed { get; set; } = 1f;
    public float Mass { get; set; } = 1f;
    public float HitFlashTime { get; set; } = 1f;
    public float XpReward { get; set; } = 1f;

    public bool IsIdentity =>
        MaxHealth == 1f &&
        Speed == 1f &&
        TurnSpeedDegrees == 1f &&
        AttackConeHalfAngleDegrees == 1f &&
        ContactDamage == 1f &&
        DamageInterval == 1f &&
        SeparationRadius == 1f &&
        SeparationSpeed == 1f &&
        Mass == 1f &&
        HitFlashTime == 1f &&
        XpReward == 1f;

    public void ApplyTo(EnemyConfig target)
    {
        target.MaxHealth *= MaxHealth;
        target.Speed *= Speed;
        target.TurnSpeedDegrees *= TurnSpeedDegrees;
        target.AttackConeHalfAngleDegrees *= AttackConeHalfAngleDegrees;
        target.ContactDamage *= ContactDamage;
        target.DamageInterval *= DamageInterval;
        target.SeparationRadius *= SeparationRadius;
        target.SeparationSpeed *= SeparationSpeed;
        target.Mass *= Mass;
        target.HitFlashTime *= HitFlashTime;
        target.XpReward *= XpReward;
    }

    public void CopyFrom(EnemyStatMultipliers other)
    {
        MaxHealth = other.MaxHealth;
        Speed = other.Speed;
        TurnSpeedDegrees = other.TurnSpeedDegrees;
        AttackConeHalfAngleDegrees = other.AttackConeHalfAngleDegrees;
        ContactDamage = other.ContactDamage;
        DamageInterval = other.DamageInterval;
        SeparationRadius = other.SeparationRadius;
        SeparationSpeed = other.SeparationSpeed;
        Mass = other.Mass;
        HitFlashTime = other.HitFlashTime;
        XpReward = other.XpReward;
    }

    public bool Equals(EnemyStatMultipliers other)
    {
        if (other is null)
            return false;
        if (ReferenceEquals(this, other))
            return true;

        return MaxHealth == other.MaxHealth &&
            Speed == other.Speed &&
            TurnSpeedDegrees == other.TurnSpeedDegrees &&
            AttackConeHalfAngleDegrees == other.AttackConeHalfAngleDegrees &&
            ContactDamage == other.ContactDamage &&
            DamageInterval == other.DamageInterval &&
            SeparationRadius == other.SeparationRadius &&
            SeparationSpeed == other.SeparationSpeed &&
            Mass == other.Mass &&
            HitFlashTime == other.HitFlashTime &&
            XpReward == other.XpReward;
    }

    public override bool Equals(object obj) => Equals(obj as EnemyStatMultipliers);

    public override int GetHashCode()
    {
        HashCode hash = new HashCode();
        hash.Add(MaxHealth);
        hash.Add(Speed);
        hash.Add(TurnSpeedDegrees);
        hash.Add(AttackConeHalfAngleDegrees);
        hash.Add(ContactDamage);
        hash.Add(DamageInterval);
        hash.Add(SeparationRadius);
        hash.Add(SeparationSpeed);
        hash.Add(Mass);
        hash.Add(HitFlashTime);
        hash.Add(XpReward);
        return hash.ToHashCode();
    }
}
