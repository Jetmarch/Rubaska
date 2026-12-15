using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Rubaska.Core.Config;
using Rubaska.Core.Inputs;
using Rubaska.Core.Rendering;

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

    private static readonly Color TimelineBackgroundColor = new Color(0, 0, 0, 150);
    private static readonly Color TimelineAxisColor = new Color(255, 255, 255, 45);
    private static readonly Color TimelineNowColor = new Color(255, 255, 255, 220);
    private static readonly Color TimelineNextFireColor = new Color(255, 255, 255, 170);
    private static readonly Color TimelineEventColor = new Color(255, 80, 80, 220);
    private static readonly Color TimelineTextColor = Color.White;
    private static readonly Color[] TimelinePhaseColors =
    {
        new Color(90, 200, 255, 150),
        new Color(120, 230, 120, 150),
        new Color(255, 200, 90, 150),
        new Color(255, 120, 210, 150),
        new Color(180, 150, 255, 150),
        new Color(100, 220, 210, 150),
    };

    private const float ArrowLengthFactor = 0.35f;
    private const float LineThickness = 2f;

    private const float TimelinePastSeconds = 30f;
    private const float TimelineFutureSeconds = 90f;
    private const float TimelineMargin = 20f;
    private const float TimelineLaneHeight = 12f;
    private const float TimelineEventBandHeight = 8f;
    private const float TimelineLabelScale = 0.45f;
    private const float TimelineAxisStepSeconds = 30f;

    private WorldGrid _grid;
    private FlowField _flowField;
    private readonly IReadOnlyList<Enemy> _enemies;
    private readonly SpawnTimeline _spawnTimeline;
    private readonly Vector2 _viewSize;

    private Texture2D _blankTexture;
    private SpriteFont _font;

    public bool IsEnabled { get; private set; }

    public ArenaDebugOverlay(WorldGrid grid, FlowField flowField, IReadOnlyList<Enemy> enemies,
        SpawnTimeline spawnTimeline, Vector2 viewSize)
    {
        _grid = grid;
        _flowField = flowField;
        _enemies = enemies;
        _spawnTimeline = spawnTimeline;
        _viewSize = viewSize;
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
        _font = content.Load<SpriteFont>("Fonts/Hud");
    }

    public void Update(InputState inputState)
    {
        if (inputState.IsNewKeyPress(Keys.L, null, out _))
            IsEnabled = !IsEnabled;
    }

    public void DrawWorld(BillboardRenderer renderer, ArenaCamera camera, Texture2D blankTexture)
    {
        if (!IsEnabled)
            return;

        DrawFlowField(renderer, camera, blankTexture);
        DrawEnemies(renderer, camera, blankTexture);
    }

    public void DrawScreen(SpriteBatch spriteBatch, Matrix globalTransform)
    {
        if (!IsEnabled)
            return;

        spriteBatch.Begin(SpriteSortMode.Deferred, null, null, null, null, null, globalTransform);
        DrawTimeline(spriteBatch);
        spriteBatch.End();
    }

    private void DrawFlowField(BillboardRenderer renderer, ArenaCamera camera, Texture2D blankTexture)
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
                    DrawCell(renderer, camera, blankTexture, cell, BlockedCellColor);
                    continue;
                }

                int cost = _flowField.GetIntegrationCost(cell);

                if (cost == int.MaxValue)
                {
                    DrawCell(renderer, camera, blankTexture, cell, UnreachableCellColor);
                    continue;
                }

                Vector2 direction = _flowField.GetDirection(cell);

                if (direction == Vector2.Zero)
                    continue;

                float t = maxCost > 0 ? (float)cost / maxCost : 0f;
                Color color = Color.Lerp(FlowNearColor, FlowFarColor, t);
                Vector2 center = _grid.CellCenter(cell);

                DrawLine(renderer, camera, blankTexture, center, center + direction * (_grid.CellSize * ArrowLengthFactor), color);
            }
        }

        if (_grid.IsWalkable(_flowField.TargetCell))
            DrawCell(renderer, camera, blankTexture, _flowField.TargetCell, TargetCellColor);
    }

    private void DrawEnemies(BillboardRenderer renderer, ArenaCamera camera, Texture2D blankTexture)
    {
        foreach (Enemy enemy in _enemies)
        {
            if (!enemy.IsAlive || enemy.Heading == Vector2.Zero)
                continue;

            float headingAngle = MathF.Atan2(enemy.Heading.Y, enemy.Heading.X);
            float length = enemy.BoundingRectangle.Height;
            float halfAngle = enemy.AttackConeHalfAngle;

            DrawLine(renderer, camera, blankTexture, enemy.Position, enemy.Position + enemy.Heading * length, HeadingColor);
            DrawLine(renderer, camera, blankTexture, enemy.Position, enemy.Position + AngleToVector(headingAngle - halfAngle) * length, ConeColor);
            DrawLine(renderer, camera, blankTexture, enemy.Position, enemy.Position + AngleToVector(headingAngle + halfAngle) * length, ConeColor);
        }
    }

    private void DrawTimeline(SpriteBatch spriteBatch)
    {
        if (_spawnTimeline == null || !_spawnTimeline.HasSchedule)
            return;

        float now = _spawnTimeline.ElapsedTime;
        float windowStart = now - TimelinePastSeconds;
        float windowLength = TimelinePastSeconds + TimelineFutureSeconds;

        float stripX = TimelineMargin;
        float stripWidth = _viewSize.X - TimelineMargin * 2f;
        if (stripWidth <= 0f)
            return;

        float MapTime(float t) => stripX + (t - windowStart) / windowLength * stripWidth;

        // Assign each phase a lane, Gantt-style, so overlapping phases stay readable.
        IReadOnlyList<SpawnTimeline.PhaseRuntime> phases = _spawnTimeline.Phases;
        int[] lanes = new int[phases.Count];
        List<float> laneEnds = new List<float>();

        List<int> order = new List<int>(phases.Count);
        for (int i = 0; i < phases.Count; i++)
            order.Add(i);
        order.Sort((a, b) => phases[a].Config.From.CompareTo(phases[b].Config.From));

        foreach (int index in order)
        {
            float from = phases[index].Config.From;
            int lane = laneEnds.FindIndex(end => end <= from);
            if (lane < 0)
            {
                lane = laneEnds.Count;
                laneEnds.Add(phases[index].Config.To);
            }
            else
            {
                laneEnds[lane] = phases[index].Config.To;
            }

            lanes[index] = lane;
        }

        int laneCount = Math.Max(laneEnds.Count, 1);
        float lanesHeight = laneCount * TimelineLaneHeight;
        float stripTop = _viewSize.Y - TimelineMargin - lanesHeight
            - TimelineEventBandHeight - 16f;

        FillRect(spriteBatch, stripX, stripTop, stripWidth, lanesHeight + TimelineEventBandHeight,
            TimelineBackgroundColor);

        for (int i = 0; i < phases.Count; i++)
        {
            SpawnPhaseConfig phase = phases[i].Config;

            float startX = MathF.Max(MapTime(phase.From), stripX);
            float endX = MathF.Min(MapTime(phase.To), stripX + stripWidth);
            if (endX <= startX)
                continue;

            float laneY = stripTop + lanes[i] * TimelineLaneHeight;
            FillRect(spriteBatch, startX, laneY + 1f, endX - startX, TimelineLaneHeight - 2f,
                TimelinePhaseColors[i % TimelinePhaseColors.Length]);

            Vector2 labelSize = _font.MeasureString(phase.EnemyType) * TimelineLabelScale;
            if (labelSize.X <= endX - startX - 4f)
            {
                Vector2 labelPos = new Vector2(startX + 2f, laneY + (TimelineLaneHeight - labelSize.Y) / 2f);
                spriteBatch.DrawString(_font, phase.EnemyType, labelPos, TimelineTextColor, 0f, Vector2.Zero,
                    TimelineLabelScale, SpriteEffects.None, 0f);
            }

            float nextFire = phases[i].NextFire;
            if (nextFire >= windowStart && nextFire <= windowStart + windowLength)
                FillRect(spriteBatch, MapTime(nextFire), laneY + 1f, 2f, TimelineLaneHeight - 2f, TimelineNextFireColor);
        }

        float bandHeight = lanesHeight + TimelineEventBandHeight;

        foreach (SpawnEventConfig spawnEvent in _spawnTimeline.Events)
        {
            if (spawnEvent.Time < windowStart || spawnEvent.Time > windowStart + windowLength)
                continue;

            float x = MapTime(spawnEvent.Time);
            FillRect(spriteBatch, x - 1f, stripTop, 3f, bandHeight, TimelineEventColor);

            string label = $"{spawnEvent.EnemyType}x{spawnEvent.Count}";
            Vector2 labelSize = _font.MeasureString(label) * TimelineLabelScale;
            float labelX = MathHelper.Clamp(x - labelSize.X / 2f, stripX, stripX + stripWidth - labelSize.X);
            spriteBatch.DrawString(_font, label, new Vector2(labelX, stripTop - labelSize.Y - 1f),
                TimelineEventColor, 0f, Vector2.Zero, TimelineLabelScale, SpriteEffects.None, 0f);
        }

        for (float t = MathF.Ceiling(windowStart / TimelineAxisStepSeconds) * TimelineAxisStepSeconds;
             t <= windowStart + windowLength;
             t += TimelineAxisStepSeconds)
        {
            float x = MapTime(t);
            FillRect(spriteBatch, x, stripTop, 1f, bandHeight, TimelineAxisColor);

            string label = FormatTime(t);
            Vector2 labelSize = _font.MeasureString(label) * TimelineLabelScale;
            float labelX = MathHelper.Clamp(x - labelSize.X / 2f, stripX, stripX + stripWidth - labelSize.X);
            spriteBatch.DrawString(_font, label, new Vector2(labelX, stripTop + bandHeight + 2f),
                TimelineTextColor, 0f, Vector2.Zero, TimelineLabelScale, SpriteEffects.None, 0f);
        }

        float nowX = MapTime(now);
        FillRect(spriteBatch, nowX, stripTop - 4f, 2f, bandHeight + 4f, TimelineNowColor);

        string nowLabel = FormatTime(now);
        Vector2 nowLabelSize = _font.MeasureString(nowLabel) * TimelineLabelScale;
        float nowLabelX = MathHelper.Clamp(nowX - nowLabelSize.X - 3f, stripX, stripX + stripWidth - nowLabelSize.X);
        spriteBatch.DrawString(_font, nowLabel, new Vector2(nowLabelX, stripTop - nowLabelSize.Y - 1f),
            TimelineNowColor, 0f, Vector2.Zero, TimelineLabelScale, SpriteEffects.None, 0f);
    }

    private void DrawCell(BillboardRenderer renderer, ArenaCamera camera, Texture2D blankTexture, Point cell, Color color)
    {
        float size = _grid.CellSize;
        Vector2 center = new Vector2((cell.X + 0.5f) * size, (cell.Y + 0.5f) * size);
        renderer.DrawGroundDecal(blankTexture, null, center, 0.4f, size, size, 0f, color);
    }

    private void FillRect(SpriteBatch spriteBatch, float x, float y, float width, float height, Color color)
    {
        spriteBatch.Draw(_blankTexture, new Rectangle((int)x, (int)y, (int)width, (int)height), color);
    }

    private void DrawLine(BillboardRenderer renderer, ArenaCamera camera, Texture2D blankTexture, Vector2 from, Vector2 to, Color color)
    {
        renderer.DrawBeam3D(camera, blankTexture,
            new Vector3(from.X, 1.2f, from.Y),
            new Vector3(to.X, 1.2f, to.Y),
            LineThickness, color, additive: false);
    }

    private static string FormatTime(float seconds)
    {
        int total = Math.Max(0, (int)seconds);
        return $"{total / 60}:{total % 60:00}";
    }

    private static Vector2 AngleToVector(float angle)
    {
        return new Vector2(MathF.Cos(angle), MathF.Sin(angle));
    }
}
