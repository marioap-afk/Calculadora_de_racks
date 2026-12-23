using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Geometry;

namespace RackCad.Application.Systems.SteelBeams
{
    /// <summary>A face of a piece on the paper: its outline, how dark it is (zero for the front ones) and the holes seen on it.</summary>
    public sealed record SteelBeamFace(SteelBeamShapeKind Kind, IReadOnlyList<Point2D> Points, double Shade, IReadOnlyList<IReadOnlyList<Point2D>> Holes);

    /// <summary>
    /// I-88: one end of a beam in three dimensions, for the page: seen from its front, from under it and from the side of the beam, as somebody standing by it. Its faces come in the
    /// order they are painted, the furthest first. Only the page uses it: the drawing has the views of <see cref="SteelBeamViews"/>.
    /// </summary>
    public static class SteelBeamIsometric
    {
        /// <summary>How much of the beam is seen.</summary>
        public const double Reach = 34;

        // Along the beam from its end, up and to the front.
        private readonly record struct Point(double S, double Y, double Z)
        {
            public static Point operator +(Point one, Point other) => new Point(one.S + other.S, one.Y + other.Y, one.Z + other.Z);

            public static Point operator -(Point one, Point other) => new Point(one.S - other.S, one.Y - other.Y, one.Z - other.Z);

            public static Point operator *(Point one, double by) => new Point(one.S * by, one.Y * by, one.Z * by);

            public double Dot(Point other) => S * other.S + Y * other.Y + Z * other.Z;

            public Point Cross(Point other) => new Point(Y * other.Z - Z * other.Y, Z * other.S - S * other.Z, S * other.Y - Y * other.S);

            public Point Unit() => Math.Sqrt(Dot(this)) is var length && length > 1e-12 ? this * (1 / length) : this;
        }

        private static readonly Point Viewer = new Point(0.5, -0.36, 0.79).Unit();
        private static readonly Point Across = new Point(0, 1, 0).Cross(Viewer).Unit();
        private static readonly Point Up = Viewer.Cross(Across);

        // A polygon carried along a vector. Its order says what goes before what at the end of a beam; among those of one order, their boxes do.
        private sealed record Solid(int Order, SteelBeamShapeKind Kind, IReadOnlyList<Point> Base, Point Along, IReadOnlyList<Point[]> Holes)
        {
            public Point Low { get; } = Extreme(Base, Along, Math.Min);

            public Point High { get; } = Extreme(Base, Along, Math.Max);

            private static Point Extreme(IReadOnlyList<Point> points, Point along, Func<double, double, double> pick)
            {
                var all = points.Concat(points.Select(point => point + along)).ToArray();
                return new Point(all.Select(point => point.S).Aggregate(pick), all.Select(point => point.Y).Aggregate(pick), all.Select(point => point.Z).Aggregate(pick));
            }

            public bool IsBehind(Solid other) => Order != other.Order ? Order < other.Order
                : High.S <= other.Low.S + 1e-6 || Low.Y >= other.High.Y - 1e-6 || High.Z <= other.Low.Z + 1e-6;
        }

        public static IReadOnlyList<SteelBeamFace> Build(SteelBeamParts parts, bool isRight)
        {
            if (parts == null) throw new ArgumentNullException(nameof(parts));
            var faces = new List<SteelBeamFace>();
            var left = Solids(parts, isRight).ToList();
            while (left.Count > 0)
            {
                // The first one with nothing left behind it; with two that are each behind the other, any.
                var next = left.FirstOrDefault(one => !left.Any(other => !ReferenceEquals(other, one) && other.IsBehind(one) && !one.IsBehind(other))) ?? left[0];
                left.Remove(next);
                faces.AddRange(FacesOf(next, isRight));
            }

            return faces;
        }

