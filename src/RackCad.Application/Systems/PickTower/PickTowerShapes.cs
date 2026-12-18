using System;
using System.Collections.Generic;

namespace RackCad.Application.Systems.PickTower
{
    /// <summary>
    /// I-79 (Lote 2): the shapes every view of the tower draws with: a line, a box, the head of an arrow and a list of values without repeats.
    /// They were the private helpers of the lateral (Lote 1); the lateral calls them unchanged.
    /// </summary>
    internal static class PickTowerShapes
    {
        /// <summary>The length of the head of an arrow (inches).</summary>
        public const double ArrowHead = 6;

        public static PickTowerCurve Line(PickTowerSchematicRole role, double x0, double y0, double x1, double y1) =>
            new PickTowerCurve(role, new[] { new PickTowerPoint(x0, y0), new PickTowerPoint(x1, y1) }, false);

        public static PickTowerCurve Box(PickTowerSchematicRole role, double x0, double y0, double x1, double y1) =>
            new PickTowerCurve(role, new[] { new PickTowerPoint(x0, y0), new PickTowerPoint(x1, y0), new PickTowerPoint(x1, y1), new PickTowerPoint(x0, y1) }, true);

        /// <summary>An open head of an arrow whose tip is at (x, y) and points along +X (direction 1) or -X (direction -1).</summary>
        public static PickTowerCurve Head(double x, double y, int direction) =>
            new PickTowerCurve(PickTowerSchematicRole.Arrow,
                new[] { new PickTowerPoint(x - direction * ArrowHead, y + ArrowHead / 2), new PickTowerPoint(x, y), new PickTowerPoint(x - direction * ArrowHead, y - ArrowHead / 2) },
                false);

        public static IEnumerable<double> Distinct(IEnumerable<double> values)
        {
            var seen = new List<double>();
            foreach (var value in values)
            {
                var known = false;
                foreach (var other in seen)
                    if (Math.Abs(other - value) < 1e-6) known = true;
                if (known) continue;
                seen.Add(value);
                yield return value;
            }
        }
    }
}
