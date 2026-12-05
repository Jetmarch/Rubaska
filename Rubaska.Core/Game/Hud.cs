using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Rubaska.Core.Config;

namespace Rubaska.Core;

class Hud
{
    private readonly Player player;
    private readonly SpriteFont font;
    private readonly Texture2D blankTexture;
    private readonly Vector2 screenSize;

    public Hud(Player player, SpriteFont font, Texture2D blankTexture, Vector2 screenSize)
    {
        this.player = player;
        this.font = font;
        this.blankTexture = blankTexture;
        this.screenSize = screenSize;
    }

    public void Draw(SpriteBatch spriteBatch, Matrix transform)
    {
        spriteBatch.Begin(SpriteSortMode.Deferred, null, null, null, null, null, transform);

        DrawHealthBar(spriteBatch);
        DrawExperienceBar(spriteBatch);
        DrawAbilitySlots(spriteBatch);

        spriteBatch.End();
    }

    private void DrawHealthBar(SpriteBatch spriteBatch)
    {
        float ratio = MathHelper.Clamp(player.Health / GameConfig.Player.MaxHealth, 0f, 1f);

        Rectangle frame = new Rectangle(HudConstants.Margin, HudConstants.Margin,
            HudConstants.HealthBarWidth, HudConstants.HealthBarHeight);
        spriteBatch.Draw(blankTexture, frame, HudConstants.HealthBarFrameColor);

        int border = HudConstants.HealthBarBorder;
        Rectangle background = new Rectangle(frame.X + border, frame.Y + border,
            frame.Width - border * 2, frame.Height - border * 2);
        spriteBatch.Draw(blankTexture, background, HudConstants.HealthBarBackgroundColor);

        int fillWidth = (int)(background.Width * ratio);
        if (fillWidth > 0)
        {
            Color fillColor = Color.Lerp(HudConstants.HealthEmptyColor, HudConstants.HealthFullColor, ratio);
            spriteBatch.Draw(blankTexture, new Rectangle(background.X, background.Y, fillWidth, background.Height), fillColor);
        }

        string healthText = $"{(int)MathF.Ceiling(player.Health)}/{(int)GameConfig.Player.MaxHealth}";
        Vector2 textSize = font.MeasureString(healthText);
        Vector2 textPosition = new Vector2(frame.Right + HudConstants.HealthTextOffset, frame.Center.Y - textSize.Y / 2f);
        spriteBatch.DrawString(font, healthText, textPosition, Color.White);
    }

    private void DrawExperienceBar(SpriteBatch spriteBatch)
    {
        float ratio = MathHelper.Clamp(player.Experience / player.ExperienceToNextLevel, 0f, 1f);

        Rectangle frame = new Rectangle(HudConstants.Margin,
            HudConstants.Margin + HudConstants.HealthBarHeight + HudConstants.XpBarSpacing,
            HudConstants.HealthBarWidth, HudConstants.XpBarHeight);
        spriteBatch.Draw(blankTexture, frame, HudConstants.HealthBarFrameColor);

        int border = HudConstants.HealthBarBorder;
        Rectangle background = new Rectangle(frame.X + border, frame.Y + border,
            frame.Width - border * 2, frame.Height - border * 2);
        spriteBatch.Draw(blankTexture, background, HudConstants.HealthBarBackgroundColor);

        int fillWidth = (int)(background.Width * ratio);
        if (fillWidth > 0)
        {
            spriteBatch.Draw(blankTexture, new Rectangle(background.X, background.Y, fillWidth, background.Height),
                HudConstants.XpBarFillColor);
        }

        string levelText = $"LV {player.Level}";
        Vector2 textSize = font.MeasureString(levelText);
        Vector2 textPosition = new Vector2(frame.Right + HudConstants.HealthTextOffset, frame.Center.Y - textSize.Y / 2f);
        spriteBatch.DrawString(font, levelText, textPosition, Color.White);
    }

    private void DrawAbilitySlots(SpriteBatch spriteBatch)
    {
        int totalWidth = HudConstants.AbilitySlotCount * HudConstants.AbilitySlotSize
            + (HudConstants.AbilitySlotCount - 1) * HudConstants.AbilitySlotSpacing;

        int startX = (int)screenSize.X - HudConstants.Margin - totalWidth;
        int slotY = (int)screenSize.Y - HudConstants.Margin - HudConstants.AbilitySlotSize;

        for (int i = 0; i < HudConstants.AbilitySlotCount; i++)
        {
            Rectangle frame = new Rectangle(
                startX + i * (HudConstants.AbilitySlotSize + HudConstants.AbilitySlotSpacing),
                slotY, HudConstants.AbilitySlotSize, HudConstants.AbilitySlotSize);
            spriteBatch.Draw(blankTexture, frame, HudConstants.AbilitySlotFrameColor);

            int border = HudConstants.AbilitySlotBorder;
            Rectangle background = new Rectangle(frame.X + border, frame.Y + border,
                frame.Width - border * 2, frame.Height - border * 2);
            spriteBatch.Draw(blankTexture, background, HudConstants.AbilitySlotBackgroundColor);
        }
    }
}
