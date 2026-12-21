using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Geometry;
using RackCad.Application.StructuralSections;
using RackCad.Domain.Systems.SteelBeams;

namespace RackCad.Application.Systems.SteelBeams
{
    /// <summary>The views of a beam.</summary>
    public enum SteelBeamViewKind
    {
        /// <summary>From its front: X along the beam and Y up, with zero at the top of its left end.</summary>
        Frontal = 0,

        /// <summary>From its top, with its front below: X along the beam, with zero at the middle of its left end.</summary>
        Planta,

        /// <summary>Its left end, from outside, with its front at the right.</summary>
        LateralLeft,

        /// <summary>Its right end, from outside, with its front at the left.</summary>
        LateralRight,
    }

    /// <summary>What a line of a view is of; it decides its layer.</summary>
    public enum SteelBeamShapeKind
    {
        Profile = 0,
        Plate,
        Hole,
        Stiffener,
        Gusset,
    }

    /// <summary>One line, outline or circle of a view. A circle is its centre and its <see cref="Radius"/>. What is behind something else is hidden.</summary>
    public sealed record SteelBeamShape(SteelBeamShapeKind Kind, IReadOnlyList<Point2D> Points, bool IsClosed, bool IsHidden, double Radius = 0)
    {
        public bool IsCircle => Radius > 0;
    }

    /// <summary>A view of a beam in inches, as the preview shows it and as AutoCAD draws it.</summary>
    public sealed class SteelBeamView
    {
        internal SteelBeamView(SteelBeamViewKind kind, IReadOnlyList<SteelBeamShape> shapes)
        {
            Kind = kind;
            Shapes = shapes;
            Bounds = Bounds2D.FromPoints(shapes.SelectMany(shape => shape.IsCircle
                ? new[] { new Point2D(shape.Points[0].X - shape.Radius, shape.Points[0].Y - shape.Radius), new Point2D(shape.Points[0].X + shape.Radius, shape.Points[0].Y + shape.Radius) }
                : shape.Points));
        }

        public SteelBeamViewKind Kind { get; }

        public IReadOnlyList<SteelBeamShape> Shapes { get; }

        public Bounds2D Bounds { get; }
    }

    /// <summary>A view and where its zero goes from the point of the insertion.</summary>
    public sealed record SteelBeamPlacedView(SteelBeamView View, double OffsetX, double OffsetY);

    /// <summary>
    /// I-88 (ADR-0085 §5): the views of a beam, made of lines, outlines and circles. They compute no measure: every piece comes in its place from <see cref="SteelBeamParts"/>,
    /// and what the section hides, from <see cref="SteelBeamSection"/>.
    /// </summary>
    public static class SteelBeamViews
    {
        /// <summary>The room between two views of one insertion.</summary>
        public const double Room = 24;

        public static IReadOnlyList<SteelBeamViewKind> Kinds { get; } = Enum.GetValues<SteelBeamViewKind>();

        public static string LabelOf(SteelBeamViewKind kind) => kind switch
        {
            SteelBeamViewKind.Frontal => "Frontal",
            SteelBeamViewKind.Planta => "Planta",
            SteelBeamViewKind.LateralLeft => "Lateral izquierda",
            _ => "Lateral derecha",
        };

        /// <summary>The view of a beam that can be drawn (<see cref="SteelBeamRules.ErrorsOf"/>).</summary>
        public static SteelBeamView Build(SteelBeam beam, StructuralSectionCatalog catalog, SteelBeamViewKind kind) =>
            Build(SteelBeamParts.Of(beam, catalog) ?? throw new InvalidOperationException("El perfil de la viga no está en el catálogo."), kind);

        public static SteelBeamView Build(SteelBeamParts parts, SteelBeamViewKind kind)
        {
            if (parts == null) throw new ArgumentNullException(nameof(parts));
            var shapes = kind switch
            {
                SteelBeamViewKind.Frontal => Front(parts),
                SteelBeamViewKind.Planta => Top(parts),
                _ => End(parts, kind == SteelBeamViewKind.LateralRight),
            };
            return new SteelBeamView(kind, shapes.ToArray());
        }

