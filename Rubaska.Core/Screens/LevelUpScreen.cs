using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Rubaska.Core;
using Rubaska.Core.Audio;
using Rubaska.Core.Config;
using Rubaska.Core.Inputs;
using Rubaska.Core.Localization;
using Rubaska.Core.Upgrades;

namespace Rubaska.Screens;

/// <summary>
/// Shown when the player levels up: the game is paused while a row of
/// upgrade cards picked by the <see cref="UpgradeManager"/> is displayed,
/// each with the shape rolled for it. When <see cref="UpgradeConstants.UseUpgradeBoard"/>
/// is true, picking a card opens the <see cref="ShapePlacementScreen"/> where the
/// shape must be placed on the run's <see cref="UpgradeBoard"/> before the upgrade
/// takes effect; otherwise the upgrade applies immediately.
/// </summary>
class LevelUpScreen : GameScreen
{
    private const int CardWidth = 170;
    private const int CardHeight = 230;
    private const int CardSpacing = 24;
    private const int CardBorder = 2;
    private const int CardTextPadding = 12;
    private const int ScreenMargin = 24;
    private const int PreviewCellSize = 10;

    private static readonly Color CardFrameColor = new Color(255, 255, 255, 160);
    private static readonly Color CardBackgroundColor = new Color(10, 14, 28, 220);

    private readonly UpgradeManager upgrades;
    private readonly UpgradeBoard board;
    private readonly UpgradeOffer[] offers;

    private Texture2D blankTexture;

    public LevelUpScreen(UpgradeManager upgrades, UpgradeBoard board)
    {
        this.upgrades = upgrades;
        this.board = board;

        TransitionOnTime = TimeSpan.FromSeconds(0.25);
        TransitionOffTime = TimeSpan.FromSeconds(0.15);

        offers = upgrades.GetOffers(GameConfig.Experience.CardCount);
    }

    public override void LoadContent()
    {
        base.LoadContent();

        blankTexture = ScreenManager.Game.Content.Load<Texture2D>("Sprites/blank");
    }

    public override void HandleInput(GameTime gameTime, InputState inputState)
    {
        base.HandleInput(gameTime, inputState);

        if (offers.Length == 0)
        {
            ExitScreen();
            return;
        }

        for (int i = 0; i < offers.Length; i++)
        {
            if (inputState.IsNewKeyPress((Keys)((int)Keys.D1 + i), ControllingPlayer, out _)
                || inputState.IsUIClicked(GetCardBounds(i)))
            {
                SelectUpgrade(i);
                return;
            }
        }
    }

    private void SelectUpgrade(int index)
    {
        ScreenManager.Game.Services.GetService<IAudioService>()?.PlayCue("upgradePick");

        if (UpgradeConstants.UseUpgradeBoard)
            ScreenManager.AddScreen(new ShapePlacementScreen(upgrades, board, offers[index]), ControllingPlayer);
        else
            upgrades.Apply(offers[index].Upgrade);

        ExitScreen();
    }

    public override void Draw(GameTime gameTime)
    {
        ScreenManager.FadeBackBufferToBlack(0.65f * TransitionAlpha);

        SpriteBatch spriteBatch = ScreenManager.SpriteBatch;

        spriteBatch.Begin(SpriteSortMode.Deferred, null, null, null, null, null, ScreenManager.GlobalTransformation);

        DrawCenteredText(spriteBatch, Resources.LevelUpTitle, 60f, Color.White);
        DrawCenteredText(spriteBatch, Resources.ChooseUpgrade, 100f, Color.LightGray);

        for (int i = 0; i < offers.Length; i++)
            DrawCard(spriteBatch, i);

        spriteBatch.End();

        base.Draw(gameTime);
    }

