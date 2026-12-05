using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Rubaska.Core.Config;
using Rubaska.Core.Inputs;
using Rubaska.Core.Localization;

namespace Rubaska.Screens;

/// <summary>
/// Shown when the player levels up: the game is paused while a row of
/// randomly picked upgrade cards is displayed. Upgrades are stubs for now —
/// picking a card only closes the screen.
/// </summary>
class LevelUpScreen : GameScreen
{
    private const int CardWidth = 170;
    private const int CardHeight = 200;
    private const int CardSpacing = 24;
    private const int CardBorder = 2;
    private const int ScreenMargin = 24;

    private static readonly Color CardFrameColor = new Color(255, 255, 255, 160);
    private static readonly Color CardBackgroundColor = new Color(10, 14, 28, 220);

    private static readonly string[] UpgradePool =
    {
        "+10% Damage",
        "+10% Attack Speed",
        "+15% Effect Area",
        "+1 Max Health",
        "+10% Move Speed",
        "-10% Cooldown",
    };

    private static readonly Random random = new Random();

    private readonly string[] offeredUpgrades;

    private Texture2D blankTexture;

    public LevelUpScreen()
    {
        TransitionOnTime = TimeSpan.FromSeconds(0.25);
        TransitionOffTime = TimeSpan.FromSeconds(0.15);

        offeredUpgrades = PickUpgrades(GameConfig.Experience.CardCount);
    }

    public override void LoadContent()
    {
        base.LoadContent();

        blankTexture = ScreenManager.Game.Content.Load<Texture2D>("Sprites/blank");
    }

    public override void HandleInput(GameTime gameTime, InputState inputState)
    {
        base.HandleInput(gameTime, inputState);

        for (int i = 0; i < offeredUpgrades.Length; i++)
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
        ExitScreen();
    }

    public override void Draw(GameTime gameTime)
    {
        ScreenManager.FadeBackBufferToBlack(0.65f * TransitionAlpha);

        SpriteBatch spriteBatch = ScreenManager.SpriteBatch;

        spriteBatch.Begin(SpriteSortMode.Deferred, null, null, null, null, null, ScreenManager.GlobalTransformation);

        DrawCenteredText(spriteBatch, Resources.LevelUpTitle, 90f, Color.White);
        DrawCenteredText(spriteBatch, Resources.ChooseUpgrade, 130f, Color.LightGray);

        for (int i = 0; i < offeredUpgrades.Length; i++)
            DrawCard(spriteBatch, i);

        spriteBatch.End();

        base.Draw(gameTime);
    }

    private void DrawCard(SpriteBatch spriteBatch, int index)
    {
        Rectangle bounds = GetCardBounds(index);
        float alpha = TransitionAlpha;

        spriteBatch.Draw(blankTexture, bounds, CardFrameColor * alpha);

        Rectangle inner = new Rectangle(bounds.X + CardBorder, bounds.Y + CardBorder,
            bounds.Width - CardBorder * 2, bounds.Height - CardBorder * 2);
        spriteBatch.Draw(blankTexture, inner, CardBackgroundColor * alpha);

        string number = (index + 1).ToString();
        DrawCenteredText(spriteBatch, number, bounds.Top + 20f, Color.White);

        Vector2 nameSize = ScreenManager.Font.MeasureString(offeredUpgrades[index]);
        DrawCenteredText(spriteBatch, offeredUpgrades[index],
            bounds.Center.Y - nameSize.Y / 2f, Color.White);

        string hint = "[" + number + "]";
        Vector2 hintSize = ScreenManager.Font.MeasureString(hint);
        DrawCenteredText(spriteBatch, hint, bounds.Bottom - hintSize.Y - 14f, Color.Gray);
    }

    private void DrawCenteredText(SpriteBatch spriteBatch, string text, float y, Color color)
    {
        Vector2 size = ScreenManager.Font.MeasureString(text);
        Vector2 position = new Vector2((ScreenManager.BaseScreenSize.X - size.X) / 2f, y);
        spriteBatch.DrawString(ScreenManager.Font, text, position, color * TransitionAlpha);
    }

    private Rectangle GetCardBounds(int index)
    {
        int count = offeredUpgrades.Length;
        float screenWidth = ScreenManager.BaseScreenSize.X;

        int cardWidth = Math.Min(CardWidth,
            ((int)screenWidth - ScreenMargin * 2 - (count - 1) * CardSpacing) / count);
        int totalWidth = count * cardWidth + (count - 1) * CardSpacing;

        int startX = ((int)screenWidth - totalWidth) / 2;
        int y = (int)(ScreenManager.BaseScreenSize.Y * 0.42f);

        return new Rectangle(startX + index * (cardWidth + CardSpacing), y, cardWidth, CardHeight);
    }

    private static string[] PickUpgrades(int count)
    {
        string[] pool = (string[])UpgradePool.Clone();
        for (int i = pool.Length - 1; i > 0; i--)
        {
            int j = random.Next(i + 1);
            (pool[i], pool[j]) = (pool[j], pool[i]);
        }

        string[] result = new string[Math.Min(count, pool.Length)];
        Array.Copy(pool, result, result.Length);
        return result;
    }
}