        /// <summary>
        /// The views of one insertion around its point, which is the zero of the first one: the plan under the frontal, with their ends aligned, and the laterals at their right.
        /// </summary>
        public static IReadOnlyList<SteelBeamPlacedView> Arrange(IEnumerable<SteelBeamView> views)
        {
            var ordered = views.OrderBy(view => view.Kind).ToList();
            var placed = new List<SteelBeamPlacedView>();
            var floor = double.PositiveInfinity;
            var right = double.NegativeInfinity;
            foreach (var view in ordered)
            {
                var isLong = view.Kind is SteelBeamViewKind.Frontal or SteelBeamViewKind.Planta;
                var (x, y) = placed.Count == 0 ? (0.0, 0.0) : isLong ? (0.0, floor - Room - view.Bounds.MaxY) : (right + Room - view.Bounds.MinX, 0.0);
                placed.Add(new SteelBeamPlacedView(view, x, y));
                if (isLong || placed.Count == 1) floor = Math.Min(floor, y + view.Bounds.MinY);
                right = Math.Max(right, x + view.Bounds.MaxX);
            }

            return placed;
        }

        // ------------------------------------------------------------------ the two long views

        private static IEnumerable<SteelBeamShape> Front(SteelBeamParts parts)
        {
            var section = parts.Section;
            yield return new SteelBeamShape(SteelBeamShapeKind.Profile, parts.Silhouette(), true, false);
            foreach (var edge in section.FrontEdges().Where(edge => edge.At < -1e-6 && edge.At > -section.Height + 1e-6))
            {
                // The line of a flange stops where the flange was cut.
                double End(bool isRight) => new[] { true, false }.Select(isTop => parts.CopeAt(isRight, isTop) is { } cope && (isTop ? edge.At > -cope.Depth : edge.At < -section.Height + cope.Depth) ? cope.Length : 0)
                    .Append(parts.FromFace(isRight, isRight ? parts.ProfileEnd : parts.ProfileStart)).Max();
                yield return Line(SteelBeamShapeKind.Profile, End(false), edge.At, parts.FromFace(true, End(true)), edge.At, edge.IsHidden);
            }

            foreach (var plate in parts.Plates)
            {
                yield return Rectangle(SteelBeamShapeKind.Plate, plate.Box.MinX, plate.Box.MinY, plate.Box.MaxX, plate.Box.MaxY, false);
                var isEnd = plate.Kind == SteelBeamEndKind.EndPlate;
                foreach (var line in Drills(plate.Holes.Select(hole => isEnd ? hole.Y : hole.X), plate.Plate.Holes?.Diameter ?? 0, isEnd ? plate.Box.MinX : plate.Box.MinY, isEnd ? plate.Box.MaxX : plate.Box.MaxY, isEnd)) yield return line;
            }

            foreach (var angle in parts.Angles.Where(angle => angle.IsFront))
            {
                var (heel, inner, toe) = (angle.Outline[0].X, angle.Outline[3].X, angle.Outline[1].X);
                yield return Rectangle(SteelBeamShapeKind.Plate, Math.Min(heel, toe), angle.MinY, Math.Max(heel, toe), angle.MaxY, false);
                yield return Line(SteelBeamShapeKind.Plate, inner, angle.MinY, inner, angle.MaxY, false);
                var diameter = parts.EndAt(angle.IsRight).Angles.HoleDiameter;
                if (angle.WebHoleX is double x) foreach (var y in angle.Rows) yield return Circle(x, y, diameter / 2, false);
                foreach (var line in Drills(angle.Rows, diameter, Math.Min(heel, inner), Math.Max(heel, inner), true)) yield return line;
            }

            foreach (var one in Once(parts.Stiffeners.Select(stiffener => (stiffener.MinX, MinY: stiffener.Outline.Min(point => point.Y), stiffener.MaxX, MaxY: stiffener.Outline.Max(point => point.Y),
                         Hidden: parts.HidesFromFront(stiffener.X, stiffener.Outline.Average(point => point.Y), stiffener.Outline.Max(point => point.X) - 1e-3)))))
                yield return Rectangle(SteelBeamShapeKind.Stiffener, one.MinX, one.MinY, one.MaxX, one.MaxY, one.Hidden);
            foreach (var one in parts.Gussets.GroupBy(gusset => (gusset.Group, gusset.IsRight, gusset.IsAbove)).Select(same => same.First()))
                yield return new SteelBeamShape(SteelBeamShapeKind.Gusset, one.Triangle, true, false);
            foreach (var plate in parts.GussetPlates) yield return new SteelBeamShape(SteelBeamShapeKind.Gusset, plate.Outline, true, false);

            foreach (var shape in GroupHoles(parts.GroupHoles.Where(hole => !hole.IsVertical), hole => hole.Middle, hole => parts.HidesFromFront(hole.X, hole.Middle, hole.Through.MaxZ))) yield return shape;
            foreach (var shape in GroupDrills(parts.GroupHoles.Where(hole => hole.IsVertical), hole => (hole.Through.MinY, hole.Through.MaxY))) yield return shape;
        }

