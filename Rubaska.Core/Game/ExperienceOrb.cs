using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Rubaska.Core.Config;

namespace Rubaska.Core;

class ExperienceOrb
{
    private const float CollectDistance = 20f;
    private const float CoreScale = 0.5f;
    private const float GlowScale = 1.05f;

    private static readonly Color CoreColor = new Color(150, 255, 190);
    private static readonly Color GlowColor = new Color(40, 200, 120) * 0.55f;

    private bool isFlying;

    public Vector2 Position { get; private set; }
    public float Value { get; private set; }

    public void Reset(Vector2 position, float value)
    {
        Position = position;
        Value = value;
        isFlying = false;
    }

    /// <summary>
    /// Pulls the orb toward the player once it is inside the pickup radius.
    /// Returns true when the orb reaches the player and should be collected.
    /// </summary>
    public bool Update(GameTime gameTime, Player player)
    {
        Vector2 toPlayer = player.Position - Position;
        float distanceSquared = toPlayer.LengthSquared();

        if (distanceSquared <= CollectDistance * CollectDistance)
            return true;

        float pickupRadius = GameConfig.Experience.PickupRadius;
        if (isFlying || distanceSquared <= pickupRadius * pickupRadius)
        {
            isFlying = true;

            float elapsed = (float)gameTime.ElapsedGameTime.TotalSeconds;
            Position += Vector2.Normalize(toPlayer) * GameConfig.Experience.PickupSpeed * elapsed;
        }

        return false;
    }

    public void Draw(GameTime gameTime, SpriteBatch spriteBatch, Texture2D texture)
    {
        float pulse = 1f + 0.12f * MathF.Sin((float)gameTime.TotalGameTime.TotalSeconds * 5f
            + Position.X * 0.05f + Position.Y * 0.07f);
        Vector2 origin = new Vector2(texture.Width, texture.Height) / 2f;

        spriteBatch.Draw(texture, Position, null, GlowColor * pulse, 0f, origin, GlowScale * pulse, SpriteEffects.None, 0f);
        spriteBatch.Draw(texture, Position, null, CoreColor, 0f, origin, CoreScale * pulse, SpriteEffects.None, 0f);
    }
}