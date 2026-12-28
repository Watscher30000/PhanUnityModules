using System;
using System.Collections;
using System.Collections.Generic;

namespace Phan.PhanTileMaps.Net
{
    public static class PhanTileSearch
    {
        public const float DIAGONAL_COST = 1.4142135f;

        #region Path

        public static List<(int x, int y)> FindPath(PhanTileLevel level, (int x, int y) start, (int x, int y) target,
            Func<(int x, int y), (int x, int y), float> cost = null, bool diagonal = false, float max_cost = float.PositiveInfinity)
        {
            cost ??= ((from, to) => GetStepCost(level, from, to));

            PhanTileShape shape = level.Grid.Shape;
            int count = PhanTileMath.GetNeighbourCount(shape, diagonal);
            Dictionary<(int x, int y), PathStep> steps = new() { [start] = new() { From = start } };
            List<(float rank, (int x, int y) cell)> queue = new() { (0, start) };

            while (queue.Count > 0)
            {
                (int x, int y) cell = Dequeue(queue);
                PathStep step = steps[cell];

                if (cell == target) return CreatePath(steps, start, target);
                if (step.IsDone) continue;

                step.IsDone = true;
                steps[cell] = step;

                for (int i = 0; i < count; i++)
                {
                    (int x, int y) next = PhanTileMath.GetNeighbour(shape, cell, i);

                    if (!level.Contains(next.x, next.y)) continue;

                    bool is_known = steps.TryGetValue(next, out PathStep known);

                    if (is_known && known.IsDone) continue;

                    float next_cost = cost(cell, next);

                    if (next_cost < 0) continue;
                    if (i >= 4 && shape == PhanTileShape.SQUARE && IsCorner(cost, cell, next)) continue;

                    next_cost += step.Cost;

                    if (next_cost > max_cost || (is_known && next_cost >= known.Cost)) continue;

                    steps[next] = new() { From = cell, Cost = next_cost };

                    Enqueue(queue, next_cost + PhanTileMath.GetDistance(shape, next, target, diagonal), next);
                }
            }

            return null;
        }

        private static float GetStepCost(PhanTileLevel level, (int x, int y) from, (int x, int y) to)
        {
            float cost = level.GetStepCost(to.x, to.y);
            bool is_diagonal = (level.Grid.Shape == PhanTileShape.SQUARE && from.x != to.x && from.y != to.y);

            return (is_diagonal ? cost * DIAGONAL_COST : cost);
        }

        private static bool IsCorner(Func<(int x, int y), (int x, int y), float> cost, (int x, int y) from, (int x, int y) to)
            => (cost(from, (to.x, from.y)) < 0 || cost(from, (from.x, to.y)) < 0);

        private static List<(int x, int y)> CreatePath(Dictionary<(int x, int y), PathStep> steps, (int x, int y) start, (int x, int y) target)
        {
            List<(int x, int y)> path = new();

            for (var cell = target; cell != start; cell = steps[cell].From) path.Add(cell);

            path.Reverse();

            return path;
        }

        private struct PathStep
        {
            public (int x, int y) From;
            public float Cost;
            public bool IsDone;
        }

        #endregion

        #region Queue

        private static void Enqueue(List<(float rank, (int x, int y) cell)> queue, float rank, (int x, int y) cell)
        {
            int index = queue.Count;

            queue.Add((rank, cell));

            while (index > 0)
            {
                int parent = (index - 1) / 2;

                if (queue[parent].rank <= rank) break;

                queue[index] = queue[parent];
                index = parent;
            }

            queue[index] = (rank, cell);
        }

        private static (int x, int y) Dequeue(List<(float rank, (int x, int y) cell)> queue)
        {
            (int x, int y) first = queue[0].cell;
            var last = queue[queue.Count - 1];
            int index = 0;

            queue.RemoveAt(queue.Count - 1);

            if (queue.Count == 0) return first;

            while (true)
            {
                int child = index * 2 + 1;

                if (child >= queue.Count) break;
                if (child + 1 < queue.Count && queue[child + 1].rank < queue[child].rank) child++;
                if (queue[child].rank >= last.rank) break;

                queue[index] = queue[child];
                index = child;
            }

            queue[index] = last;

            return first;
        }

        #endregion

        #region Connected