        // Z goes to the front, which is below in the plan.
        private static IEnumerable<SteelBeamShape> Top(SteelBeamParts parts)
        {
            // Between two cuts the section is the same: its lines go on into the next stretch when they are there too.
            var at = parts.Stretches();
            var going = new Dictionary<(double At, bool IsHidden), double>();
            for (var stretch = 0; stretch + 1 < at.Count; stretch++)
            {
                var boxes = parts.BoxesAt((at[stretch] + at[stretch + 1]) / 2);
                var edges = SteelBeamSection.TopEdges(boxes).Select(edge => (Math.Round(edge.At, 6), edge.IsHidden)).ToHashSet();
                foreach (var ended in going.Keys.Where(edge => !edges.Contains(edge)).ToArray())
                {
                    yield return Line(SteelBeamShapeKind.Profile, going[ended], -ended.At, at[stretch], -ended.At, ended.IsHidden);
                    going.Remove(ended);
                }

                foreach (var edge in edges) going.TryAdd(edge, at[stretch]);
            }

            foreach (var edge in going) yield return Line(SteelBeamShapeKind.Profile, edge.Value, -edge.Key.At, at[^1], -edge.Key.At, edge.Key.IsHidden);
            for (var cut = 0; cut < at.Count; cut++)
            {
                var before = cut == 0 ? Array.Empty<SteelBeamSectionBox>() : parts.BoxesAt((at[cut - 1] + at[cut]) / 2);
                var after = cut == at.Count - 1 ? Array.Empty<SteelBeamSectionBox>() : parts.BoxesAt((at[cut] + at[cut + 1]) / 2);
                var ends = before.Where(box => !after.Any(other => Same(box, other))).Concat(after.Where(box => !before.Any(other => Same(box, other)))).Where(box => box.Part != SteelBeamSectionPart.Bore).ToArray();
                if (ends.Length == 0) continue;
                var whole = before.Count > after.Count ? before : after;
                var (min, max) = (ends.Min(box => box.MinZ), ends.Max(box => box.MaxZ));
                var isHidden = cut > 0 && cut < at.Count - 1 && whole.Any(box => !ends.Contains(box) && box.MinZ <= min && box.MaxZ >= max && box.MaxY > ends.Max(end => end.MaxY));
                yield return Line(SteelBeamShapeKind.Profile, at[cut], -max, at[cut], -min, isHidden);
            }

            foreach (var plate in parts.Plates)
            {
                var box = plate.Box;
                if (plate.Kind == SteelBeamEndKind.EndPlate)
                {
                    yield return Rectangle(SteelBeamShapeKind.Plate, box.MinX, -box.MaxZ, box.MaxX, -box.MinZ, false);
                    foreach (var line in Drills(plate.Holes.Select(hole => -hole.Z), plate.Plate.Holes?.Diameter ?? 0, box.MinX, box.MaxX, true)) yield return line;
                    continue;
                }

                foreach (var line in Seen(SteelBeamShapeKind.Plate, new[] { (box.MinX, box.MinZ), (box.MaxX, box.MinZ), (box.MaxX, box.MaxZ), (box.MinX, box.MaxZ) }, box.MaxY, parts)) yield return line;
                foreach (var hole in plate.Holes) yield return Circle(hole.X, -hole.Z, plate.Plate.Holes.Diameter / 2, parts.HidesFromTop(hole.X, box.MaxY, hole.Z));
            }

            foreach (var angle in parts.Angles)
            {
                foreach (var line in Seen(SteelBeamShapeKind.Plate, angle.Outline.Select(point => (point.X, point.Y)).ToArray(), angle.MaxY, parts)) yield return line;
                var diameter = parts.EndAt(angle.IsRight).Angles.HoleDiameter;
                var (heel, inner) = (angle.Outline[0].X, angle.Outline[3].X);
                foreach (var line in Drills(new[] { -angle.OtherHoleZ }, diameter, Math.Min(heel, inner), Math.Max(heel, inner), true)) yield return line;
                if (angle.WebHoleX is double x) foreach (var line in Drills(new[] { x }, diameter, Math.Min(-angle.Outline[1].Y, -angle.Outline[2].Y), Math.Max(-angle.Outline[1].Y, -angle.Outline[2].Y), false)) yield return line;
            }

            foreach (var one in Once(parts.Stiffeners.Select(stiffener => (stiffener.MinX, MinY: -stiffener.Outline.Max(point => point.X), stiffener.MaxX, MaxY: -stiffener.Outline.Min(point => point.X),
                         Hidden: parts.HidesFromTop(stiffener.X, stiffener.Outline.Max(point => point.Y) - 1e-3, stiffener.Outline.Average(point => point.X))))))
                yield return Rectangle(SteelBeamShapeKind.Stiffener, one.MinX, one.MinY, one.MaxX, one.MaxY, one.Hidden);
            foreach (var one in Once(parts.Gussets.Select(gusset => (MinX: gusset.Triangle.Min(point => point.X), MinY: -gusset.MaxZ, MaxX: gusset.Triangle.Max(point => point.X), MaxY: -gusset.MinZ,
                             Hidden: HidesPiece(parts, gusset.Triangle, (gusset.MinZ + gusset.MaxZ) / 2)))
                         .Concat(parts.GussetPlates.Select(plate => (MinX: plate.Outline.Min(point => point.X), MinY: -plate.Width / 2, MaxX: plate.Outline.Max(point => point.X), MaxY: plate.Width / 2, Hidden: HidesPiece(parts, plate.Outline, 0.0))))))
                yield return Rectangle(SteelBeamShapeKind.Gusset, one.MinX, one.MinY, one.MaxX, one.MaxY, one.Hidden);

            foreach (var shape in GroupHoles(parts.GroupHoles.Where(hole => hole.IsVertical), hole => -hole.Middle, hole => parts.HidesFromTop(hole.X, hole.Through.MaxY, hole.Middle))) yield return shape;
            foreach (var shape in GroupDrills(parts.GroupHoles.Where(hole => !hole.IsVertical), hole => (-hole.Through.MaxZ, -hole.Through.MinZ))) yield return shape;
        }

