using System;
using System.Collections.Generic;
using SkiaSharp;

namespace Autodraw;

public enum PathStep : byte
{
    /// <summary>Draws a pixel that has not been drawn yet.</summary>
    Draw,

    /// <summary>Moves over an already drawn pixel to reach the next one, with the button held.</summary>
    Retrace,

    /// <summary>Draws a pixel, but the button must be lifted while travelling to it.</summary>
    Jump,

    /// <summary>A single click with the paint bucket.</summary>
    Fill
}

public readonly record struct PathPoint(int X, int Y, PathStep Step);

/// <summary>
///     Turns a processed (black and white) image into mouse strokes. Has no side effects, so it can be tested alone.
/// </summary>
public static class PathPlanner
{
    private const byte Empty = 0, Pending = 1, Queued = 2, Drawn = 3;

    // Up, Right, Down, Left, then the diagonals. Edge-following relies on this order.
    private static readonly int[] Dx = { 0, 1, 0, -1, -1, 1, 1, -1 };
    private static readonly int[] Dy = { -1, 0, 1, 0, -1, -1, 1, 1 };

    /// <param name="edgeFollowing">False: one continuous DFS stroke per shape. True: many short edge-following strokes.</param>
    /// <param name="noRetrace">Lift the button instead of travelling back over drawn pixels.</param>
    /// <param name="cancelled">Checked regularly; planning returns early when it becomes true.</param>
    public static List<List<PathPoint>> Plan(SKBitmap bitmap, bool edgeFollowing, bool noRetrace, Func<bool>? cancelled = null)
    {
        return Plan(PixelMask.FromBlack(bitmap, 1), edgeFollowing, noRetrace, cancelled);
    }

    /// <summary>
    ///     Leaves out points that lie on the straight line between their neighbours, for games that connect the points
    ///     themselves. The line stays closer to the original one than the points are to each other.
    /// </summary>
    /// <param name="grid">Distance of the original points, more than 1 with a thick brush.</param>
    public static List<PathPoint> Thin(List<PathPoint> stroke, int spacing, int grid)
    {
        var result = new List<PathPoint>();
        for (var from = 0; from < stroke.Count;)
        {
            result.Add(stroke[from]);
            var to = from + 1;
            if (to >= stroke.Count) break;
            // The button is pressed or lifted where the kind of step changes, so that point has to stay.
            var step = stroke[to].Step;
            if (step == stroke[from].Step && step is PathStep.Draw or PathStep.Retrace)
                while (to + 1 < stroke.Count && stroke[to + 1].Step == step && IsStraight(stroke, from, to + 1, spacing, grid)) to++;
            from = to;
        }

        return result;
    }

    private static bool IsStraight(List<PathPoint> stroke, int from, int to, int longest, int grid)
    {
        int x = stroke[to].X - stroke[from].X, y = stroke[to].Y - stroke[from].Y;
        var length = Math.Sqrt(x * x + y * y);
        if (length > longest + grid * 0.25 || length < 1) return false;

        var last = 0d;
        for (var i = from + 1; i <= to; i++)
        {
            int dx = stroke[i].X - stroke[from].X, dy = stroke[i].Y - stroke[from].Y;
            var along = (dx * x + dy * y) / length;
            if (along <= last || Math.Abs(dx * y - dy * x) / length > grid * 0.5 + 0.1) return false;
            last = along;
        }

        return true;
    }

    public static List<List<PathPoint>> Plan(PixelMask mask, bool edgeFollowing, bool noRetrace, Func<bool>? cancelled = null)
    {
        var grid = new Grid(mask);
        var strokes = new List<List<PathPoint>>();

        foreach (var shape in FindShapes(grid))
        {
            if (cancelled?.Invoke() == true) break;
            foreach (var cell in shape)
            {
                if (grid.State[cell] != Pending) continue;
                strokes.Add(edgeFollowing
                    ? FollowEdge(grid, cell)
                    : DepthFirst(grid, cell, noRetrace, cancelled));
            }
        }

        return strokes;
    }

    /// <summary>Groups touching black pixels together, largest shape first.</summary>
    private static List<List<int>> FindShapes(Grid grid)
    {
        var visited = new bool[grid.State.Length];
        var shapes = new List<List<int>>();

        for (var start = 0; start < visited.Length; start++)
        {
            if (visited[start] || grid.State[start] != Pending) continue;

            var shape = new List<int> { start };
            visited[start] = true;
            for (var i = 0; i < shape.Count; i++)
                for (var d = 0; d < 8; d++)
                {
                    var next = grid.Neighbour(shape[i], d);
                    if (next < 0 || visited[next] || grid.State[next] != Pending) continue;
                    visited[next] = true;
                    shape.Add(next);
                }

            shapes.Add(shape);
        }

        shapes.Sort((a, b) => b.Count.CompareTo(a.Count));
        return shapes;
    }

