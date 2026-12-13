using System;

namespace PSW.Domain
{
    public static class CellIntersection
    {
        /// <summary>Tests the closed center-to-center segment against the entire closed cell.</summary>
        public static bool Touches(int from, int to, int cell)
        {
            if (!Board.Contains(from) || !Board.Contains(to) || !Board.Contains(cell))
            {
                throw new ArgumentOutOfRangeException(nameof(cell), "Expected three cells on the board.");
            }

            // Doubled coordinates keep both centers and corners integral.
            int ax = 2 * (from % Board.Width) + 1;
            int ay = 2 * (from / Board.Width) + 1;
            int bx = 2 * (to % Board.Width) + 1;
            int by = 2 * (to / Board.Width) + 1;
            int x = 2 * (cell % Board.Width);
            int y = 2 * (cell / Board.Width);
            if (x > Math.Max(ax, bx) || x + 2 < Math.Min(ax, bx)
                || y > Math.Max(ay, by) || y + 2 < Math.Min(ay, by))
            {
                return false;
            }

            // With X and Y overlap established, only the segment normal can separate the two shapes.
            // Projecting all four corners includes tangencies (zero cross product).
            int dx = bx - ax;
            int dy = by - ay;
            int bottomLeft = dx * (y - ay) - dy * (x - ax);
            int bottomRight = bottomLeft - 2 * dy;
            int topLeft = bottomLeft + 2 * dx;
            int topRight = topLeft - 2 * dy;
            bool positive = bottomLeft > 0 && bottomRight > 0 && topLeft > 0 && topRight > 0;
            bool negative = bottomLeft < 0 && bottomRight < 0 && topLeft < 0 && topRight < 0;
            return !positive && !negative;
        }
    }
}