        private static bool HidesPiece(SteelBeamParts parts, IReadOnlyList<Point2D> outline, double z) => parts.HidesFromTop(outline.Average(point => point.X), outline.Max(point => point.Y) - 1e-3, z);

        private static bool Same(SteelBeamSectionBox one, SteelBeamSectionBox other) => one.Part == other.Part && one.MinZ == other.MinZ && one.MaxZ == other.MaxZ
            && (one.Part == SteelBeamSectionPart.Web || (one.MinY == other.MinY && one.MaxY == other.MaxY)); // a web that is only shorter goes on

        // ------------------------------------------------------------------ an end

        private static IEnumerable<SteelBeamShape> End(SteelBeamParts parts, bool isRight)
        {
            // From outside of the right end the front is at the left.
            double X(double z) => isRight ? -z : z;
            SteelBeamShape Box(SteelBeamShapeKind kind, double z1, double z2, double minY, double maxY, bool isHidden) => Rectangle(kind, Math.Min(X(z1), X(z2)), minY, Math.Max(X(z1), X(z2)), maxY, isHidden);
            var plate = parts.PlateAt(isRight);
            var isCovered = plate?.Kind == SteelBeamEndKind.EndPlate;
            // An end plate hides what is behind it and nothing else: a flange that goes past it is seen.
            var cover = isCovered ? new Bounds2D(Math.Min(X(plate.Box.MinZ), X(plate.Box.MaxZ)), Math.Min(plate.Box.MinY, plate.Box.MaxY), Math.Max(X(plate.Box.MinZ), X(plate.Box.MaxZ)), Math.Max(plate.Box.MinY, plate.Box.MaxY)) : (Bounds2D?)null;
            foreach (var contour in parts.Section.Contour())
                foreach (var shape in Behind(new SteelBeamShape(SteelBeamShapeKind.Profile, contour.Select(point => new Point2D(X(point.X), point.Y)).ToArray(), true, false), cover)) yield return shape;

            // The tip of the web, where a flange was cut.
            foreach (var isTop in new[] { true, false })
                if (parts.CopeAt(isRight, isTop) is { } cope && cope.Length > parts.FromFace(isRight, isRight ? parts.ProfileEnd : parts.ProfileStart))
                {
                    var (web, y) = (parts.Section.WebBoxes[0], isTop ? -cope.Depth : -parts.Section.Height + cope.Depth);
                    foreach (var shape in Behind(Line(SteelBeamShapeKind.Profile, X(web.MinZ), y, X(web.MaxZ), y, false), cover)) yield return shape;
                }

            if (plate != null)
            {
                yield return Box(SteelBeamShapeKind.Plate, plate.Box.MinZ, plate.Box.MaxZ, plate.Box.MinY, plate.Box.MaxY, false);
                if (isCovered) foreach (var hole in plate.Holes) yield return Circle(X(hole.Z), hole.Y, plate.Plate.Holes.Diameter / 2, false);
                else foreach (var line in Drills(plate.Holes.Select(hole => X(hole.Z)), plate.Plate.Holes?.Diameter ?? 0, plate.Box.MinY, plate.Box.MaxY, false)) yield return line;
            }

            foreach (var angle in parts.AnglesAt(isRight))
            {
                yield return Box(SteelBeamShapeKind.Plate, angle.Outline[0].Y, angle.Outline[5].Y, angle.MinY, angle.MaxY, false);
                foreach (var y in angle.Rows) yield return Circle(X(angle.OtherHoleZ), y, parts.EndAt(isRight).Angles.HoleDiameter / 2, false);
            }

            // The nearest stiffeners are seen between the flanges, or behind the angles; what an end plate hides of them would only be more hidden lines.
            if (parts.Stiffeners.Count > 0)
            {
                var nearest = isRight ? parts.Stiffeners.Max(one => one.X) : parts.Stiffeners.Min(one => one.X);
                foreach (var one in parts.Stiffeners.Where(one => one.X == nearest))
                    foreach (var shape in Behind(new SteelBeamShape(SteelBeamShapeKind.Stiffener, one.Outline.Select(point => new Point2D(X(point.X), point.Y)).ToArray(), true, parts.AnglesAt(isRight).Any()), cover)
                                 .Where(shape => !isCovered || !shape.IsHidden)) yield return shape;
            }

            foreach (var one in parts.Gussets.Where(one => one.IsRight == isRight))
                foreach (var shape in Behind(Box(SteelBeamShapeKind.Gusset, one.MinZ, one.MaxZ, one.Triangle.Min(point => point.Y), one.Triangle.Max(point => point.Y), false), cover)) yield return shape;
            foreach (var one in parts.GussetPlates.Where(one => one.IsRight == isRight))
                foreach (var shape in Behind(Box(SteelBeamShapeKind.Gusset, -one.Width / 2, one.Width / 2, one.Outline.Min(point => point.Y), one.Outline.Max(point => point.Y), false), cover)) yield return shape;
        }

