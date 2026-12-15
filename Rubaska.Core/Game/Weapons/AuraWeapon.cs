using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Rubaska.Core.Config;

namespace Rubaska.Core.Weapons;

/// <summary>
/// Persistent aura around the player that damages every enemy inside its
/// radius on a fixed tick interval. The tick interval and radius scale with
/// the global and per-weapon cooldown/area multipliers.
/// </summary>
class AuraWeapon : Weapon
{
    private const float TickPulseTime = 0.25f;

    private float tickRemaining;
    private float tickFlash = TickPulseTime;

    private Vector2 lastCenter;
    private float lastRadius;

    public AuraWeapon(string type, WeaponConfig config) : base(type, config)
    {
    }

    public override void Update(GameTime gameTime, WeaponContext context)
    {
        float elapsed = (float)gameTime.ElapsedGameTime.TotalSeconds;

        tickRemaining -= elapsed;
        tickFlash += elapsed;

        PlayerStats stats = context.Player.Stats;
        lastCenter = context.Player.Position;
        lastRadius = config.Radius * stats.AreaMultiplier * Stats.AreaMultiplier;

        if (tickRemaining > 0f)
            return;

        tickRemaining = config.TickInterval * stats.CooldownMultiplier * Stats.CooldownMultiplier;
        tickFlash = 0f;

        float damage = config.Damage * stats.DamageMultiplier * Stats.DamageMultiplier;

        context.Grid.GetEnemiesNear(lastCenter, lastRadius + QueryPadding, context.QueryBuffer);
        foreach (Enemy enemy in context.QueryBuffer)
        {
            if (enemy.IsAlive && enemy.IntersectsCircle(lastCenter, lastRadius))
                enemy.TakeDamage(CreateDamageInfo(damage, enemy.Position - lastCenter, lastCenter, context.EffectModifiers), context.Grid, context.ChainBuffer);
        }
    }

    public override void DrawUnder(GameTime gameTime, SpriteBatch spriteBatch, Texture2D circleTexture, Texture2D ringTexture)
    {
        if (lastRadius <= 0f)
            return;

        float pulse = MathHelper.Clamp(1f - tickFlash / TickPulseTime, 0f, 1f);
        float scale = lastRadius * 2f / circleTexture.Width;
        Vector2 origin = new Vector2(circleTexture.Width / 2f);

        spriteBatch.Draw(circleTexture, lastCenter, null, config.TintColor * (0.12f + 0.1f * pulse),
            0f, origin, scale, SpriteEffects.None, 0f);
        spriteBatch.Draw(ringTexture, lastCenter, null, config.TintColor * (0.4f + 0.35f * pulse),
            0f, origin, scale, SpriteEffects.None, 0f);
    }
}
