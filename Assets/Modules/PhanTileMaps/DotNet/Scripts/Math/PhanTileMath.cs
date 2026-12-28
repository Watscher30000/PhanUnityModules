using System;
using System.Collections.Generic;

namespace Phan.PhanTileMaps.Net
{
    public static class PhanTileMath
    {
        private const double LINE_NUDGE = 0.000001;

        private static readonly (int x, int y)[] SQUARE_STEPS = { (0, 1), (1, 0), (0, -1), (-1, 0), (1, 1), (1, -1), (-1, -1), (-1, 1) };
        private static readonly (int x, int y)[] POINTED_EVEN_STEPS = { (0, 1), (1, 0), (0, -1), (-1, -1), (-1, 0), (-1, 1) };
        private static readonly (int x, int y)[] POINTED_ODD_STEPS = { (1, 1), (1, 0), (1, -1), (0, -1), (-1, 0), (0, 1) };
        private static readonly (int x, int y)[] FLAT_EVEN_STEPS = { (0, 1), (1, 0), (1, -1), (0, -1), (-1, -1), (-1, 0) };
        private static readonly (int x, int y)[] FLAT_ODD_STEPS = { (0, 1), (1, 1), (1, 0), (0, -1), (-1, 0), (-1, 1) };

        #region Neighbours

        public static int GetNeighbourCount(PhanTileShape shape, bool diagonal = false)
        {
            if (shape != PhanTileShape.SQUARE) return 6;

            return (diagonal ? 8 : 4);
        }

        public static (int x, int y) GetNeighbour(PhanTileShape shape, (int x, int y) cell, int direction)
        {
            (int x, int y) = GetSteps(shape, cell)[direction];

            return (cell.x + x, cell.y + y);
        }

        private static (int x, int y)[] GetSteps(PhanTileShape shape, (int x, int y) cell) => shape switch
        {
            PhanTileShape.HEXAGON_POINTED => ((cell.y & 1) == 0 ? POINTED_EVEN_STEPS : POINTED_ODD_STEPS),
            PhanTileShape.HEXAGON_FLAT => ((cell.x & 1) == 0 ? FLAT_EVEN_STEPS : FLAT_ODD_STEPS),
            _ => SQUARE_STEPS
        };

        #endregion

        #region Distance

        public static int GetDistance(PhanTileShape shape, (int x, int y) a, (int x, int y) b, bool diagonal = false)
        {
            if (shape == PhanTileShape.SQUARE)
            {
                int x = Math.Abs(a.x - b.x);
                int y = Math.Abs(a.y - b.y);

                return (diagonal ? Math.Max(x, y) : x + y);
            }

            (int a_q, int a_r) = ToAxial(shape, a);
            (int b_q, int b_r) = ToAxial(shape, b);
            int q = a_q - b_q;
            int r = a_r - b_r;

            return (Math.Abs(q) + Math.Abs(r) + Math.Abs(q + r)) / 2;
        }

        public static List<(int x, int y)> GetRange(PhanTileShape shape, (int x, int y) center, int range, bool diagonal = false)
        {
            List<(int x, int y)> cells = new();

            for (int y = center.y - range; y <= center.y + range; y++)
                for (int x = center.x - range; x <= center.x + range; x++)
                    if (GetDistance(shape, center, (x, y), diagonal) <= range) cells.Add((x, y));

            return cells;
        }

        #endregion

        #region Line

        public static List<(int x, int y)> GetLine(PhanTileShape shape, (int x, int y) from, (int x, int y) to)
        {
            List<(int x, int y)> cells = new();
            int count = GetDistance(shape, from, to, true);

            for (int i = 0; i <= count; i++) cells.Add(GetLineCell(shape, from, to, i, count));

            return cells;
        }

        internal static (int x, int y) GetLineCell(PhanTileShape shape, (int x, int y) from, (int x, int y) to, int step, int count, int side = 1)
        {
            double part = (count == 0 ? 0 : (double)step / count);
            double nudge = LINE_NUDGE * side;

            if (shape == PhanTileShape.SQUARE)
                return (Round(from.x + (to.x - from.x) * part + nudge), Round(from.y + (to.y - from.y) * part + nudge));

            (int from_q, int from_r) = ToAxial(shape, from);
            (int to_q, int to_r) = ToAxial(shape, to);

            return RoundAxial(shape, from_q + (to_q - from_q) * part + nudge, from_r + (to_r - from_r) * part + nudge * 2);
        }

        #endregion

        #region Helper

        private static int Round(double value) => (int)Math.Floor(value + 0.5);

        private static (int q, int r) ToAxial(PhanTileShape shape, (int x, int y) cell)
        {
            if (shape == PhanTileShape.HEXAGON_FLAT) return (cell.y - (cell.x >> 1), cell.x);

            return (cell.x - (cell.y >> 1), cell.y);
        }

        private static (int x, int y) RoundAxial(PhanTileShape shape, double q, double r)
        {
            double s = -q - r;
            int cell_q = Round(q);
            int cell_r = Round(r);
            int cell_s = Round(s);
            double error_q = Math.Abs(cell_q - q);
            double error_r = Math.Abs(cell_r - r);
            double error_s = Math.Abs(cell_s - s);

            if (error_q > error_r && error_q > error_s) cell_q = -cell_r - cell_s;
            else if (error_r > error_s) cell_r = -cell_q - cell_s;

            if (shape == PhanTileShape.HEXAGON_FLAT) return (cell_r, cell_q + (cell_r >> 1));

            return (cell_q + (cell_r >> 1), cell_r);
        }

        #endregion
    }
}