        // An outline with that rectangle in front of it: whole when all of it is hidden or seen, or cut where the rectangle starts and stops covering it.
        private static IEnumerable<SteelBeamShape> Behind(SteelBeamShape shape, Bounds2D? cover)
        {
            if (cover is not { } front) return new[] { shape };
            const double Near = 1e-6;
            bool Covers(Point2D point) => point.X > front.MinX - Near && point.X < front.MaxX + Near && point.Y > front.MinY - Near && point.Y < front.MaxY + Near;

            var pieces = new List<(List<Point2D> Points, bool IsHidden)>();
            for (var at = 0; at < shape.Points.Count - (shape.IsClosed ? 0 : 1); at++)
            {
                var (one, other) = (shape.Points[at], shape.Points[(at + 1) % shape.Points.Count]);
                Point2D On(double cut) => new Point2D(one.X + (other.X - one.X) * cut, one.Y + (other.Y - one.Y) * cut);
                IEnumerable<double> Cuts(double from, double to, params double[] places) => Math.Abs(to - from) < 1e-9 ? Array.Empty<double>() : places.Select(place => (place - from) / (to - from));
                var cuts = Cuts(one.X, other.X, front.MinX, front.MaxX).Concat(Cuts(one.Y, other.Y, front.MinY, front.MaxY)).Where(cut => cut > 1e-9 && cut < 1 - 1e-9).Append(0).Append(1).Distinct().OrderBy(cut => cut).ToArray();
                for (var part = 0; part + 1 < cuts.Length; part++)
                {
                    var isHidden = Covers(On((cuts[part] + cuts[part + 1]) / 2));
                    if (pieces.Count == 0 || pieces[^1].IsHidden != isHidden) pieces.Add((new List<Point2D> { On(cuts[part]) }, isHidden));
                    pieces[^1].Points.Add(On(cuts[part + 1]));
                }
            }

            if (pieces.Count == 1) return new[] { shape with { IsHidden = shape.IsHidden || pieces[0].IsHidden } };
            if (shape.IsClosed && pieces[0].IsHidden == pieces[^1].IsHidden)
            {
                // The outline starts in the middle of a piece.
                pieces[^1].Points.AddRange(pieces[0].Points.Skip(1));
                pieces.RemoveAt(0);
            }

            return pieces.Select(piece => new SteelBeamShape(shape.Kind, piece.Points, false, shape.IsHidden || piece.IsHidden)).ToArray();
        }

