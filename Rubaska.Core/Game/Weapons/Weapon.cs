using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Rubaska.Core.Audio;
using Rubaska.Core.Config;
using Rubaska.Core.Effects;
using Rubaska.Core.Rendering;

namespace Rubaska.Core.Weapons;

/// <summary>
/// Base class for player weapons. The default implementation is a cooldown
/// timer that calls <see cref="Fire"/> when it expires; persistent behaviors
/// (aura, orbitals) and manually fired active weapons override <see cref="Update"/>.
/// </summary>
abstract class Weapon
{
    /// <summary>
    /// Extra margin for broad-phase grid queries, covering enemy hitboxes
    /// that extend beyond the enemy's position.
    /// </summary>
    public const float QueryPadding = 80f;

    private static readonly string[] DamageTypeKeys =
        Array.ConvertAll(Enum.GetNames<DamageType>(), name => name.ToLowerInvariant());

    protected readonly WeaponConfig config;

    private float cooldownRemaining;
    private float cooldownDuration = 1f;

    /// <summary>Weapon type key from the config file name (e.g. "magicMissile").</summary>
    public string Type { get; }

    public string Name => config.Name;

    public Color TintColor => config.TintColor;

    public DamageType DamageType => config.DamageType;

    public string HitEffectKey => !string.IsNullOrEmpty(config.HitEffect) ? config.HitEffect : config.Behavior;

    /// <summary>Audio cue key; falls back to Behavior when omitted in the weapon config.</summary>
    public string SoundKey => !string.IsNullOrEmpty(config.Sound) ? config.Sound : config.Behavior;

    /// <summary>Audio service injected by <see cref="WeaponSystem"/> when the weapon is added.</summary>
    protected IAudioService Audio { get; private set; }

    internal void SetAudio(IAudioService audio)
    {
        Audio = audio;
    }

    public string DeathEffectKey => !string.IsNullOrEmpty(config.DeathEffect) ? config.DeathEffect : GetDamageTypeKey(config.DamageType);

    internal static string GetDamageTypeKey(DamageType damageType) => DamageTypeKeys[(int)damageType];

    /// <summary>True when the weapon occupies the manually controlled active slot.</summary>
    public bool IsActive => config.Active;

    /// <summary>Per-instance modifiers stacked by weapon-specific upgrades.</summary>
    public WeaponStats Stats { get; } = new WeaponStats();

    /// <summary>Fraction of the last fire cooldown still remaining (1 = just fired, 0 = ready).</summary>
    public virtual float CooldownRatio => cooldownDuration > 0f
        ? MathHelper.Clamp(cooldownRemaining / cooldownDuration, 0f, 1f)
        : 0f;

    /// <summary>Current and maximum magazine ammo, or null for weapons without a magazine.</summary>
    public virtual (int Current, int Max)? Ammo => null;

    /// <summary>Fraction of the current reload still remaining (1 = just started, 0 = not reloading).</summary>
    public virtual float ReloadRatio => 0f;

    protected Weapon(string type, WeaponConfig config)
    {
        Type = type;
        this.config = config;
    }

    /// <summary>Called when this weapon enters the player's active slot.</summary>
    public virtual void OnEquipped(Player player)
    {
    }

    /// <summary>Called when this weapon leaves the player's active slot (e.g. replaced).</summary>
    public virtual void OnUnequipped(Player player)
    {
    }

    /// <summary>
    /// Resolves the weapon's status effect: an explicit "effect" reference or
    /// inline object, falling back to Config/effects/status/&lt;damageType&gt;.json.
    /// </summary>
    public StatusEffectConfig ResolveStatusEffect()
    {
        if (config.Effect != null)
            return config.Effect.ConfigId != null
                ? GameConfig.GetStatusEffect(config.Effect.ConfigId)
                : config.Effect.Inline;

        GameConfig.TryGetStatusEffect(GetDamageTypeKey(config.DamageType), out StatusEffectConfig fallback);
        return fallback;
    }

    public DamageInfo CreateDamageInfo(float damage, Vector2 direction, Vector2 sourcePosition, EffectModifiers modifiers)
    {
        if (direction.LengthSquared() > 0.0001f)
            direction.Normalize();
        else
            direction = Vector2.Zero;

        return new DamageInfo(damage, config.DamageType, direction, sourcePosition,
            ResolveStatusEffect(), modifiers, HitEffectKey, DeathEffectKey);
    }

    public virtual void Update(GameTime gameTime, WeaponContext context)
    {
        TickCooldown((float)gameTime.ElapsedGameTime.TotalSeconds);
        if (IsCoolingDown)
            return;

        StartCooldown(context);
        Fire(context);
    }

    protected bool IsCoolingDown => cooldownRemaining > 0f;

    protected void TickCooldown(float elapsed)
    {
        if (cooldownRemaining > 0f)
            cooldownRemaining = Math.Max(0f, cooldownRemaining - elapsed);
    }

    protected void StartCooldown(WeaponContext context)
    {
        cooldownDuration = Math.Max(0.01f,
            config.Cooldown * context.Player.Stats.CooldownMultiplier * Stats.CooldownMultiplier);
        cooldownRemaining = cooldownDuration;
    }

    protected virtual void Fire(WeaponContext context)
    {
    }

    /// <summary>Drawn on the ground below units (damage zones, auras).</summary>
    public virtual void DrawUnder(GameTime gameTime, BillboardRenderer renderer, ArenaCamera camera, Texture2D circleTexture, Texture2D ringTexture)
    {
    }

    /// <summary>Drawn above the ground (projectiles, orbitals, beams, melee swings).</summary>
    public virtual void DrawOver(GameTime gameTime, BillboardRenderer renderer, ArenaCamera camera, ArenaLighting lighting, Texture2D circleTexture)
    {
    }
}
