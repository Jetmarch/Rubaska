using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Rubaska.Core.Config;
using Rubaska.Core.Rendering;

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

    public void Draw(GameTime gameTime, BillboardRenderer renderer, ArenaCamera camera, Texture2D texture)
    {
        float wave = MathF.Sin((float)gameTime.TotalGameTime.TotalSeconds * 5f
            + Position.X * 0.05f + Position.Y * 0.07f);
        float pulse = 1f + 0.12f * wave;
        float height = 12f + wave * 3f;
        Vector2 origin = new Vector2(0.5f);

        renderer.DrawSprite(camera, texture, null, Position, height,
            texture.Width * GlowScale * pulse, texture.Height * GlowScale * pulse, origin, 0f, GlowColor * pulse, additive: true);
        renderer.DrawSprite(camera, texture, null, Position, height,
            texture.Width * CoreScale * pulse, texture.Height * CoreScale * pulse, origin, 0f, CoreColor, additive: true);
    }
}