        // ------------------------------------------------------------------ the shapes

        // The holes of a piece seen on its edge: the two sides of each, through it, hidden. Several in a row are the same lines.
        private static IEnumerable<SteelBeamShape> Drills(IEnumerable<double> middles, double diameter, double from, double to, bool acrossX)
        {
            foreach (var middle in middles.Select(value => Math.Round(value, 6)).Distinct())
                foreach (var side in new[] { middle - diameter / 2, middle + diameter / 2 })
                    yield return acrossX ? Line(SteelBeamShapeKind.Hole, from, side, to, side, true) : Line(SteelBeamShapeKind.Hole, side, from, side, to, true);
        }

        // The holes of the groups seen on their face; two at the same place, one behind the other, are one, and it is seen when one of them is.
        private static IEnumerable<SteelBeamShape> GroupHoles(IEnumerable<SteelBeamPlacedGroupHole> holes, Func<SteelBeamPlacedGroupHole, double> up, Func<SteelBeamPlacedGroupHole, bool> isHidden) =>
            holes.GroupBy(hole => (X: Math.Round(hole.X, 6), Y: Math.Round(up(hole), 6), hole.Length, hole.Height)).Select(same =>
            {
                var hidden = same.All(isHidden);
                return same.Key.Length > same.Key.Height ? Slot(same.Key.X, same.Key.Y, same.Key.Length, same.Key.Height, hidden) : Circle(same.Key.X, same.Key.Y, same.Key.Height / 2, hidden);
            });

        // And seen on the edge of what they go through.
        private static IEnumerable<SteelBeamShape> GroupDrills(IEnumerable<SteelBeamPlacedGroupHole> holes, Func<SteelBeamPlacedGroupHole, (double From, double To)> through) =>
            holes.SelectMany(hole => new[] { hole.MinX, hole.MaxX }.Select(x => (X: Math.Round(x, 6), Through: through(hole)))).Distinct()
                .Select(one => Line(SteelBeamShapeKind.Hole, one.X, one.Through.From, one.X, one.Through.To, true));

