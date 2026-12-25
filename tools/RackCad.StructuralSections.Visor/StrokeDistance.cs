using System;
using System.Collections.Generic;
using System.Linq;

namespace RackCad.StructuralSections.Visor
{
    /// <summary>
    /// The figure that is shown next to the verdict: the largest distance from a point of one drawing to the nearest stroke of the other,
    /// along the strokes and in both directions, with an error of at most 0.00001 in.
    /// </summary>
    public static class StrokeDistance
    {
        /// <summary>The error left by drawing an arc of the table with straight pieces.</summary>
        private const double ArcError = 2e-6;

        /// <summary>The error left by the search. Together with <see cref="ArcError"/> it stays under 0.00001.</summary>
        private const double SearchError = 5e-6;

        /// <summary>Null when one of the two has nothing to measure from.</summary>
        public static double? Between(IReadOnlyList<ReferenceStroke> table, IReadOnlyList<DrawnStroke> engine)
        {
            var a = table.SelectMany(stroke => stroke.Sides).SelectMany(PiecesOf).ToArray();
            var b = engine.SelectMany(stroke => stroke.Segments()).Select(segment => new Piece(segment.From, segment.To)).ToArray();

            return a.Length == 0 || b.Length == 0 ? (double?)null : Math.Max(Furthest(a, new PieceTree(b)), Furthest(b, new PieceTree(a)));
        }

        private static IEnumerable<Piece> PiecesOf(ReferenceSide side)
        {
            if (side.Arc == null)
            {
                yield return new Piece(side.From, side.To);
                yield break;
            }

            var sweep = Math.Abs(side.Arc.Sweep);
            var steps = Math.Max(1, (int)Math.Ceiling(sweep / (2.0 * Math.Acos(1.0 - Math.Min(1.0, ArcError / side.Arc.Radius)))));
            var previous = side.From;

            for (var i = 1; i <= steps; i++)
            {
                var next = i == steps ? side.To : side.Arc.At(sweep * i / steps);
                yield return new Piece(previous, next);
                previous = next;
            }
        }

        /// <summary>
        /// The largest distance from <paramref name="from"/> to <paramref name="to"/>. It halves each piece until its best possible value
        /// cannot beat what was already found.
        /// </summary>
        private static double Furthest(IEnumerable<Piece> from, PieceTree to)
        {
            var best = 0.0;
            var pending = new Stack<(Piece Piece, double Start, double End)>();

            foreach (var piece in from)
            {
                to.Nearest(piece.From, out var start);
                to.Nearest(piece.To, out var end);
                best = Math.Max(best, Math.Max(start, end));
                pending.Push((piece, start, end));
            }

            while (pending.Count > 0)
            {
                var (piece, start, end) = pending.Pop();

                // No point is further than this: the distance cannot change faster than one moves along the piece.
                if ((start + end + piece.Length) / 2.0 <= best + SearchError)
                {
                    continue;
                }

                var middle = new DrawingPoint((piece.From.H + piece.To.H) / 2.0, (piece.From.V + piece.To.V) / 2.0);
                var other = to.Nearest(middle, out var distance);
                best = Math.Max(best, distance);

                // Nor further than this: the distance to ONE straight piece is largest at one of the two ends.
                if (Math.Max(other.DistanceTo(piece.From), other.DistanceTo(piece.To)) <= best + SearchError)
                {
                    continue;
                }

                pending.Push((new Piece(piece.From, middle), start, distance));
                pending.Push((new Piece(middle, piece.To), distance, end));
            }

            return best;
        }

        private readonly struct Piece
        {
            public Piece(DrawingPoint from, DrawingPoint to)
            {
                From = from;
                To = to;
            }

            public DrawingPoint From { get; }

            public DrawingPoint To { get; }

            public double Length => Math.Sqrt(((To.H - From.H) * (To.H - From.H)) + ((To.V - From.V) * (To.V - From.V)));

            public double DistanceTo(DrawingPoint point)
            {
                var dh = To.H - From.H;
                var dv = To.V - From.V;
                var squared = (dh * dh) + (dv * dv);
                var along = squared <= 0.0 ? 0.0 : (((point.H - From.H) * dh) + ((point.V - From.V) * dv)) / squared;
                along = Math.Max(0.0, Math.Min(1.0, along));

                var h = point.H - (From.H + (along * dh));
                var v = point.V - (From.V + (along * dv));
                return Math.Sqrt((h * h) + (v * v));
            }
        }

        /// <summary>
        /// Finds the nearest piece without looking at all of them: each node knows the box that holds its pieces, and a box further than
        /// what was already found is skipped whole. It changes how long the search takes, never what it finds.
        /// </summary>
        private sealed class PieceTree
        {
            private readonly Piece[] _pieces;
            private readonly (double MinH, double MinV, double MaxH, double MaxV)[] _boxes;

            public PieceTree(Piece[] pieces)
            {
                _pieces = pieces;
                _boxes = new (double, double, double, double)[4 * pieces.Length];
                Build(1, 0, pieces.Length);
            }

            public Piece Nearest(DrawingPoint point, out double distance)
            {
                var nearest = 0;
                distance = double.PositiveInfinity;
                Visit(1, 0, _pieces.Length, point, ref nearest, ref distance);
                return _pieces[nearest];
            }

            private void Build(int node, int first, int end)
            {
                if (end - first == 1)
                {
                    var piece = _pieces[first];
                    _boxes[node] = (
                        Math.Min(piece.From.H, piece.To.H), Math.Min(piece.From.V, piece.To.V),
                        Math.Max(piece.From.H, piece.To.H), Math.Max(piece.From.V, piece.To.V));
                    return;
                }

                var middle = (first + end) / 2;
                Build(2 * node, first, middle);
                Build((2 * node) + 1, middle, end);

                var a = _boxes[2 * node];
                var b = _boxes[(2 * node) + 1];
                _boxes[node] = (Math.Min(a.MinH, b.MinH), Math.Min(a.MinV, b.MinV), Math.Max(a.MaxH, b.MaxH), Math.Max(a.MaxV, b.MaxV));
            }

            private void Visit(int node, int first, int end, DrawingPoint point, ref int nearest, ref double distance)
            {
                if (end - first == 1)
                {
                    var here = _pieces[first].DistanceTo(point);

                    if (here < distance)
                    {
                        distance = here;
                        nearest = first;
                    }

                    return;
                }

                var middle = (first + end) / 2;
                var left = DistanceToBox(2 * node, point);
                var right = DistanceToBox((2 * node) + 1, point);

                if (left <= right)
                {
                    VisitIfNearer(left, 2 * node, first, middle, point, ref nearest, ref distance);
                    VisitIfNearer(right, (2 * node) + 1, middle, end, point, ref nearest, ref distance);
                }
                else
                {
                    VisitIfNearer(right, (2 * node) + 1, middle, end, point, ref nearest, ref distance);
                    VisitIfNearer(left, 2 * node, first, middle, point, ref nearest, ref distance);
                }
            }

            private void VisitIfNearer(
                double box, int node, int first, int end, DrawingPoint point, ref int nearest, ref double distance)
            {
                if (box < distance)
                {
                    Visit(node, first, end, point, ref nearest, ref distance);
                }
            }

            private double DistanceToBox(int node, DrawingPoint point)
            {
                var box = _boxes[node];
                var h = Math.Max(0.0, Math.Max(box.MinH - point.H, point.H - box.MaxH));
                var v = Math.Max(0.0, Math.Max(box.MinV - point.V, point.V - box.MaxV));
                return Math.Sqrt((h * h) + (v * v));
            }
        }
    }
}