        private static IEnumerable<SteelBeamFace> FacesOf(Solid solid, bool isRight)
        {
            Point2D[] OnPaper(IEnumerable<Point> points) => points.Select(point => new Point2D(point.Dot(Across) * (isRight ? -1 : 1), point.Dot(Up))).ToArray();
            var outwards = NormalOf(solid.Base).Dot(solid.Along) > 0 ? 1 : -1;
            var tops = solid.Base.Select(point => point + solid.Along).ToArray();
            var faces = new List<(IReadOnlyList<Point> Points, Point Normal)> { (solid.Base, NormalOf(solid.Base) * -outwards), (tops, NormalOf(tops) * outwards) };
            for (var at = 0; at < solid.Base.Count; at++)
            {
                var next = (at + 1) % solid.Base.Count;
                var side = new[] { solid.Base[at], solid.Base[next], tops[next], tops[at] };
                faces.Add((side, NormalOf(side) * outwards));
            }

            var seen = faces.Where(face => face.Normal.Dot(Viewer) > 1e-6).ToArray();
            for (var at = 0; at < seen.Length; at++)
            {
                var shade = seen[at].Normal.Z > 0.9 ? 0 : seen[at].Normal.Y < -0.5 ? 0.28 : 0.14;
                yield return new SteelBeamFace(solid.Kind, OnPaper(seen[at].Points), shade, at < seen.Length - 1 ? Array.Empty<IReadOnlyList<Point2D>>() : solid.Holes.Select(hole => (IReadOnlyList<Point2D>)OnPaper(hole)).ToArray());
            }
        }

        // By all its points (Newell), so a face with a notch has the right one.
        private static Point NormalOf(IReadOnlyList<Point> points)
        {
            var normal = new Point();
            for (var at = 0; at < points.Count; at++)
            {
                var (one, next) = (points[at], points[(at + 1) % points.Count]);
                normal += new Point((one.Y - next.Y) * (one.Z + next.Z), (one.Z - next.Z) * (one.S + next.S), (one.S - next.S) * (one.Y + next.Y));
            }

            return normal.Unit();
        }