    private void DrawCard(SpriteBatch spriteBatch, int index)
    {
        UpgradeDefinition upgrade = offers[index].Upgrade;
        Rectangle bounds = GetCardBounds(index);
        float alpha = TransitionAlpha;

        spriteBatch.Draw(blankTexture, bounds, CardFrameColor * alpha);

        Rectangle inner = new Rectangle(bounds.X + CardBorder, bounds.Y + CardBorder,
            bounds.Width - CardBorder * 2, bounds.Height - CardBorder * 2);
        spriteBatch.Draw(blankTexture, inner, CardBackgroundColor * alpha);

        Rectangle targetStrip = new Rectangle(inner.X, inner.Y, inner.Width, 4);
        spriteBatch.Draw(blankTexture, targetStrip, UpgradeTargetColors.For(upgrade.Target) * alpha);

        float y = bounds.Top + 12f;

        if (upgrade.Weapon != null)
        {
            string weaponName = GameConfig.GetWeapon(upgrade.Weapon)?.Name ?? upgrade.Weapon;
            y = DrawWrappedText(spriteBatch, weaponName, bounds, y, UpgradeTargetColors.For(upgrade.Target));
        }

        string number = (index + 1).ToString();
        Vector2 numberSize = ScreenManager.Font.MeasureString(number);
        DrawCenteredText(spriteBatch, number, y, Color.White);
        y += numberSize.Y + 6f;

        y = DrawWrappedText(spriteBatch, upgrade.Name, bounds, y, Color.White);

        DrawWrappedText(spriteBatch, upgrade.Description, bounds, y + 8f, Color.LightGray);

        int owned = upgrades.GetStackCount(upgrade.Id);
        if (owned > 0)
        {
            string stackText = "x" + (owned + 1);
            Vector2 stackSize = ScreenManager.Font.MeasureString(stackText);
            spriteBatch.DrawString(ScreenManager.Font, stackText,
                new Vector2(bounds.Right - stackSize.X - 8, bounds.Bottom - stackSize.Y - 8), Color.Gray * alpha);
        }

        DrawShapePreview(spriteBatch, index, bounds);

        string hint = "[" + number + "]";
        Vector2 hintSize = ScreenManager.Font.MeasureString(hint);
        DrawCenteredText(spriteBatch, hint, bounds.Bottom - hintSize.Y - 14f, Color.Gray);
    }

    /// <summary>Draws the base orientation of the card's shape above the pick hint.</summary>
    private void DrawShapePreview(SpriteBatch spriteBatch, int index, Rectangle bounds)
    {
        UpgradeShape shape = offers[index].Shape;
        Point size = shape.GetSize(0);

        int startX = bounds.X + (bounds.Width - size.X * PreviewCellSize) / 2;
        int startY = bounds.Bottom - 36 - size.Y * PreviewCellSize;

        Color color = UpgradeTargetColors.For(offers[index].Upgrade.Target) * TransitionAlpha;
        foreach (Point cell in shape.GetCells(0))
        {
            Rectangle cellRect = new Rectangle(startX + cell.X * PreviewCellSize + 1,
                startY + cell.Y * PreviewCellSize + 1, PreviewCellSize - 2, PreviewCellSize - 2);
            spriteBatch.Draw(blankTexture, cellRect, color);
        }
    }

    private float DrawWrappedText(SpriteBatch spriteBatch, string text, Rectangle bounds, float y, Color color)
    {
        float maxWidth = bounds.Width - CardTextPadding * 2;

        foreach (string line in WrapText(text, maxWidth))
        {
            Vector2 size = ScreenManager.Font.MeasureString(line);
            Vector2 position = new Vector2(bounds.X + (bounds.Width - size.X) / 2f, y);
            spriteBatch.DrawString(ScreenManager.Font, line, position, color * TransitionAlpha);
            y += size.Y;
        }

        return y;
    }

    private List<string> WrapText(string text, float maxWidth)
    {
        List<string> lines = new List<string>();
        string current = "";

        foreach (string word in text.Split(' '))
        {
            string candidate = current.Length == 0 ? word : current + " " + word;
            if (current.Length == 0 || ScreenManager.Font.MeasureString(candidate).X <= maxWidth)
            {
                current = candidate;
            }
            else
            {
                lines.Add(current);
                current = word;
            }
        }

        if (current.Length > 0)
            lines.Add(current);

        return lines;
    }

    private void DrawCenteredText(SpriteBatch spriteBatch, string text, float y, Color color)
    {
        Vector2 size = ScreenManager.Font.MeasureString(text);
        Vector2 position = new Vector2((ScreenManager.BaseScreenSize.X - size.X) / 2f, y);
        spriteBatch.DrawString(ScreenManager.Font, text, position, color * TransitionAlpha);
    }

    private Rectangle GetCardBounds(int index)
    {
        int count = offers.Length;
        float screenWidth = ScreenManager.BaseScreenSize.X;

        int cardWidth = Math.Min(CardWidth,
            ((int)screenWidth - ScreenMargin * 2 - (count - 1) * CardSpacing) / count);
        int totalWidth = count * cardWidth + (count - 1) * CardSpacing;

        int startX = ((int)screenWidth - totalWidth) / 2;
        int y = (int)(ScreenManager.BaseScreenSize.Y * 0.42f);

        return new Rectangle(startX + index * (cardWidth + CardSpacing), y, cardWidth, CardHeight);
    }
}