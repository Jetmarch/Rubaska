using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Rubaska.Core;
using Rubaska.Core.Inputs;
using Rubaska.Core.Localization;
using Rubaska.Core.Upgrades;

namespace Rubaska.Screens;

/// <summary>
/// Shown after an upgrade card is picked: the player places the card's shape
/// on the run's <see cref="UpgradeBoard"/>. Left click places the piece, R or
/// right click rotates it, Esc skips the placement (the upgrade is lost). The
/// upgrade takes effect only once its shape is on the board.
/// </summary>
class ShapePlacementScreen : GameScreen
{
    private const int CellSize = 26;
    private const int CellGap = 2;
    private const int GridTop = 104;
    private const int NoSpaceTextY = 384;
    private const int HintTextY = 444;

    private static readonly Color FrameColor = new Color(255, 255, 255, 160);
    private static readonly Color GridCellColor = new Color(30, 38, 60, 220);
    private static readonly Color ValidGhostColor = new Color(120, 220, 120, 170);
    private static readonly Color InvalidGhostColor = new Color(255, 110, 110, 170);
    private static readonly Color WarningColor = new Color(255, 110, 110);

    private readonly UpgradeManager upgrades;
    private readonly UpgradeBoard board;
    private readonly UpgradeOffer offer;
    private readonly bool hasAnyPlacement;

    private Texture2D blankTexture;
    private int rotation;
    private Point? hoverOrigin;

    public ShapePlacementScreen(UpgradeManager upgrades, UpgradeBoard board, UpgradeOffer offer)
    {
        this.upgrades = upgrades;
        this.board = board;
        this.offer = offer;

        TransitionOnTime = TimeSpan.FromSeconds(0.25);
        TransitionOffTime = TimeSpan.FromSeconds(0.15);

        hasAnyPlacement = board.HasAnyPlacement(offer.Shape);
    }

    public override void LoadContent()
    {
        base.LoadContent();

        blankTexture = ScreenManager.Game.Content.Load<Texture2D>("Sprites/blank");
    }

    public override void HandleInput(GameTime gameTime, InputState inputState)
    {
        base.HandleInput(gameTime, inputState);

        if (inputState.IsMenuCancel(ControllingPlayer, out _))
        {
            ExitScreen();
            return;
        }

        if (!hasAnyPlacement)
            return;

        hoverOrigin = TryGetHoveredOrigin(inputState, out Point hovered) ? hovered : (Point?)null;

        if (inputState.IsNewKeyPress(Keys.R, ControllingPlayer, out _) || inputState.IsRightMoustButtonClicked())
            rotation = (rotation + 1) % 4;

        if (hoverOrigin.HasValue && inputState.IsLeftMouseButtonClicked())
            TryPlaceAt(hoverOrigin.Value);
    }

    private void TryPlaceAt(Point origin)
    {
        IReadOnlyList<Point> cells = offer.Shape.GetCells(rotation);
        if (!board.CanPlace(cells, origin))
            return;

        upgrades.Apply(offer.Upgrade);
        board.Place(cells, origin, offer.Upgrade.Id);
        ExitScreen();
    }

    /// <summary>
    /// Maps the mouse cursor to a board cell; the shape's bounding box is
    /// anchored so the hovered cell becomes its top-left corner.
    /// </summary>
    private bool TryGetHoveredOrigin(InputState inputState, out Point origin)
    {
        Vector2 cursor = inputState.TransformCursorLocation(
            new Vector2(inputState.CurrentMouseState.X, inputState.CurrentMouseState.Y));

        Rectangle grid = GetGridBounds();
        origin = new Point((int)((cursor.X - grid.X) / CellSize), (int)((cursor.Y - grid.Y) / CellSize));

        return cursor.X >= grid.X && cursor.Y >= grid.Y && cursor.X < grid.Right && cursor.Y < grid.Bottom;
    }

    public override void Draw(GameTime gameTime)
    {
        ScreenManager.FadeBackBufferToBlack(0.65f * TransitionAlpha);

        SpriteBatch spriteBatch = ScreenManager.SpriteBatch;

        spriteBatch.Begin(SpriteSortMode.Deferred, null, null, null, null, null, ScreenManager.GlobalTransformation);

        DrawCenteredText(spriteBatch, Resources.PlaceUpgradeTitle, 36f, Color.White);
        DrawCenteredText(spriteBatch, offer.Upgrade.Name, 62f, UpgradeTargetColors.For(offer.Upgrade.Target));

        DrawBoard(spriteBatch);
        DrawGhost(spriteBatch);

        if (!hasAnyPlacement)
            DrawCenteredText(spriteBatch, Resources.NoSpaceForShape, NoSpaceTextY, WarningColor);

        DrawCenteredText(spriteBatch, Resources.PlacementHint, HintTextY, Color.Gray);

        spriteBatch.End();

        base.Draw(gameTime);
    }

    private void DrawBoard(SpriteBatch spriteBatch)
    {
        Rectangle grid = GetGridBounds();
        float alpha = TransitionAlpha;

        spriteBatch.Draw(blankTexture, grid, FrameColor * alpha);

        for (int y = 0; y < board.Height; y++)
        {
            for (int x = 0; x < board.Width; x++)
            {
                string upgradeId = board.GetCell(x, y);
                Color color = upgradeId != null ? UpgradeTargetColors.ForUpgrade(upgradeId) : GridCellColor;
                spriteBatch.Draw(blankTexture, GetCellRect(grid, x, y), color * alpha);
            }
        }
    }

    private void DrawGhost(SpriteBatch spriteBatch)
    {
        if (!hasAnyPlacement || !hoverOrigin.HasValue)
            return;

        Point origin = hoverOrigin.Value;
        IReadOnlyList<Point> cells = offer.Shape.GetCells(rotation);
        bool valid = board.CanPlace(cells, origin);
        Color color = (valid ? ValidGhostColor : InvalidGhostColor) * TransitionAlpha;

        Rectangle grid = GetGridBounds();
        foreach (Point cell in cells)
        {
            int x = origin.X + cell.X;
            int y = origin.Y + cell.Y;
            if (x < 0 || y < 0 || x >= board.Width || y >= board.Height)
                continue;

            spriteBatch.Draw(blankTexture, GetCellRect(grid, x, y), color);
        }
    }

    private static Rectangle GetCellRect(Rectangle grid, int x, int y)
    {
        return new Rectangle(grid.X + x * CellSize + CellGap / 2, grid.Y + y * CellSize + CellGap / 2,
            CellSize - CellGap, CellSize - CellGap);
    }

    private Rectangle GetGridBounds()
    {
        int width = board.Width * CellSize;
        int height = board.Height * CellSize;
        int x = ((int)ScreenManager.BaseScreenSize.X - width) / 2;

        return new Rectangle(x, GridTop, width, height);
    }

    private void DrawCenteredText(SpriteBatch spriteBatch, string text, float y, Color color)
    {
        Vector2 size = ScreenManager.Font.MeasureString(text);
        Vector2 position = new Vector2((ScreenManager.BaseScreenSize.X - size.X) / 2f, y);
        spriteBatch.DrawString(ScreenManager.Font, text, position, color * TransitionAlpha);
    }
}
