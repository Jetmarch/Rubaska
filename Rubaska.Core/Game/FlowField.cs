using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace Rubaska.Core;

class FlowField
{
    private const int CardinalCost = 10;
    private const int DiagonalCost = 14;

    private static readonly Point[] CardinalOffsets = { new Point(1, 0), new Point(-1, 0), new Point(0, 1), new Point(0, -1) };
    private static readonly Point[] DiagonalOffsets = { new Point(1, 1), new Point(1, -1), new Point(-1, 1), new Point(-1, -1) };

    private readonly WorldGrid _grid;
    private readonly int[] _integration;
    private readonly Vector2[] _flow;
    private readonly PriorityQueue<int, int> _queue = new PriorityQueue<int, int>();

    private Point _targetCell = new Point(-1, -1);

    public FlowField(WorldGrid grid)
    {
        _grid = grid;
        _integration = new int[grid.Columns * grid.Rows];
        _flow = new Vector2[grid.Columns * grid.Rows];
    }

    public Point TargetCell => _targetCell;

    public Vector2 GetDirection(Vector2 worldPosition)
    {
        return _flow[_grid.CellIndex(_grid.WorldToCell(worldPosition))];
    }

    public Vector2 GetDirection(Point cell)
    {
        return _flow[_grid.CellIndex(cell)];
    }

    public int GetIntegrationCost(Point cell)
    {
        return _integration[_grid.CellIndex(cell)];
    }

    public void Update(Vector2 targetWorldPosition)
    {
        Point targetCell = FindNearestWalkable(_grid.WorldToCell(targetWorldPosition));

        if (targetCell == _targetCell)
            return;

        _targetCell = targetCell;
        Rebuild();
    }

    private Point FindNearestWalkable(Point cell)
    {
        if (_grid.IsWalkable(cell))
            return cell;

        for (int radius = 1; radius <= 3; radius++)
        {
            for (int y = cell.Y - radius; y <= cell.Y + radius; y++)
            {
                for (int x = cell.X - radius; x <= cell.X + radius; x++)
                {
                    if (Math.Abs(x - cell.X) != radius && Math.Abs(y - cell.Y) != radius)
                        continue;

                    Point candidate = new Point(x, y);
                    if (_grid.IsWalkable(candidate))
                        return candidate;
                }
            }
        }

        return cell;
    }

    public void Rebuild()
    {
        Array.Fill(_integration, int.MaxValue);
        Array.Fill(_flow, Vector2.Zero);

        if (!_grid.IsWalkable(_targetCell))
            return;

        int targetIndex = _grid.CellIndex(_targetCell);
        _integration[targetIndex] = 0;
        _queue.Clear();
        _queue.Enqueue(targetIndex, 0);

        while (_queue.TryDequeue(out int index, out int cost))
        {
            if (cost > _integration[index])
                continue;

            Expand(new Point(index % _grid.Columns, index / _grid.Columns), cost);
        }

        BuildFlowVectors();
    }

    private void Expand(Point cell, int cost)
    {
        foreach (Point offset in CardinalOffsets)
            TryRelax(cell, offset, cost + CardinalCost);

        foreach (Point offset in DiagonalOffsets)
        {
            if (CanMoveDiagonally(cell, offset))
                TryRelax(cell, offset, cost + DiagonalCost);
        }
    }

    private void TryRelax(Point cell, Point offset, int cost)
    {
        Point neighbor = cell + offset;

        if (!_grid.IsWalkable(neighbor))
            return;

        int neighborIndex = _grid.CellIndex(neighbor);

        if (cost < _integration[neighborIndex])
        {
            _integration[neighborIndex] = cost;
            _queue.Enqueue(neighborIndex, cost);
        }
    }

    private bool CanMoveDiagonally(Point cell, Point offset)
    {
        return _grid.IsWalkable(new Point(cell.X + offset.X, cell.Y))
            && _grid.IsWalkable(new Point(cell.X, cell.Y + offset.Y));
    }

    private void BuildFlowVectors()
    {
        for (int y = 0; y < _grid.Rows; y++)
        {
            for (int x = 0; x < _grid.Columns; x++)
            {
                Point cell = new Point(x, y);
                int index = _grid.CellIndex(cell);

                if (_integration[index] == int.MaxValue)
                    continue;

                Point bestOffset = Point.Zero;
                int bestCost = _integration[index];

                foreach (Point offset in CardinalOffsets)
                    ConsiderNeighbor(cell, offset, ref bestCost, ref bestOffset);

                foreach (Point offset in DiagonalOffsets)
                {
                    if (CanMoveDiagonally(cell, offset))
                        ConsiderNeighbor(cell, offset, ref bestCost, ref bestOffset);
                }

                if (bestOffset != Point.Zero)
                    _flow[index] = Vector2.Normalize(new Vector2(bestOffset.X, bestOffset.Y));
            }
        }
    }

    private void ConsiderNeighbor(Point cell, Point offset, ref int bestCost, ref Point bestOffset)
    {
        Point neighbor = cell + offset;

        if (!_grid.IsWalkable(neighbor))
            return;

        int neighborCost = _integration[_grid.CellIndex(neighbor)];

        if (neighborCost < bestCost)
        {
            bestCost = neighborCost;
            bestOffset = offset;
        }
    }
}
