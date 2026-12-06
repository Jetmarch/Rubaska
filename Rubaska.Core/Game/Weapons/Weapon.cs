using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Rubaska.Core.Config;

namespace Rubaska.Core.Weapons;

/// <summary>
/// Base class for player weapons. The default implementation is a cooldown
/// timer that calls <see cref="Fire"/> when it expires; persistent behaviors
/// (aura, orbitals) override <see cref="Update"/> entirely.
/// </summary>
abstract class Weapon
{
    /// <summary>
    /// Extra margin for broad-phase grid queries, covering enemy hitboxes
    /// that extend beyond the enemy's position.
    /// </summary>
    public const float QueryPadding = 80f;

    protected readonly WeaponConfig config;

    private float cooldownRemaining;

    /// <summary>Weapon type key from the config file name (e.g. "magicMissile").</summary>
    public string Type { get; }

    /// <summary>Per-instance modifiers stacked by weapon-specific upgrades.</summary>
    public WeaponStats Stats { get; } = new WeaponStats();

    protected Weapon(string type, WeaponConfig config)
    {
        Type = type;
        this.config = config;
    }

    public virtual void Update(GameTime gameTime, WeaponContext context)
    {
        float elapsed = (float)gameTime.ElapsedGameTime.TotalSeconds;

        cooldownRemaining -= elapsed;
        if (cooldownRemaining > 0f)
            return;

        cooldownRemaining = config.Cooldown * context.Player.Stats.CooldownMultiplier * Stats.CooldownMultiplier;
        Fire(context);
    }

    protected virtual void Fire(WeaponContext context)
    {
    }

    /// <summary>Drawn below enemies (damage zones, auras).</summary>
    public virtual void DrawUnder(GameTime gameTime, SpriteBatch spriteBatch, Texture2D circleTexture, Texture2D ringTexture)
    {
    }

    /// <summary>Drawn above the player (projectiles, orbitals).</summary>
    public virtual void DrawOver(GameTime gameTime, SpriteBatch spriteBatch, Texture2D circleTexture)
    {
    }
}
