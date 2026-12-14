using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Rubaska.Core.Config;

namespace Rubaska.Core.Items;

/// <summary>
/// Active item: while the item input is held, raises a shield cone facing the
/// aim direction. Damage from sources inside the cone — enemy contact attacks
/// and enemy projectiles — is blocked.
/// </summary>
class ShieldItem : Item
{
    private Player player;
    private Vector2 aimDirection = Vector2.UnitX;
    private bool isRaised;

    public ShieldItem(string type, ItemConfig config) : base(type, config)
    {
    }

    public override bool IsEngaged => isRaised;

    public override void OnEquipped(Player equippedPlayer)
    {
        player = equippedPlayer;
    }

    public override void OnUnequipped(Player equippedPlayer)
    {
        player = null;
        isRaised = false;
    }

    public override void Update(GameTime gameTime, ItemContext context)
    {
        player = context.Player;

        aimDirection = context.Input.AimDirection;
        if (aimDirection.LengthSquared() < 0.0001f)
            aimDirection = Vector2.UnitX;

        isRaised = context.Input.UseItemHeld && context.Player.IsAlive;
    }

    public override bool BlocksDamageFrom(Vector2 sourcePosition)
    {
        if (!isRaised || player == null)
            return false;

        float cosHalfAngle = MathF.Cos(config.ConeAngle * 0.5f);
        return Collision2D.IsPointInCone(player.Position, aimDirection, config.Radius, cosHalfAngle, sourcePosition);
    }

    public override void DrawUnder(GameTime gameTime, SpriteBatch spriteBatch, Texture2D circleTexture)
    {
        if (!isRaised || player == null)
            return;

        float baseAngle = MathF.Atan2(aimDirection.Y, aimDirection.X);
        float halfAngle = config.ConeAngle * 0.5f;
        int segments = Math.Max(5, (int)MathF.Ceiling(MathHelper.ToDegrees(config.ConeAngle) / 10f));
        Vector2 origin = new Vector2(circleTexture.Width / 2f);

        for (int ring = 0; ring < 2; ring++)
        {
            float radiusFraction = ring == 0 ? 0.55f : 0.95f;
            float blobScale = config.Radius * (ring == 0 ? 0.5f : 0.35f) / circleTexture.Width;

            for (int i = 0; i <= segments; i++)
            {
                float t = i / (float)segments;
                float angle = baseAngle - halfAngle + config.ConeAngle * t;
                Vector2 position = player.Position
                    + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * (config.Radius * radiusFraction);
                float edge = MathHelper.Clamp(1f - MathF.Abs(t - 0.5f) * 1.5f, 0f, 1f);

                spriteBatch.Draw(circleTexture, position, null, config.TintColor * (0.22f + 0.2f * edge),
                    angle, origin, blobScale, SpriteEffects.None, 0f);
            }
        }
    }
}
