using System;
using System.Collections.Generic;

internal static class ArrowCampaign
{
    public const int LevelCount = 200;
    public const int ChapterSize = 20;

    private static readonly string[] Chapters =
    {
        "First Flight", "Crosswinds", "Switchbacks", "Through the Gap", "Interlock",
        "Tangled Trails", "Close Quarters", "High Pressure", "The Gauntlet", "Final Approach"
    };

    private static readonly GridCell[] Directions =
    {
        new GridCell(0, 1), new GridCell(1, 0), new GridCell(0, -1), new GridCell(-1, 0)
    };

    public static string ChapterName(int index) => Chapters[index / ChapterSize];

    public static ArrowLevel CreatePreview()
    {
        return new ArrowLevel(13, 7, new[]
        {
            Path(0, 0, 4, 0, 5, 0, 6, 1, 6, 2, 6, 3, 6, 4, 6),
            Path(1, 1, 1, 1, 2, 1, 3, 2, 3, 3, 3, 3, 4, 3, 5),
            Path(2, 0, 0, 1, 0, 2, 0, 3, 0, 4, 0, 4, 1, 4, 2, 5, 2, 6, 2),
            Path(3, 6, 6, 6, 5, 5, 5, 5, 4, 5, 3),
            Path(0, 7, 6, 8, 6, 9, 6, 9, 5, 9, 4, 9, 3, 10, 3, 11, 3, 12, 3),
            Path(1, 12, 6, 11, 6, 11, 5, 11, 4),
            Path(2, 8, 4, 7, 4, 7, 3, 7, 2, 7, 1, 8, 1, 9, 1, 10, 1),
            Path(3, 12, 2, 12, 1, 12, 0, 11, 0, 10, 0, 9, 0, 8, 0, 7, 0, 6, 0, 5, 0)
        });
    }

    public static ArrowLevel Create(int index)
    {
        if (index < 0 || index >= LevelCount)
            throw new ArgumentOutOfRangeException(nameof(index));

        if (index == 0)
        {
            return new ArrowLevel(6, 6, new[]
            {
                Path(0, 0, 1, 1, 1, 1, 2, 1, 3),
                Path(1, 2, 4, 3, 4, 4, 4, 5, 4),
                Path(2, 3, 3, 4, 3, 4, 2, 4, 1)
            });
        }

        if (index == 1)
        {
            return new ArrowLevel(7, 6, new[]
            {
                Path(0, 0, 2, 1, 2, 2, 2, 3, 2),
                Path(1, 4, 1, 4, 2, 4, 3, 4, 4),
                Path(2, 6, 3, 6, 4, 5, 4),
                Path(3, 1, 3, 1, 4, 2, 4, 2, 5)
            });
        }

        int chapter = index / ChapterSize;
        int width = 7 + chapter + (index % 4 == 0 ? 1 : 0);
        int height = 8 + chapter + index % 3;
        int target = 5 + index / 5;
        var random = new LayoutRandom(unchecked(0x7F4A7C15u + (uint)index * 0x9E3779B9u));
        var paths = new List<ArrowPath>(target);
        var grid = new ArrowLevel(width, height, Array.Empty<ArrowPath>());
        int[] occupied = grid.CreateOccupancy();
        var candidate = new GridCell[8];
        var best = new GridCell[8];
        var exitPressure = new int[occupied.Length];

        // Each inserted path can exit past the earlier paths. Reversing insertion order solves the board.
        while (paths.Count < target)
        {
            Array.Clear(exitPressure, 0, exitPressure.Length);
            foreach (ArrowPath path in paths)
            {
                if (grid.FindBlocker(path, occupied, out _) >= 0)
                    continue;

                for (GridCell cell = path.Head + path.Direction; grid.Contains(cell); cell += path.Direction)
                    exitPressure[grid.Offset(cell)]++;
            }

            int bestLength = 0;
            int bestScore = int.MinValue;
            for (int attempt = 0; attempt < 80; attempt++)
            {
                GridCell head = new GridCell(random.Next(width), random.Next(height));
                GridCell heading = Directions[random.Next(4)];
                GridCell neck = head - heading;
                if (!Free(head) || !Free(neck) || !ExitOpen(head, heading))
                    continue;

                candidate[0] = head;
                candidate[1] = neck;
                int length = 2;
                int desiredLength = 3 + random.Next(2 + chapter / 2);
                int bends = 0;
                while (length < desiredLength)
                {
                    GridCell previous = candidate[length - 1];
                    GridCell lastStep = previous - candidate[length - 2];
                    int firstDirection = random.Next(4);
                    GridCell next = previous;
                    for (int offset = 0; offset < 4; offset++)
                    {
                        GridCell option = previous + Directions[(firstDirection + offset) % 4];
                        if (!Free(option) || OnExitRay(option, head, heading) ||
                            Array.IndexOf(candidate, option, 0, length) >= 0)
                            continue;

                        next = option;
                        break;
                    }

                    if (next.Equals(previous))
                        break;

                    if (!(next - previous).Equals(lastStep))
                        bends++;

                    candidate[length++] = next;
                }

                int pressure = 0;
                for (int cell = 0; cell < length; cell++)
                    pressure += exitPressure[grid.Offset(candidate[cell])];

                int score = random.Next(24) + length * 4 + bends * 3 + Math.Min(pressure, 4) * (4 + chapter);
                if (score <= bestScore)
                    continue;

                bestScore = score;
                bestLength = length;
                Array.Copy(candidate, best, length);
            }

            if (bestLength == 0)
            {
                // Scan every slot when the remaining open space is too sparse for random sampling.
                for (int cell = 0; cell < occupied.Length && bestLength == 0; cell++)
                {
                    GridCell head = new GridCell(cell % width, cell / width);
                    foreach (GridCell heading in Directions)
                    {
                        GridCell neck = head - heading;
                        if (!Free(head) || !Free(neck) || !ExitOpen(head, heading))
                            continue;

                        best[0] = head;
                        best[1] = neck;
                        bestLength = 2;
                        break;
                    }
                }
            }

            if (bestLength == 0)
                break;

            var cells = new GridCell[bestLength];
            for (int i = 0; i < bestLength; i++)
            {
                cells[i] = best[bestLength - i - 1];
                occupied[grid.Offset(cells[i])] = paths.Count;
            }

            paths.Add(new ArrowPath(cells, random.Next(4)));
        }

        return new ArrowLevel(width, height, paths.ToArray());

        bool Free(GridCell cell) => grid.Contains(cell) && occupied[grid.Offset(cell)] < 0;

        bool ExitOpen(GridCell head, GridCell heading)
        {
            for (GridCell cell = head + heading; grid.Contains(cell); cell += heading)
            {
                if (occupied[grid.Offset(cell)] >= 0)
                    return false;
            }

            return true;
        }
    }