    private static List<PathPoint> FollowEdge(Grid grid, int start)
    {
        var path = new List<PathPoint>();
        var current = start;
        var direction = 1;
        grid.Visit(path, current, PathStep.Draw);

        while (true)
        {
            var moved = false;
            for (var i = 0; i < 8; i++)
            {
                // Left, forward, right, backward, then diagonals.
                var d = i switch
                {
                    0 => (direction + 3) % 4,
                    1 => direction,
                    2 => (direction + 1) % 4,
                    3 => (direction + 2) % 4,
                    _ => i
                };
                var next = grid.Neighbour(current, d);
                if (next < 0 || grid.State[next] != Pending) continue;
                current = next;
                direction = d;
                grid.Visit(path, current, PathStep.Draw);
                moved = true;
                break;
            }

            if (!moved) return path;
        }
    }

    private static List<PathPoint> DepthFirst(Grid grid, int start, bool noRetrace, Func<bool>? cancelled)
    {
        var path = new List<PathPoint>();
        var stack = new Stack<int>();
        var previous = -1;

        stack.Push(start);
        grid.State[start] = Queued;

        while (stack.Count > 0)
        {
            if ((path.Count & 1023) == 0 && cancelled?.Invoke() == true) break;

            var current = stack.Pop();
            if (grid.State[current] == Drawn) continue; // Already crossed on the way to another pixel.

            var step = PathStep.Draw;
            if (previous >= 0 && !grid.AreAdjacent(previous, current))
            {
                if (noRetrace)
                    step = PathStep.Jump;
                else
                    foreach (var cell in grid.FindRoute(previous, current))
                        grid.Visit(path, cell, grid.State[cell] == Drawn ? PathStep.Retrace : PathStep.Draw);
            }

            grid.Visit(path, current, step);
            previous = current;

            for (var d = 0; d < 8; d++)
            {
                var next = grid.Neighbour(current, d);
                if (next < 0 || grid.State[next] != Pending) continue;
                grid.State[next] = Queued;
                stack.Push(next);
            }
        }

        return path;
    }

    private sealed class Grid
    {
        private readonly int _width, _height;
        private readonly int[] _cost, _from, _stamp;
        private readonly PriorityQueue<int, long> _open = new();
        private readonly PixelMask _mask;
        private int _search;
        public readonly byte[] State;

        public Grid(PixelMask mask)
        {
            _mask = mask;
            _width = mask.Width;
            _height = mask.Height;
            State = new byte[_width * _height];
            _cost = new int[State.Length];
            _from = new int[State.Length];
            _stamp = new int[State.Length];

            for (var i = 0; i < State.Length; i++)
                if (mask.Cells[i]) State[i] = Pending;
        }

        public void Visit(List<PathPoint> path, int cell, PathStep step)
        {
            State[cell] = Drawn;
            path.Add(_mask.ToPoint(cell, step));
        }

        public int Neighbour(int cell, int direction)
        {
            var x = cell % _width + Dx[direction];
            var y = cell / _width + Dy[direction];
            return x < 0 || y < 0 || x >= _width || y >= _height ? -1 : y * _width + x;
        }

        private int Distance(int a, int b)
        {
            return Math.Max(Math.Abs(a % _width - b % _width), Math.Abs(a / _width - b / _width));
        }

        public bool AreAdjacent(int a, int b)
        {
            return Distance(a, b) <= 1;
        }

        /// <summary>A* over black pixels. Returns the pixels strictly between the two ends.</summary>
        public List<int> FindRoute(int start, int goal)
        {
            _search++;
            _open.Clear();
            _open.Enqueue(start, 0);
            _stamp[start] = _search;
            _cost[start] = 0;

            while (_open.TryDequeue(out var current, out _))
            {
                if (current == goal) break;
                for (var d = 0; d < 8; d++)
                {
                    var next = Neighbour(current, d);
                    if (next < 0 || State[next] == Empty) continue;
                    var cost = _cost[current] + 1;
                    if (_stamp[next] == _search && _cost[next] <= cost) continue;
                    _stamp[next] = _search;
                    _cost[next] = cost;
                    _from[next] = current;
                    // Among equally good routes, continue the one that is already closest to the goal.
                    _open.Enqueue(next, (long)(cost + Distance(next, goal)) * State.Length - cost);
                }
            }

            var route = new List<int>();
            for (var cell = _from[goal]; cell != start; cell = _from[cell]) route.Add(cell);
            route.Reverse();
            return route;
        }
    }
}
