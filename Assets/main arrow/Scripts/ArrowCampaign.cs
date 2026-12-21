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
        int width = 7 + chapter * 2 + index % 3;
        int height = 8 + chapter * 2 + index % 2;
        var random = new LayoutRandom(unchecked(0x7F4A7C15u + (uint)index * 0x9E3779B9u));
        var grid = new ArrowLevel(width, height, Array.Empty<ArrowPath>());
        var outline = new bool[width * height];
        int remaining = 0;
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                if (!InsideOutline(x, y, width, height, index))
                    continue;

                outline[y * width + x] = true;
                remaining++;
            }
        }

        int target = Math.Max(4, (int)Math.Round((6 + index / 5) * (0.42 + 0.58 * remaining / outline.Length)));
        var paths = new List<ArrowPath>(target);
        var unused = (bool[])outline.Clone();
        const int maxLength = 36;
        var candidate = new GridCell[maxLength];
        var best = new GridCell[maxLength];
        var exits = new List<(GridCell Head, GridCell Direction)>(2 * (width + height));

        // Trace from an exposed head into the unused area. Every arrow can exit in the order it was traced.
        while (remaining >= 2)
        {
            exits.Clear();
            foreach (GridCell direction in Directions)
            {
                int lines = direction.X == 0 ? width : height;
                for (int line = 0; line < lines; line++)
                {
                    GridCell head = direction.X == 0
                        ? new GridCell(line, direction.Y > 0 ? height - 1 : 0)
                        : new GridCell(direction.X > 0 ? width - 1 : 0, line);
                    while (grid.Contains(head) && !Free(head))
                        head -= direction;

                    if (Free(head - direction))
                        exits.Add((head, direction));
                }
            }

            if (exits.Count == 0)
                break;

            int average = Math.Clamp(remaining / Math.Max(1, target - paths.Count), 4, maxLength);
            int bestLength = 0;
            int bestScore = int.MinValue;
            for (int attempt = 0; attempt < 64; attempt++)
            {
                var exit = exits[random.Next(exits.Count)];
                candidate[0] = exit.Head;
                candidate[1] = exit.Head - exit.Direction;
                unused[grid.Offset(candidate[0])] = unused[grid.Offset(candidate[1])] = false;

                int limit = Math.Clamp(average + random.Next(9) - 4, 3, maxLength);
                int length = 2;
                while (length < limit)
                {
                    GridCell current = candidate[length - 1];
                    GridCell lastStep = current - candidate[length - 2];
                    GridCell next = current;
                    int bestStepScore = int.MinValue;
                    foreach (GridCell step in Directions)
                    {
                        GridCell option = current + step;
                        if (!Free(option))
                            continue;

                        int score = random.Next(17) + (step.Equals(lastStep) ? 15 : 0) + (3 - NeighborCount(option)) * 6;
                        if (score > bestStepScore)
                        {
                            bestStepScore = score;
                            next = option;
                        }
                    }

                    if (next.Equals(current))
                        break;

                    unused[grid.Offset(next)] = false;
                    candidate[length++] = next;
                }

                int isolated = 0;
                for (int i = 0; i < length; i++)
                {
                    foreach (GridCell step in Directions)
                    {
                        GridCell neighbor = candidate[i] + step;
                        if (Free(neighbor) && NeighborCount(neighbor) == 0)
                            isolated++;
                    }
                }

                for (int i = 0; i < length; i++)
                    unused[grid.Offset(candidate[i])] = true;

                int pathScore = length * 8 - Math.Abs(length - average) * 3 - isolated * 17 + random.Next(18);
                if (pathScore > bestScore)
                {
                    bestScore = pathScore;
                    bestLength = length;
                    Array.Copy(candidate, best, length);
                }
            }

            var cells = new GridCell[bestLength];
            for (int i = 0; i < bestLength; i++)
            {
                cells[i] = best[bestLength - i - 1];
                unused[grid.Offset(cells[i])] = false;
            }

            remaining -= bestLength;
            paths.Add(new ArrowPath(cells, random.Next(4)));
        }

        return new ArrowLevel(width, height, paths.ToArray(), outline);

        bool Free(GridCell cell) => grid.Contains(cell) && unused[grid.Offset(cell)];

        int NeighborCount(GridCell cell)
        {
            int count = 0;
            foreach (GridCell step in Directions)
            {
                if (Free(cell + step))
                    count++;
            }

            return count;
        }
    }

    private static bool InsideOutline(int x, int y, int width, int height, int level)
    {
        double horizontal = 2d * x / (width - 1) - 1d;
        double vertical = 2d * y / (height - 1) - 1d;
        double a = Math.Abs(horizontal);
        double b = Math.Abs(vertical);
        switch (level % 8)
        {
            case 0: return true;
            case 1: return a + b <= 1.63;                                              // Cut corners
            case 2: return a + b * 0.90 <= 1.08;                                       // Diamond
            case 3: return a <= 0.40 + b * 0.60;                                       // Hourglass
            case 4: return a * a + b * b * 0.90 <= 1.05;                               // Oval
            case 5: return a <= Math.Min(1d, 0.14 + (vertical + 1d) * 1.1) && a + b <= 1.76; // Shield
            case 6:                                                                    // Heart
                if (vertical <= 0.18)
                    return a <= 0.12 + 0.80 * (vertical + 1d) / 1.18;

                double lobeX = (a - 0.43) / 0.52;
                double lobeY = (vertical - 0.22) / 0.72;
                return lobeX * lobeX + lobeY * lobeY <= 1d;
            default: return Math.Abs(horizontal - vertical * 0.27) <= 0.70 + (1d - b) * 0.13; // Ribbon
        }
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
    private readonly bool[] outline;

    public ArrowLevel(int width, int height, ArrowPath[] paths, bool[] outline = null)
    {
        Width = width;
        Height = height;
        Paths = paths;
        this.outline = outline;
    }

    public bool Contains(GridCell cell) => cell.X >= 0 && cell.X < Width && cell.Y >= 0 && cell.Y < Height;
    public bool InOutline(int x, int y) => outline == null || outline[y * Width + x];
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
