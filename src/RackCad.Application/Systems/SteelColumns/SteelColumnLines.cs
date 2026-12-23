using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Geometry;

namespace RackCad.Application.Systems.SteelColumns
{
    /// <summary>I-88: the straight lines a view already has, to draw of another shape only what is not over them.</summary>
    internal sealed class SteelColumnLines
    {
        private const double Hair = 1e-3;

        // The stretches of each line of the paper, by its direction and how far from zero it goes.
        private readonly Dictionary<(long, long), List<(double From, double To)>> _lines = new Dictionary<(long, long), List<(double, double)>>();

        internal SteelColumnLines(IEnumerable<SteelColumnShape> shapes)
        {
            foreach (var shape in shapes.Where(shape => !shape.IsCircle))
                foreach (var (one, other) in EdgesOf(shape)) StretchesOf(one, other, out var at).Add(at);
        }

        /// <summary>What is left of a shape, which is from now on among the ones there are: whole when nothing of it was there.</summary>
        internal IReadOnlyList<SteelColumnShape> Rest(SteelColumnShape shape)
        {
            if (shape.IsCircle) return new[] { shape };
            var left = new List<List<Point2D>>();
            var isWhole = true;
            foreach (var (one, other) in EdgesOf(shape))
            {
                var there = StretchesOf(one, other, out var at);
                var free = Without(at, there);
                isWhole &= free.Count == 1 && Math.Abs(free[0].To - free[0].From - (at.To - at.From)) < Hair;
                there.Add(at);
                Point2D On(double place) => (place - at.From) / (at.To - at.From) is var part && !IsTurned(one, other) ? new Point2D(one.X + (other.X - one.X) * part, one.Y + (other.Y - one.Y) * part)
                    : new Point2D(other.X + (one.X - other.X) * part, other.Y + (one.Y - other.Y) * part);
                foreach (var (from, to) in IsTurned(one, other) ? free.AsEnumerable().Reverse().Select(stretch => (stretch.To, stretch.From)) : free)
                {
                    var (start, end) = (On(from), On(to));
                    if (left.Count > 0 && Math.Abs(left[^1][^1].X - start.X) + Math.Abs(left[^1][^1].Y - start.Y) < Hair) left[^1].Add(end);
                    else left.Add(new List<Point2D> { start, end });
                }
            }

            return isWhole ? new[] { shape } : left.Select(points => shape with { Points = points, IsClosed = false }).ToArray();
        }

        private static IEnumerable<(Point2D One, Point2D Other)> EdgesOf(SteelColumnShape shape) => Enumerable.Range(0, shape.Points.Count - (shape.IsClosed ? 0 : 1))
            .Select(at => (shape.Points[at], shape.Points[(at + 1) % shape.Points.Count])).Where(edge => Math.Abs(edge.Item1.X - edge.Item2.X) + Math.Abs(edge.Item1.Y - edge.Item2.Y) > Hair);

        // A line is said from the left to the right, or up.
        private static bool IsTurned(Point2D one, Point2D other) => Math.Abs(other.X - one.X) > 1e-9 ? other.X < one.X : other.Y < one.Y;

        private List<(double From, double To)> StretchesOf(Point2D one, Point2D other, out (double From, double To) at)
        {
            if (IsTurned(one, other)) (one, other) = (other, one);
            var length = Math.Sqrt((other.X - one.X) * (other.X - one.X) + (other.Y - one.Y) * (other.Y - one.Y));
            var (dx, dy) = ((other.X - one.X) / length, (other.Y - one.Y) / length);
            at = (one.X * dx + one.Y * dy, other.X * dx + other.Y * dy);
            long Key(double value, double by) => (long)Math.Round(Math.Round(value, 8) * by, MidpointRounding.AwayFromZero); // twice, so what is in the middle of two goes always to the same one
            var key = (Key(Math.Atan2(dy, dx), 1e5), Key(one.Y * dx - one.X * dy, 1e3));
            if (!_lines.TryGetValue(key, out var stretches)) _lines[key] = stretches = new List<(double, double)>();
            return stretches;
        }

        private static IReadOnlyList<(double From, double To)> Without((double From, double To) at, IEnumerable<(double From, double To)> there)
        {
            var free = new List<(double From, double To)>();
            var from = at.From;
            foreach (var stretch in there.Where(one => one.To > at.From + Hair && one.From < at.To - Hair).OrderBy(one => one.From))
            {
                if (stretch.From > from + Hair) free.Add((from, stretch.From));
                from = Math.Max(from, stretch.To);
            }

            if (at.To > from + Hair) free.Add((from, at.To));
            return free;
        }
    }
}
