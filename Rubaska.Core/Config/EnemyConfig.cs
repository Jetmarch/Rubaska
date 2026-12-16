using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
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

    /// <summary>Body mass for player collisions: the heavier body pushes the lighter one.</summary>
    public float Mass { get; set; } = 10f;

    public float HitFlashTime { get; set; } = 0.15f;
    public float XpReward { get; set; } = 1f;

    /// <summary>
    /// Key of the registered movement behavior (see EnemyBehaviorRegistry).
    /// Built-in keys: walk, jump, teleport, charge.
    /// </summary>
    public string Movement { get; set; } = "walk";

    /// <summary>
    /// Key of the registered attack behavior (see EnemyBehaviorRegistry).
    /// Built-in keys: contact, projectile.
    /// </summary>
    public string Attack { get; set; } = "contact";

    /// <summary>Audio sound key for this enemy's attack; falls back to Attack when omitted.</summary>
    public string Sound { get; set; }

    /// <summary>Relative chance of this type being picked by the arena spawner.</summary>
    public float SpawnWeight { get; set; } = 1f;

    /// <summary>
    /// Behavior-specific parameter sections (e.g. "jump", "teleport") keyed by
    /// section name. Each behavior deserializes its own section via
    /// <see cref="GetBehaviorParams{T}"/>, so new behaviors can introduce new
    /// config sections without changing this class.
    /// </summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement> BehaviorSections { get; set; }

    public float TurnSpeed => MathHelper.ToRadians(TurnSpeedDegrees);
    public float AttackConeHalfAngle => MathHelper.ToRadians(AttackConeHalfAngleDegrees);

    public T GetBehaviorParams<T>(string section) where T : new()
    {
        if (BehaviorSections != null && BehaviorSections.TryGetValue(section, out JsonElement element))
        {
            try
            {
                return element.Deserialize<T>(GameConfig.JsonOptions) ?? new T();
            }
            catch (JsonException ex)
            {
                Console.WriteLine($"Failed to parse enemy behavior section '{section}': {ex.Message}. Using default values.");
            }
        }

        return new T();
    }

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
        Mass = other.Mass;
        HitFlashTime = other.HitFlashTime;
        XpReward = other.XpReward;
        Movement = other.Movement;
        Attack = other.Attack;
        Sound = other.Sound;
        SpawnWeight = other.SpawnWeight;
        BehaviorSections = other.BehaviorSections;
    }
}