        // The outline of a piece seen from the top, whose highest point is that Y, cut where the beam starts or stops covering it.
        private static IEnumerable<SteelBeamShape> Seen(SteelBeamShapeKind kind, IReadOnlyList<(double X, double Z)> corners, double y, SteelBeamParts parts)
        {
            var zs = parts.Section.Boxes.SelectMany(box => new[] { box.MinZ, box.MaxZ }).Distinct().ToArray();
            for (var at = 0; at < corners.Count; at++)
            {
                var ((x1, z1), (x2, z2)) = (corners[at], corners[(at + 1) % corners.Count]);
                IEnumerable<double> Cuts(double from, double to, IEnumerable<double> places) => Math.Abs(to - from) < 1e-9 ? Array.Empty<double>() : places.Select(place => (place - from) / (to - from));
                var cuts = new[] { 0.0, 1.0 }.Concat(Cuts(z1, z2, zs)).Concat(Cuts(x1, x2, parts.Stretches())).Where(cut => cut >= 0 && cut <= 1).Distinct().OrderBy(cut => cut).ToArray();
                (double X, double Z) On(double cut) => (x1 + (x2 - x1) * cut, z1 + (z2 - z1) * cut);
                var from = On(0);
                for (var part = 0; part + 1 < cuts.Length; part++)
                {
                    var middle = On((cuts[part] + cuts[part + 1]) / 2);
                    var isHidden = parts.HidesFromTop(middle.X, y, middle.Z);
                    var next = part + 2 < cuts.Length ? On((cuts[part + 1] + cuts[part + 2]) / 2) : ((double X, double Z)?)null;
                    if (next is { } after && parts.HidesFromTop(after.X, y, after.Z) == isHidden) continue; // the same line goes on
                    var to = On(cuts[part + 1]);
                    if (Math.Abs(to.X - from.X) + Math.Abs(to.Z - from.Z) > 1e-9) yield return Line(kind, from.X, -from.Z, to.X, -to.Z, isHidden);
                    from = to;
                }
            }
        }

        // Two equal pieces one behind the other are one line of the drawing; if one of the two is seen, it is seen.
        private static IEnumerable<(double MinX, double MinY, double MaxX, double MaxY, bool Hidden)> Once(IEnumerable<(double MinX, double MinY, double MaxX, double MaxY, bool Hidden)> boxes) =>
            boxes.GroupBy(box => (Math.Round(box.MinX, 4), Math.Round(box.MinY, 4), Math.Round(box.MaxX, 4), Math.Round(box.MaxY, 4))).Select(same => same.First() with { Hidden = same.All(box => box.Hidden) });

        private static SteelBeamShape Line(SteelBeamShapeKind kind, double x1, double y1, double x2, double y2, bool isHidden) =>
            new SteelBeamShape(kind, new[] { new Point2D(x1, y1), new Point2D(x2, y2) }, false, isHidden);

        private static SteelBeamShape Rectangle(SteelBeamShapeKind kind, double minX, double minY, double maxX, double maxY, bool isHidden) =>
            new SteelBeamShape(kind, new[] { new Point2D(minX, minY), new Point2D(maxX, minY), new Point2D(maxX, maxY), new Point2D(minX, maxY) }, true, isHidden);

        // A slotted hole: its two sides and its two round ends.
        private static SteelBeamShape Slot(double x, double y, double length, double height, bool isHidden)
        {
            var (radius, straight) = (height / 2, length / 2 - height / 2);
            var points = Enumerable.Range(0, 9).Select(at => -Math.PI / 2 + Math.PI * at / 8).Select(angle => new Point2D(x + straight + radius * Math.Cos(angle), y + radius * Math.Sin(angle)));
            return new SteelBeamShape(SteelBeamShapeKind.Hole, points.Concat(points.Select(point => new Point2D(2 * x - point.X, 2 * y - point.Y))).ToArray(), true, isHidden);
        }

        private static SteelBeamShape Circle(double x, double y, double radius, bool isHidden) => new SteelBeamShape(SteelBeamShapeKind.Hole, new[] { new Point2D(x, y) }, true, isHidden, radius);
    }
}