        private static IEnumerable<Solid> Solids(SteelBeamParts parts, bool isRight)
        {
            var none = Array.Empty<Point[]>();
            double S(double x) => parts.FromFace(isRight, x);
            Solid Box(int order, SteelBeamShapeKind kind, double s0, double s1, double y0, double y1, double z0, double z1, IReadOnlyList<Point[]> holes) =>
                new Solid(order, kind, new[] { new Point(s0, y0, z0), new Point(s0, y1, z0), new Point(s0, y1, z1), new Point(s0, y0, z1) }, new Point(s1 - s0, 0, 0), holes);
            Point[] Ring(Point middle, Point one, Point other) => Enumerable.Range(0, 16).Select(at => at * Math.PI / 8).Select(angle => middle + one * Math.Cos(angle) + other * Math.Sin(angle)).ToArray();
            var (alongS, alongY, alongZ) = (new Point(1, 0, 0), new Point(0, 1, 0), new Point(0, 0, 1));

            var start = S(isRight ? parts.ProfileEnd : parts.ProfileStart);
            var end = Math.Min(Reach, S(isRight ? parts.ProfileStart : parts.ProfileEnd));
            if (parts.PlateAt(isRight) is { } plate)
            {
                var box = plate.Box;
                var isEnd = plate.Kind == RackCad.Domain.Systems.SteelBeams.SteelBeamEndKind.EndPlate;
                var radius = (plate.Plate.Holes?.Diameter ?? 0) / 2;
                var (s0, s1) = (Math.Min(S(box.MinX), S(box.MaxX)), Math.Max(S(box.MinX), S(box.MaxX)));
                yield return Box(isEnd ? 0 : 6, SteelBeamShapeKind.Plate, s0, s1, box.MinY, box.MaxY, box.MinZ, box.MaxZ, plate.Holes.Select(hole => isEnd
                    ? Ring(new Point(s1, hole.Y, hole.Z), alongY * radius, alongZ * radius) : Ring(new Point(S(hole.X), box.MinY, hole.Z), alongS * radius, alongZ * radius)).ToArray());
            }

            foreach (var box in parts.Section.Boxes.Where(box => box.Part != SteelBeamSectionPart.Bore))
            {
                var isWeb = box.Part == SteelBeamSectionPart.Web;
                var from = isWeb ? start : new[] { true, false }.Where(isTop => box == parts.Section.FlangeBox(isTop)).Select(isTop => parts.CopeAt(isRight, isTop)?.Length ?? 0).Append(start).Max();
                var holes = parts.GroupHoles.Where(hole => hole.Through == box && S(hole.X) - hole.Length / 2 > from && S(hole.X) + hole.Length / 2 < end).Select(hole => hole.IsVertical
                    ? Ring(new Point(S(hole.X), box.MinY, hole.Middle), alongS * (hole.Length / 2), alongZ * (hole.Height / 2))
                    : Ring(new Point(S(hole.X), hole.Middle, box.MaxZ), alongS * (hole.Length / 2), alongY * (hole.Height / 2))).ToArray();
                if (end - from < 1e-6) continue;
                if (!isWeb || !parts.Section.TakesCopes) yield return Box(3, SteelBeamShapeKind.Profile, from, end, box.MinY, box.MaxY, box.MinZ, box.MaxZ, holes);
                else
                {
                    var outline = parts.CornerOf(isRight, true).Append(new Point2D(isRight ? parts.Beam.Length - end : end, 0)).Append(new Point2D(isRight ? parts.Beam.Length - end : end, -parts.Section.Height))
                        .Concat(parts.CornerOf(isRight, false).Reverse()).Select(point => new Point(S(point.X), Math.Max(box.MinY, Math.Min(box.MaxY, point.Y)), box.MinZ)).ToList();
                    yield return new Solid(3, SteelBeamShapeKind.Profile, outline.Where((point, at) => at == 0 || (point - outline[at - 1]).Dot(point - outline[at - 1]) > 1e-12).ToArray(), new Point(0, 0, box.MaxZ - box.MinZ), holes);
                }
            }

            foreach (var one in parts.Stiffeners.Where(one => S(one.X) < end))
                yield return new Solid(3, SteelBeamShapeKind.Stiffener, one.Outline.Select(point => new Point(S(one.X) - one.Thickness / 2, point.Y, point.X)).ToArray(), new Point(one.Thickness, 0, 0), none);

            foreach (var angle in parts.AnglesAt(isRight))
            {
                var radius = parts.EndAt(isRight).Angles.HoleDiameter / 2;
                var holes = angle.Rows.Select(y => Ring(new Point(angle.Thickness, y, angle.OtherHoleZ), alongY * radius, alongZ * radius)).ToList();
                if (angle.IsFront && angle.WebHoleX is double x) holes.AddRange(angle.Rows.Select(y => Ring(new Point(S(x), y, angle.Outline[2].Y), alongS * radius, alongY * radius)));
                yield return new Solid(3, SteelBeamShapeKind.Plate, angle.Outline.Select(point => new Point(S(point.X), angle.MinY, point.Y)).ToArray(), new Point(0, angle.MaxY - angle.MinY, 0), holes);
            }

            foreach (var one in parts.Gussets.Where(one => one.IsRight == isRight))
                yield return new Solid(one.IsAbove ? 2 : 4, SteelBeamShapeKind.Gusset, one.Triangle.Select(point => new Point(S(point.X), point.Y, one.MinZ)).ToArray(), new Point(0, 0, one.MaxZ - one.MinZ), none);
            foreach (var one in parts.GussetPlates.Where(one => one.IsRight == isRight))
                yield return new Solid(one.IsAbove ? 1 : 5, SteelBeamShapeKind.Plate, one.Outline.Select(point => new Point(S(point.X), point.Y, -one.Width / 2)).ToArray(), new Point(0, 0, one.Width), none);
        }
    }
}
