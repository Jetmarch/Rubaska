using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Rubaska.Core.Config;

namespace Rubaska.Core.Upgrades;

/// <summary>
/// The run's upgrade board: a fixed grid the player fills with shape pieces,
/// one per picked upgrade card. Cells remember which upgrade occupies them so
/// the placement screen can tint them by the upgrade's target.
/// </summary>
class UpgradeBoard
{
    public const int DefaultWidth = 10;
    public const int DefaultHeight = 10;

    private readonly string[,] cells;

    public int Width { get; }
    public int Height { get; }

    public UpgradeBoard(int width = DefaultWidth, int height = DefaultHeight)
    {
        Width = width;
        Height = height;
        cells = new string[width, height];
    }

    /// <summary>Id of the upgrade occupying the cell, or null when it is free.</summary>
    public string GetCell(int x, int y)
    {
        return cells[x, y];
    }

    /// <summary>True when every cell of the shape fits on the board and none is occupied.</summary>
    public bool CanPlace(IReadOnlyList<Point> shapeCells, Point origin)
    {
        foreach (Point cell in shapeCells)
        {
            int x = origin.X + cell.X;
            int y = origin.Y + cell.Y;

            if (x < 0 || y < 0 || x >= Width || y >= Height || cells[x, y] != null)
                return false;
        }

        return true;
    }

    /// <summary>Marks the shape's cells as taken by the upgrade. Call only after <see cref="CanPlace"/> passed.</summary>
    public void Place(IReadOnlyList<Point> shapeCells, Point origin, string upgradeId)
    {
        foreach (Point cell in shapeCells)
            cells[origin.X + cell.X, origin.Y + cell.Y] = upgradeId;
    }

    /// <summary>True when the shape fits anywhere on the board in any rotation.</summary>
    public bool HasAnyPlacement(UpgradeShape shape)
    {
        for (int rotation = 0; rotation < 4; rotation++)
        {
            IReadOnlyList<Point> shapeCells = shape.GetCells(rotation);
            Point size = shape.GetSize(rotation);

            for (int y = 0; y <= Height - size.Y; y++)
                for (int x = 0; x <= Width - size.X; x++)
                    if (CanPlace(shapeCells, new Point(x, y)))
                        return true;
        }

        return false;
    }
}
