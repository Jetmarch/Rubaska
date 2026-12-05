using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace Rubaska.Core;

class WorldGrid
{
    private readonly bool[] _walkable;
    private readonly List<Enemy>[] _enemies;

    public int Columns { get; }
    public int Rows { get; }
    public float CellSize { get; }

    public WorldGrid(int worldWidth, int worldHeight, float cellSize)
    {
        CellSize = cellSize;
        Columns = (int)Math.Ceiling(worldWidth / cellSize);
        Rows = (int)Math.Ceiling(worldHeight / cellSize);

        _walkable = new bool[Columns * Rows];
        Array.Fill(_walkable, true);

        _enemies = new List<Enemy>[Columns * Rows];
        for (int i = 0; i < _enemies.Length; i++)
            _enemies[i] = new List<Enemy>();
    }

    public int CellIndex(Point cell) => cell.Y * Columns + cell.X;

    public Point WorldToCell(Vector2 worldPosition)
    {
        int x = (int)Math.Floor(worldPosition.X / CellSize);
        int y = (int)Math.Floor(worldPosition.Y / CellSize);

        return new Point(
            Math.Clamp(x, 0, Columns - 1),
            Math.Clamp(y, 0, Rows - 1));
    }

    public Vector2 CellCenter(Point cell)
    {
        return new Vector2((cell.X + 0.5f) * CellSize, (cell.Y + 0.5f) * CellSize);
    }

    public bool IsInside(Point cell)
    {
        return cell.X >= 0 && cell.X < Columns && cell.Y >= 0 && cell.Y < Rows;
    }

    public bool IsWalkable(Point cell)
    {
        return IsInside(cell) && _walkable[CellIndex(cell)];
    }

    public void SetWalkable(Rectangle worldArea, bool walkable)
    {
        Point min = WorldToCell(new Vector2(worldArea.Left, worldArea.Top));
        Point max = WorldToCell(new Vector2(worldArea.Right - 1, worldArea.Bottom - 1));

        for (int y = min.Y; y <= max.Y; y++)
            for (int x = min.X; x <= max.X; x++)
                _walkable[CellIndex(new Point(x, y))] = walkable;
    }

    public void Rebuild(IReadOnlyList<Enemy> enemies)
    {
        foreach (List<Enemy> cell in _enemies)
            cell.Clear();

        foreach (Enemy enemy in enemies)
        {
            if (!enemy.IsAlive)
                continue;

            _enemies[CellIndex(WorldToCell(enemy.Position))].Add(enemy);
        }
    }

    public void GetEnemiesNear(Vector2 worldPosition, float radius, List<Enemy> results)
    {
        results.Clear();

        Point min = WorldToCell(worldPosition - new Vector2(radius));
        Point max = WorldToCell(worldPosition + new Vector2(radius));

        for (int y = min.Y; y <= max.Y; y++)
            for (int x = min.X; x <= max.X; x++)
                results.AddRange(_enemies[CellIndex(new Point(x, y))]);
    }
}