    private static bool OnExitRay(GridCell cell, GridCell head, GridCell heading)
    {
        GridCell offset = cell - head;
        return offset.X * heading.Y == offset.Y * heading.X && offset.X * heading.X + offset.Y * heading.Y > 0;
    }

    private static ArrowPath Path(int color, params int[] coordinates)
    {
        var cells = new GridCell[coordinates.Length / 2];
        for (int i = 0; i < cells.Length; i++)
            cells[i] = new GridCell(coordinates[i * 2], coordinates[i * 2 + 1]);

        return new ArrowPath(cells, color);
    }

    private struct LayoutRandom
    {
        private uint state;

        public LayoutRandom(uint seed) => state = seed;

        public int Next(int range)
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            return (int)(state % (uint)range);
        }
    }
}

internal readonly struct GridCell : IEquatable<GridCell>
{
    public readonly int X;
    public readonly int Y;

    public GridCell(int x, int y)
    {
        X = x;
        Y = y;
    }

    public bool Equals(GridCell other) => X == other.X && Y == other.Y;
    public override bool Equals(object obj) => obj is GridCell other && Equals(other);
    public override int GetHashCode() => (X * 397) ^ Y;
    public static GridCell operator +(GridCell a, GridCell b) => new GridCell(a.X + b.X, a.Y + b.Y);
    public static GridCell operator -(GridCell a, GridCell b) => new GridCell(a.X - b.X, a.Y - b.Y);
}

internal sealed class ArrowPath
{
    public readonly GridCell[] Cells;
    public readonly int ColorIndex;
    public GridCell Head => Cells[Cells.Length - 1];
    public GridCell Direction => Head - Cells[Cells.Length - 2];

    public ArrowPath(GridCell[] cells, int colorIndex)
    {
        Cells = cells;
        ColorIndex = colorIndex;
    }
}

internal sealed class ArrowLevel
{
    public readonly int Width;
    public readonly int Height;
    public readonly ArrowPath[] Paths;

    public ArrowLevel(int width, int height, ArrowPath[] paths)
    {
        Width = width;
        Height = height;
        Paths = paths;
    }

    public bool Contains(GridCell cell) => cell.X >= 0 && cell.X < Width && cell.Y >= 0 && cell.Y < Height;
    public int Offset(GridCell cell) => cell.Y * Width + cell.X;

    public int[] CreateOccupancy()
    {
        var occupied = new int[Width * Height];
        Array.Fill(occupied, -1);
        for (int i = 0; i < Paths.Length; i++)
        {
            foreach (GridCell cell in Paths[i].Cells)
                occupied[Offset(cell)] = i;
        }

        return occupied;
    }

    public int FindBlocker(ArrowPath path, int[] occupied, out int steps)
    {
        GridCell direction = path.Direction;
        GridCell cell = path.Head + direction;
        steps = 1;
        while (Contains(cell))
        {
            int blocker = occupied[Offset(cell)];
            if (blocker >= 0)
                return blocker;

            cell += direction;
            steps++;
        }

        return -1;
    }

    public void Release(int index, int[] occupied)
    {
        foreach (GridCell cell in Paths[index].Cells)
            occupied[Offset(cell)] = -1;
    }
}
