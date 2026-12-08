using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace Rubaska.Core.Config;

/// <summary>
/// A Tetris-like polyomino loaded from Config/shapes.json: a fixed set of
/// cells the player places on the run's upgrade board after picking a card.
/// The four rotations are precomputed, each normalized so its top-left
/// occupied cell sits at (0, 0).
/// </summary>
class UpgradeShape
{
    private const int RotationCount = 4;

    private readonly Point[][] rotations;
    private readonly Point[] sizes;

    public string Id { get; }

    /// <summary>Number of occupied cells; the same for every rotation.</summary>
    public int CellCount => rotations[0].Length;

    /// <summary>Fallback shape used when the shape pool is empty.</summary>
    public static UpgradeShape Single { get; } =
        new UpgradeShape("single", BuildRotations(new List<Point> { Point.Zero }));

    private UpgradeShape(string id, Point[][] rotations)
    {
        Id = id;
        this.rotations = rotations;

        sizes = new Point[rotations.Length];
        for (int i = 0; i < rotations.Length; i++)
            sizes[i] = MeasureSize(rotations[i]);
    }

    /// <summary>Occupied cells of the given rotation (0-3), normalized to start at (0, 0).</summary>
    public IReadOnlyList<Point> GetCells(int rotation)
    {
        return rotations[rotation % RotationCount];
    }

    /// <summary>Width (X) and height (Y) in cells of the given rotation.</summary>
    public Point GetSize(int rotation)
    {
        return sizes[rotation % RotationCount];
    }

    /// <summary>
    /// Parses rows of text where 'X' marks an occupied cell and '.' or a space
    /// an empty one. Returns false for empty rows or unknown symbols, so a bad
    /// shapes.json entry can be skipped without breaking the pool.
    /// </summary>
    public static bool TryParse(string id, string[] rows, out UpgradeShape shape)
    {
        shape = null;

        if (rows == null || rows.Length == 0)
            return false;

        List<Point> cells = new List<Point>();
        for (int y = 0; y < rows.Length; y++)
        {
            string row = rows[y] ?? "";

            for (int x = 0; x < row.Length; x++)
            {
                if (row[x] == 'X' || row[x] == 'x')
                    cells.Add(new Point(x, y));
                else if (row[x] != '.' && row[x] != ' ')
                    return false;
            }
        }

        if (cells.Count == 0)
            return false;

        shape = new UpgradeShape(id, BuildRotations(cells));
        return true;
    }

    private static Point[][] BuildRotations(List<Point> cells)
    {
        Point[][] result = new Point[RotationCount][];
        List<Point> current = cells;

        for (int i = 0; i < RotationCount; i++)
        {
            result[i] = Normalize(current);

            List<Point> rotated = new List<Point>(current.Count);
            foreach (Point cell in current)
                rotated.Add(new Point(-cell.Y, cell.X));
            current = rotated;
        }

        return result;
    }

    private static Point[] Normalize(List<Point> cells)
    {
        int minX = int.MaxValue;
        int minY = int.MaxValue;
        foreach (Point cell in cells)
        {
            minX = Math.Min(minX, cell.X);
            minY = Math.Min(minY, cell.Y);
        }

        Point[] normalized = new Point[cells.Count];
        for (int i = 0; i < cells.Count; i++)
            normalized[i] = new Point(cells[i].X - minX, cells[i].Y - minY);

        Array.Sort(normalized, (a, b) => a.Y != b.Y ? a.Y.CompareTo(b.Y) : a.X.CompareTo(b.X));
        return normalized;
    }

    private static Point MeasureSize(Point[] cells)
    {
        int width = 0;
        int height = 0;
        foreach (Point cell in cells)
        {
            width = Math.Max(width, cell.X + 1);
            height = Math.Max(height, cell.Y + 1);
        }

        return new Point(width, height);
    }
}
