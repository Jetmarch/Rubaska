using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Rubaska.Core.Inputs;

namespace Rubaska.Core.Debugging;

class ArenaDebugOverlay
{
    private static readonly Color BlockedCellColor = new Color(255, 0, 0, 60);
    private static readonly Color UnreachableCellColor = new Color(128, 128, 128, 60);
    private static readonly Color TargetCellColor = new Color(0, 255, 0, 80);
    private static readonly Color FlowNearColor = new Color(80, 255, 80, 200);
    private static readonly Color FlowFarColor = new Color(80, 80, 255, 200);
    private static readonly Color HeadingColor = Color.Yellow;
    private static readonly Color ConeColor = new Color(255, 60, 60);

    private const float ArrowLengthFactor = 0.35f;
    private const float LineThickness = 2f;

    private WorldGrid _grid;
    private FlowField _flowField;
    private readonly IReadOnlyList<Enemy> _enemies;

    private Texture2D _blankTexture;

    public bool IsEnabled { get; private set; }

    public ArenaDebugOverlay(WorldGrid grid, FlowField flowField, IReadOnlyList<Enemy> enemies)
    {
        _grid = grid;
        _flowField = flowField;
        _enemies = enemies;
    }

    /// <summary>Repoints the overlay at rebuilt field state (e.g. after the world is resized).</summary>
    public void SetField(WorldGrid grid, FlowField flowField)
    {
        _grid = grid;
        _flowField = flowField;
    }

    public void LoadContent(ContentManager content)
    {
        _blankTexture = content.Load<Texture2D>("Sprites/blank");
    }

    public void Update(InputState inputState)
    {
        if (inputState.IsNewKeyPress(Keys.L, null, out _))
            IsEnabled = !IsEnabled;
    }

    public void Draw(SpriteBatch spriteBatch)
    {
        if (!IsEnabled)
            return;

        DrawFlowField(spriteBatch);
        DrawEnemies(spriteBatch);
    }

    private void DrawFlowField(SpriteBatch spriteBatch)
    {
        int maxCost = 0;

        for (int y = 0; y < _grid.Rows; y++)
        {
            for (int x = 0; x < _grid.Columns; x++)
            {
                int cost = _flowField.GetIntegrationCost(new Point(x, y));

                if (cost != int.MaxValue && cost > maxCost)
                    maxCost = cost;
            }
        }

        for (int y = 0; y < _grid.Rows; y++)
        {
            for (int x = 0; x < _grid.Columns; x++)
            {
                Point cell = new Point(x, y);

                if (!_grid.IsWalkable(cell))
                {
                    DrawCell(spriteBatch, cell, BlockedCellColor);
                    continue;
                }

                int cost = _flowField.GetIntegrationCost(cell);

                if (cost == int.MaxValue)
                {
                    DrawCell(spriteBatch, cell, UnreachableCellColor);
                    continue;
                }

                Vector2 direction = _flowField.GetDirection(cell);

                if (direction == Vector2.Zero)
                    continue;

                float t = maxCost > 0 ? (float)cost / maxCost : 0f;
                Color color = Color.Lerp(FlowNearColor, FlowFarColor, t);
                Vector2 center = _grid.CellCenter(cell);

                DrawLine(spriteBatch, center, center + direction * (_grid.CellSize * ArrowLengthFactor), color);
            }
        }

        if (_grid.IsWalkable(_flowField.TargetCell))
            DrawCell(spriteBatch, _flowField.TargetCell, TargetCellColor);
    }

    private void DrawEnemies(SpriteBatch spriteBatch)
    {
        foreach (Enemy enemy in _enemies)
        {
            if (!enemy.IsAlive || enemy.Heading == Vector2.Zero)
                continue;

            float headingAngle = MathF.Atan2(enemy.Heading.Y, enemy.Heading.X);
            float length = enemy.BoundingRectangle.Height;
            float halfAngle = enemy.AttackConeHalfAngle;

            DrawLine(spriteBatch, enemy.Position, enemy.Position + enemy.Heading * length, HeadingColor);
            DrawLine(spriteBatch, enemy.Position, enemy.Position + AngleToVector(headingAngle - halfAngle) * length, ConeColor);
            DrawLine(spriteBatch, enemy.Position, enemy.Position + AngleToVector(headingAngle + halfAngle) * length, ConeColor);
        }
    }

    private void DrawCell(SpriteBatch spriteBatch, Point cell, Color color)
    {
        float size = _grid.CellSize;

        spriteBatch.Draw(_blankTexture,
            new Rectangle((int)(cell.X * size), (int)(cell.Y * size), (int)size, (int)size), color);
    }

    private void DrawLine(SpriteBatch spriteBatch, Vector2 from, Vector2 to, Color color)
    {
        Vector2 delta = to - from;
        float length = delta.Length();

        if (length < 0.0001f)
            return;

        float angle = MathF.Atan2(delta.Y, delta.X);
        Vector2 scale = new Vector2(length / _blankTexture.Width, LineThickness / _blankTexture.Height);

        spriteBatch.Draw(_blankTexture, from, null, color, angle, Vector2.Zero, scale, SpriteEffects.None, 0f);
    }

    private static Vector2 AngleToVector(float angle)
    {
        return new Vector2(MathF.Cos(angle), MathF.Sin(angle));
    }
}
