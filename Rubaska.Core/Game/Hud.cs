using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Rubaska.Core.Config;
using Rubaska.Core.Items;
using Rubaska.Core.Weapons;

namespace Rubaska.Core;

class Hud
{
    private readonly Player player;
    private readonly WeaponSystem weaponSystem;
    private readonly SpriteFont font;
    private readonly Texture2D blankTexture;
    private readonly Vector2 screenSize;

    public Hud(Player player, WeaponSystem weaponSystem, SpriteFont font, Texture2D blankTexture, Vector2 screenSize)
    {
        this.player = player;
        this.weaponSystem = weaponSystem;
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
        float ratio = MathHelper.Clamp(player.Health / player.MaxHealth, 0f, 1f);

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

        string healthText = $"{(int)MathF.Ceiling(player.Health)}/{(int)player.MaxHealth}";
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

        Weapon activeWeapon = weaponSystem.ActiveWeapon;
        Item item = player.Item;

        for (int i = 0; i < HudConstants.AbilitySlotCount; i++)
        {
            Rectangle frame = new Rectangle(
                startX + i * (HudConstants.AbilitySlotSize + HudConstants.AbilitySlotSpacing),
                slotY, HudConstants.AbilitySlotSize, HudConstants.AbilitySlotSize);
            bool isActiveSlot = i == 0 && activeWeapon != null;
            bool isDashSlot = i == 1;
            bool isItemSlot = i == 2 && item != null;

            Color frameColor = HudConstants.AbilitySlotFrameColor;
            if (isActiveSlot)
                frameColor = HudConstants.ActiveSlotFrameColor;
            else if (isDashSlot && player.Dash.CooldownRatio <= 0f)
                frameColor = HudConstants.DashSlotReadyFrameColor;
            else if (isItemSlot && item.IsEngaged)
                frameColor = HudConstants.ActiveSlotFrameColor;

            spriteBatch.Draw(blankTexture, frame, frameColor);

            int border = HudConstants.AbilitySlotBorder;
            Rectangle background = new Rectangle(frame.X + border, frame.Y + border,
                frame.Width - border * 2, frame.Height - border * 2);
            spriteBatch.Draw(blankTexture, background, HudConstants.AbilitySlotBackgroundColor);

            if (isActiveSlot)
                DrawActiveWeaponSlot(spriteBatch, frame, background, activeWeapon);
            else if (isDashSlot)
                DrawDashSlot(spriteBatch, background);
            else if (isItemSlot)
                DrawItemSlot(spriteBatch, frame, background, item);
        }
    }

    private void DrawDashSlot(SpriteBatch spriteBatch, Rectangle background)
    {
        spriteBatch.Draw(blankTexture, new Rectangle(background.X + 10, background.Y + 9, 16, 4), HudConstants.DashIconColor);
        spriteBatch.Draw(blankTexture, new Rectangle(background.X + 6, background.Y + 16, 24, 4), HudConstants.DashIconColor);
        spriteBatch.Draw(blankTexture, new Rectangle(background.X + 10, background.Y + 23, 16, 4), HudConstants.DashIconColor);

        DrawCooldownOverlay(spriteBatch, background, player.Dash.CooldownRatio);
    }

    private void DrawActiveWeaponSlot(SpriteBatch spriteBatch, Rectangle frame, Rectangle background, Weapon weapon)
    {
        Rectangle icon = new Rectangle(background.X + 4, background.Y + 4, background.Width - 8, 8);
        spriteBatch.Draw(blankTexture, icon, weapon.TintColor);

        float busyRatio = weapon.ReloadRatio > 0f ? weapon.ReloadRatio : weapon.CooldownRatio;
        DrawCooldownOverlay(spriteBatch, background, busyRatio);

        if (weapon.Ammo is (int current, int max))
        {
            string ammoText = $"{current}/{max}";
            Vector2 ammoSize = font.MeasureString(ammoText);
            Vector2 ammoPosition = new Vector2(
                frame.Center.X - ammoSize.X / 2f,
                background.Y + 14f);
            spriteBatch.DrawString(font, ammoText, ammoPosition + Vector2.One, Color.Black);
            spriteBatch.DrawString(font, ammoText, ammoPosition, Color.White);
        }

        Vector2 nameSize = font.MeasureString(weapon.Name);
        Vector2 namePosition = new Vector2(
            frame.X - HudConstants.HealthTextOffset - nameSize.X,
            frame.Center.Y - nameSize.Y / 2f);
        spriteBatch.DrawString(font, weapon.Name, namePosition + Vector2.One, Color.Black);
        spriteBatch.DrawString(font, weapon.Name, namePosition, Color.White);
    }

    private void DrawItemSlot(SpriteBatch spriteBatch, Rectangle frame, Rectangle background, Item item)
    {
        Rectangle icon = new Rectangle(background.X + 4, background.Y + 4, background.Width - 8, 8);
        spriteBatch.Draw(blankTexture, icon, item.TintColor);

        DrawCooldownOverlay(spriteBatch, background, item.CooldownRatio);

        Vector2 nameSize = font.MeasureString(item.Name);
        Vector2 namePosition = new Vector2(
            frame.Center.X - nameSize.X / 2f,
            frame.Y - nameSize.Y - 4f);
        spriteBatch.DrawString(font, item.Name, namePosition + Vector2.One, Color.Black);
        spriteBatch.DrawString(font, item.Name, namePosition, Color.White);
    }

    private void DrawCooldownOverlay(SpriteBatch spriteBatch, Rectangle background, float ratio)
    {
        if (ratio <= 0f)
            return;

        int overlayHeight = (int)MathF.Ceiling(background.Height * ratio);
        Rectangle overlay = new Rectangle(background.X, background.Bottom - overlayHeight,
            background.Width, overlayHeight);
        spriteBatch.Draw(blankTexture, overlay, HudConstants.ActiveSlotOverlayColor);
    }
}