        public static List<(int x, int y)> GetConnected(PhanTileLevel level, (int x, int y) start, Func<int, int, bool> blocks, bool with_border = true)
        {
            PhanTileShape shape = level.Grid.Shape;
            int step_count = PhanTileMath.GetNeighbourCount(shape);
            int count = PhanTileMath.GetNeighbourCount(shape, true);
            List<(int x, int y)> cells = new();
            List<(int x, int y)> border = new();
            BitArray known = new(level.SizeX * level.SizeY);

            known[start.y * level.SizeX + start.x] = true;

            if (blocks(start.x, start.y)) border.Add(start);
            else cells.Add(start);

            for (int i = 0; i < cells.Count; i++)
            {
                for (int j = 0; j < count; j++)
                {
                    (int x, int y) next = PhanTileMath.GetNeighbour(shape, cells[i], j);

                    if (!level.Contains(next.x, next.y)) continue;

                    int index = next.y * level.SizeX + next.x;

                    if (known[index]) continue;

                    if (blocks(next.x, next.y)) border.Add(next);
                    else if (j < step_count) cells.Add(next);
                    else continue;

                    known[index] = true;
                }
            }

            if (with_border) cells.AddRange(border);

            return cells;
        }

        #endregion

        #region Visible

        public static List<(int x, int y)> GetVisible(PhanTileLevel level, (int x, int y) start, int range, Func<int, int, bool> blocks)
        {
            List<(int x, int y)> cells = new();
            List<(int x, int y)> hidden_walls = new();
            VisibleArea area = new(level, start, range, blocks);

            for (int y = Math.Max(0, start.y - range); y <= Math.Min(level.SizeY - 1, start.y + range); y++)
            {
                for (int x = Math.Max(0, start.x - range); x <= Math.Min(level.SizeX - 1, start.x + range); x++)
                {
                    if (!area.IsInRange((x, y))) continue;

                    if (area.IsClear((x, y), 1) || area.IsClear((x, y), -1))
                    {
                        area.SetVisible((x, y));
                        cells.Add((x, y));
                    }
                    else if (area.IsBlocked((x, y))) hidden_walls.Add((x, y));
                }
            }

            foreach (var cell in hidden_walls) if (area.IsNextToVisible(cell)) cells.Add(cell);

            return cells;
        }

        private readonly struct VisibleArea
        {
            private const byte KNOWN = 0b0000_0001;
            private const byte BLOCKED = 0b0000_0010;
            private const byte VISIBLE = 0b0000_0100;

            private readonly PhanTileLevel Level;
            private readonly PhanTileShape Shape;
            private readonly (int x, int y) Start;
            private readonly int Range;
            private readonly int Size;
            private readonly Func<int, int, bool> Blocks;
            private readonly byte[] States;

            public VisibleArea(PhanTileLevel level, (int x, int y) start, int range, Func<int, int, bool> blocks)
            {
                this.Level = level;
                this.Shape = level.Grid.Shape;
                this.Start = start;
                this.Range = range;
                this.Size = range * 2 + 1;
                this.Blocks = blocks;
                this.States = new byte[this.Size * this.Size];
            }

            public bool IsInRange((int x, int y) cell)
            {
                if (this.Shape != PhanTileShape.SQUARE) return (PhanTileMath.GetDistance(this.Shape, this.Start, cell) <= this.Range);

                int x = cell.x - this.Start.x;
                int y = cell.y - this.Start.y;

                return (x * x + y * y <= this.Range * this.Range + this.Range);
            }

            public bool IsClear((int x, int y) cell, int side)
            {
                int count = PhanTileMath.GetDistance(this.Shape, this.Start, cell, true);

                for (int i = 1; i < count; i++)
                    if (this.IsBlocked(PhanTileMath.GetLineCell(this.Shape, this.Start, cell, i, count, side))) return false;

                return true;
            }

            public bool IsBlocked((int x, int y) cell)
            {
                if (!this.Level.Contains(cell.x, cell.y)) return true;

                int index = this.GetIndex(cell);

                if (this.States[index] == 0) this.States[index] = (this.Blocks(cell.x, cell.y) ? (byte)(KNOWN | BLOCKED) : KNOWN);

                return ((this.States[index] & BLOCKED) != 0);
            }

            public void SetVisible((int x, int y) cell)
            {
                if (!this.IsBlocked(cell)) this.States[this.GetIndex(cell)] |= VISIBLE;
            }

            public bool IsNextToVisible((int x, int y) cell)
            {
                int count = PhanTileMath.GetNeighbourCount(this.Shape, true);

                for (int i = 0; i < count; i++)
                {
                    (int x, int y) next = PhanTileMath.GetNeighbour(this.Shape, cell, i);

                    if (Math.Abs(next.x - this.Start.x) > this.Range || Math.Abs(next.y - this.Start.y) > this.Range) continue;
                    if ((this.States[this.GetIndex(next)] & VISIBLE) != 0) return true;
                }

                return false;
            }

            private int GetIndex((int x, int y) cell) => ((cell.y - this.Start.y + this.Range) * this.Size + (cell.x - this.Start.x + this.Range));
        }

        #endregion
    }
}
