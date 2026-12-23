using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Geometry;
using RackCad.Application.StructuralSections;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelColumns;

namespace RackCad.Application.Systems.SteelColumns
{
    /// <summary>The views of a column.</summary>
    public enum SteelColumnViewKind
    {
        /// <summary>From its front: X to the right and Y up, with zero in the middle of the column, at the underside of its base plate.</summary>
        Frontal = 0,

        /// <summary>From its right: its front at the left, with the same zero.</summary>
        LateralRight,

        /// <summary>From the top, cut over its base, with its front below and zero in the middle of the column.</summary>
        Planta,
    }

    /// <summary>What a line of a view is of; it decides its layer.</summary>
    public enum SteelColumnShapeKind
    {
        Profile = 0,
        Plate,
        Hole,
        Stiffener,
        Gusset,
        Anchor,
        Grout,
    }

    /// <summary>One line, outline or circle of a view. A circle is its centre and its <see cref="Radius"/>. What is behind something else is hidden.</summary>
    public sealed record SteelColumnShape(SteelColumnShapeKind Kind, IReadOnlyList<Point2D> Points, bool IsClosed, bool IsHidden, double Radius = 0)
    {
        public bool IsCircle => Radius > 0;

        /// <summary>What a proposal does to its piece, for the page; in a drawing, nothing.</summary>
        public SteelColumnMark Mark { get; init; }
    }

    /// <summary>A view of a column in inches, as the preview shows it and as AutoCAD draws it.</summary>
    public sealed class SteelColumnView
    {
        internal SteelColumnView(SteelColumnViewKind kind, IReadOnlyList<SteelColumnShape> shapes)
        {
            Kind = kind;
            Shapes = shapes;
            Bounds = Bounds2D.FromPoints(shapes.SelectMany(shape => shape.IsCircle
                ? new[] { new Point2D(shape.Points[0].X - shape.Radius, shape.Points[0].Y - shape.Radius), new Point2D(shape.Points[0].X + shape.Radius, shape.Points[0].Y + shape.Radius) }
                : shape.Points));
        }

        public SteelColumnViewKind Kind { get; }

        public IReadOnlyList<SteelColumnShape> Shapes { get; }

        public Bounds2D Bounds { get; }
    }

    /// <summary>A view and where its zero goes from the point of the insertion.</summary>
    public sealed record SteelColumnPlacedView(SteelColumnView View, double OffsetX, double OffsetY);

    /// <summary>From where the solids are seen: to the viewer, to the right of the paper and up on it.</summary>
    internal readonly record struct SteelEye(SteelPoint Viewer, SteelPoint Right, SteelPoint Up)
    {
        internal static readonly SteelEye Front = new SteelEye(new SteelPoint(0, 0, 1), new SteelPoint(1, 0, 0), new SteelPoint(0, 1, 0));
        internal static readonly SteelEye FromRight = new SteelEye(new SteelPoint(1, 0, 0), new SteelPoint(0, 0, -1), new SteelPoint(0, 1, 0));
        internal static readonly SteelEye Top = new SteelEye(new SteelPoint(0, 1, 0), new SteelPoint(1, 0, 0), new SteelPoint(0, 0, -1));

        /// <summary>Somebody who looks at that side of the column from outside.</summary>
        internal static SteelEye At(SteelColumnFace face)
        {
            var out_ = SteelColumnRoom.OutOf(face);
            var right = SteelColumnRoom.RightOf(out_);
            return new SteelEye(new SteelPoint(out_.X, 0, out_.Z), new SteelPoint(right.X, 0, right.Z), new SteelPoint(0, 1, 0));
        }

        /// <summary>From over, in between.</summary>
        internal static SteelEye From(double x, double y, double z)
        {
            var viewer = new SteelPoint(x, y, z).Unit();
            var right = new SteelPoint(0, 1, 0).Cross(viewer).Unit();
            return new SteelEye(viewer, right, viewer.Cross(right));
        }

        internal Point2D OnPaper(SteelPoint point) => new Point2D(point.Dot(Right), point.Dot(Up));

        internal double Near(SteelPoint point) => point.Dot(Viewer);
    }

    /// <summary>A flat face of a solid that looks to the viewer: its corners, in order, and to where it looks.</summary>
    internal sealed record SteelFace(IReadOnlyList<SteelPoint> Corners, SteelPoint Normal);

    /// <summary>
    /// I-88 (ADR-0086): the views of a column, made of lines, outlines and circles. They compute no measure: every solid comes in its place from <see cref="SteelColumnParts"/>.
    /// A view has the edges of the faces that look to the viewer; the stretch of an edge that is behind another face is hidden. The lines of the section itself come from
    /// <see cref="SteelColumnSection"/>, and in the plan it has its real contour, cut.
    /// </summary>
    public static class SteelColumnViews
    {
        /// <summary>The room between two views of one insertion.</summary>
        public const double Room = 24;

        private const double Hair = 1e-6;

        public static IReadOnlyList<SteelColumnViewKind> Kinds { get; } = Enum.GetValues<SteelColumnViewKind>();

        public static string LabelOf(SteelColumnViewKind kind) => kind switch { SteelColumnViewKind.Frontal => "Frontal", SteelColumnViewKind.LateralRight => "Lateral derecha", _ => "Planta" };

        /// <summary>The view of a column that can be drawn (<see cref="SteelColumnRules.ErrorsOf"/>).</summary>
        public static SteelColumnView Build(SteelColumn column, StructuralSectionCatalog catalog, SteelColumnViewKind kind) =>
            Build(SteelColumnParts.Of(column, catalog) ?? throw new InvalidOperationException("El perfil de la columna no está en el catálogo."), kind);

        public static SteelColumnView Build(SteelColumnParts parts, SteelColumnViewKind kind)
        {
            if (parts == null) throw new ArgumentNullException(nameof(parts));
            return new SteelColumnView(kind, (kind == SteelColumnViewKind.Planta ? Plan(parts) : Upright(parts, kind == SteelColumnViewKind.Frontal)).ToArray());
        }

        /// <summary>
        /// The views of one insertion around its point, which is the zero of the first one: the lateral at the right of the frontal, at its height, and the plan under them.
        /// </summary>
        public static IReadOnlyList<SteelColumnPlacedView> Arrange(IEnumerable<SteelColumnView> views)
        {
            var placed = new List<SteelColumnPlacedView>();
            foreach (var view in views.OrderBy(view => view.Kind))
            {
                var (x, y) = placed.Count == 0 ? (0.0, 0.0)
                    : view.Kind == SteelColumnViewKind.Planta ? (0.0, placed.Min(one => one.OffsetY + one.View.Bounds.MinY) - Room - view.Bounds.MaxY)
                    : (placed.Max(one => one.OffsetX + one.View.Bounds.MaxX) + Room - view.Bounds.MinX, 0.0);
                placed.Add(new SteelColumnPlacedView(view, x, y));
            }

            return placed;
        }

        // ------------------------------------------------------------------ the three views

        private static bool IsDrawn(SteelColumnPiece piece) => !IsOfBeam(piece);

        /// <summary>A beam that arrives, and what fills the room over it: they are not of the column, which is drawn without them.</summary>
        internal static bool IsOfBeam(SteelColumnPiece piece) => piece.Kind is SteelColumnPieceKind.Beam or SteelColumnPieceKind.Shim;

        private static bool IsOfBase(SteelColumnPiece piece) => piece.Kind is SteelColumnPieceKind.BasePlate or SteelColumnPieceKind.Grout or SteelColumnPieceKind.Washer or SteelColumnPieceKind.Rod or SteelColumnPieceKind.Gusset;

        private static IEnumerable<SteelColumnShape> Upright(SteelColumnParts parts, bool isFromFront) =>
            Shapes(parts, isFromFront ? SteelEye.Front : SteelEye.FromRight, parts.Pieces.Where(IsDrawn).ToArray(), (parts.ProfileStart, parts.ProfileEnd));

        private static IEnumerable<SteelColumnShape> Plan(SteelColumnParts parts)
        {
            var eye = SteelEye.Top;
            var pieces = parts.Pieces.Where(IsOfBase).ToArray();
            // The section is cut over everything else: what is under it is hidden.
            var over = parts.Section.Boxes.Where(box => box.Part != SteelBeamSectionPart.Bore).Select(box => new Cover(new[]
            {
                new Point2D(box.MinX, -box.MinZ), new Point2D(box.MaxX, -box.MinZ), new Point2D(box.MaxX, -box.MaxZ), new Point2D(box.MinX, -box.MaxZ),
            }, _ => 1e6, -1)).ToArray();
            foreach (var contour in parts.Section.Contour()) yield return new SteelColumnShape(SteelColumnShapeKind.Profile, contour.Select(point => new Point2D(point.X, -point.Y)).ToArray(), true, false);
            foreach (var shape in Solids(eye, pieces, over)) yield return shape;
        }

        /// <summary>
        /// What is seen of those pieces and of a stretch of the section, with the lines of its own ends where no plate of those pieces closes them. The views of the drawing are all of the
        /// column; the page also asks for a part of it, from a side.
        /// </summary>
        internal static IReadOnlyList<SteelColumnShape> Shapes(SteelColumnParts parts, SteelEye eye, IReadOnlyList<SteelColumnPiece> pieces, (double From, double To) stretch)
        {
            var profile = pieces.Where(piece => piece.Kind == SteelColumnPieceKind.Profile).ToArray();
            var others = pieces.Where(piece => piece.Kind != SteelColumnPieceKind.Profile).ToArray();
            var covers = others.SelectMany(piece => CoversOf(eye, piece)).ToArray();
            var shapes = new List<SteelColumnShape>();

            // The upright lines of the section, each at the depth of what is seen nearest by its side.
            var isAcrossX = Math.Abs(eye.Right.X) > 0.5;
            var side = isAcrossX ? eye.Right.X : eye.Right.Z;
            var section = parts.Section;
            var boxes = section.Boxes.Where(box => box.Part != SteelBeamSectionPart.Bore && profile.Any(piece => SameBox(piece, box))).ToArray();
            double NearOf(SteelColumnBox box) => Math.Max(eye.Near(new SteelPoint(box.MinX, 0, box.MinZ)), eye.Near(new SteelPoint(box.MaxX, 0, box.MaxZ)));
            foreach (var edge in EdgesOf(section, boxes, eye))
            {
                var at = edge.At * side;
                var near = boxes.Where(box => (isAcrossX ? box.MinX : box.MinZ) <= edge.At + 1e-4 && (isAcrossX ? box.MaxX : box.MaxZ) >= edge.At - 1e-4).Select(NearOf).DefaultIfEmpty(0).Max();
                shapes.AddRange(Cut(SteelColumnShapeKind.Profile, new[] { new Point2D(at, stretch.From), new Point2D(at, stretch.To) }, false, _ => near, -1, covers).Select(shape => edge.IsHidden ? shape with { IsHidden = true } : shape));
            }

            var (min, max) = boxes.Length == 0 ? (0.0, 0.0) : isAcrossX ? (boxes.Min(box => box.MinX), boxes.Max(box => box.MaxX)) : (boxes.Min(box => box.MinZ), boxes.Max(box => box.MaxZ));
            var front = boxes.Select(NearOf).DefaultIfEmpty(0).Max();
            foreach (var (isEnd, y, plate) in new[] { (stretch.From <= parts.ProfileStart + 1e-9, stretch.From, SteelColumnPieceKind.BasePlate), (stretch.To >= parts.ProfileEnd - 1e-9, stretch.To, SteelColumnPieceKind.Cap) })
            {
                if (!isEnd || boxes.Length == 0) continue;
                var closed = others.Where(piece => piece.Kind == plate).SelectMany(piece => piece.Base).Select(point => isAcrossX ? point.X : point.Z).ToArray();
                var open = closed.Length == 0 ? new[] { (min, max) } : new[] { (min, Math.Min(max, closed.Min())), (Math.Max(min, closed.Max()), max) };
                foreach (var (one, other) in open.Where(part => part.Item2 - part.Item1 > Hair))
                    shapes.AddRange(Cut(SteelColumnShapeKind.Profile, new[] { new Point2D(one * side, y), new Point2D(other * side, y) }, false, _ => front, -1, covers));
            }

            shapes.AddRange(Solids(eye, others, profile.SelectMany(piece => CoversOf(eye, piece)).ToArray()));
            shapes.AddRange(DrillsOf(eye, profile, covers.Concat(profile.SelectMany(piece => CoversOf(eye, piece))).ToArray()));
            return Once(shapes);
        }

        /// <summary>What is seen of some pieces with nothing else in front.</summary>
        internal static IReadOnlyList<SteelColumnShape> Apart(SteelEye eye, IReadOnlyList<SteelColumnPiece> pieces) => Solids(eye, pieces, Array.Empty<Cover>()).Where(shape => !shape.IsHidden).ToArray();

        /// <summary>
        /// All of those pieces, the hidden lines too, without a line over another: one that is behind another, or an edge of a section where a plate already has its own, is only drawn where
        /// it is alone. <paramref name="cut"/> are the sections cut over everything else.
        /// </summary>
        internal static IReadOnlyList<SteelColumnShape> Whole(SteelEye eye, IReadOnlyList<SteelColumnPiece> pieces, IEnumerable<IReadOnlyList<Point2D>> cut)
        {
            var shapes = Solids(eye, pieces, cut.Select(outline => new Cover(outline, _ => 1e6, -1)).ToArray());
            bool IsLast(SteelColumnShape shape) => shape.IsHidden || shape.Kind == SteelColumnShapeKind.Profile;
            // Two columns one behind the other, or two plates one over the other, have lines in the same place.
            var ofKind = new Dictionary<SteelColumnShapeKind, SteelColumnLines>();
            var seen = shapes.Where(shape => !IsLast(shape)).SelectMany(shape => (ofKind.TryGetValue(shape.Kind, out var own) ? own : ofKind[shape.Kind] = new SteelColumnLines(Array.Empty<SteelColumnShape>())).Rest(shape)).ToArray();
            var lines = new SteelColumnLines(seen);
            return seen.Concat(shapes.Where(IsLast).OrderBy(shape => shape.IsHidden).SelectMany(lines.Rest).ToArray()).ToArray();
        }

        private static bool SameBox(SteelColumnPiece piece, SteelColumnBox box) => piece.Base[0].X == box.MinX && piece.Base[1].X == box.MaxX && piece.Base[0].Z == box.MinZ && piece.Base[2].Z == box.MaxZ;

        // From the front or the right the section says its lines; from the other two sides they are the same, with what is nearest turned around.
        private static IReadOnlyList<SteelBeamEdge> EdgesOf(SteelColumnSection section, IReadOnlyList<SteelColumnBox> boxes, SteelEye eye)
        {
            var isAcrossX = Math.Abs(eye.Right.X) > 0.5;
            var towards = isAcrossX ? eye.Viewer.Z : eye.Viewer.X;
            return SteelBeamSection.TopEdges(boxes.Select(box =>
            {
                var (low, high) = isAcrossX ? (box.MinZ, box.MaxZ) : (box.MinX, box.MaxX);
                return new SteelBeamSectionBox(box.Part, isAcrossX ? box.MinX : box.MinZ, Math.Min(low * towards, high * towards), isAcrossX ? box.MaxX : box.MaxZ, Math.Max(low * towards, high * towards));
            }));
        }

        // ------------------------------------------------------------------ the solids on the paper

        // What a face covers: its outline on the paper, how near it is at each point of it and the body it is of.
        private sealed record Cover(IReadOnlyList<Point2D> Outline, Func<Point2D, double> Near, int Body)
        {
            public double MinX { get; } = Outline.Min(point => point.X);

            public double MaxX { get; } = Outline.Max(point => point.X);

            public double MinY { get; } = Outline.Min(point => point.Y);

            public double MaxY { get; } = Outline.Max(point => point.Y);

            /// <summary>Inside of it, not on its edge.</summary>
            public bool Has(Point2D point)
            {
                if (point.X <= MinX + Hair || point.X >= MaxX - Hair || point.Y <= MinY + Hair || point.Y >= MaxY - Hair) return false;
                var isIn = false;
                for (var at = 0; at < Outline.Count; at++)
                {
                    var (one, other) = (Outline[at], Outline[(at + 1) % Outline.Count]);
                    var (dx, dy) = (other.X - one.X, other.Y - one.Y);
                    var length = Math.Sqrt(dx * dx + dy * dy);
                    if (length > Hair)
                    {
                        var along = ((point.X - one.X) * dx + (point.Y - one.Y) * dy) / length;
                        if (along > -Hair && along < length + Hair && Math.Abs((point.X - one.X) * dy - (point.Y - one.Y) * dx) / length < Hair) return false;
                    }

                    if (one.Y > point.Y != other.Y > point.Y && point.X < (other.X - one.X) * (point.Y - one.Y) / (other.Y - one.Y) + one.X) isIn = !isIn;
                }

                return isIn;
            }
        }

        /// <summary>The faces of a piece that look to the viewer.</summary>
        internal static IReadOnlyList<SteelFace> FacesOf(SteelEye eye, SteelColumnPiece piece)
        {
            var tops = piece.Base.Select(point => point + piece.Along).ToArray();
            var middle = piece.Base.Concat(tops).Aggregate(default(SteelPoint), (sum, point) => sum + point) * (0.5 / piece.Base.Count);
            var faces = new List<SteelFace>();
            void Add(IReadOnlyList<SteelPoint> corners)
            {
                // By all its points (Newell), and to the outside: every piece is convex.
                var normal = default(SteelPoint);
                for (var at = 0; at < corners.Count; at++)
                {
                    var (one, next) = (corners[at], corners[(at + 1) % corners.Count]);
                    normal += new SteelPoint((one.Y - next.Y) * (one.Z + next.Z), (one.Z - next.Z) * (one.X + next.X), (one.X - next.X) * (one.Y + next.Y));
                }

                normal = normal.Unit();
                if (normal.Dot(corners[0] - middle) < 0) normal *= -1;
                if (normal.Dot(eye.Viewer) > 1e-3) faces.Add(new SteelFace(corners, normal));
            }

            Add(piece.Base);
            Add(tops);
            for (var at = 0; at < piece.Base.Count; at++)
            {
                var next = (at + 1) % piece.Base.Count;
                Add(new[] { piece.Base[at], piece.Base[next], tops[next], tops[at] });
            }

            return faces;
        }

        private static IEnumerable<Cover> CoversOf(SteelEye eye, SteelColumnPiece piece) => FacesOf(eye, piece).Select(face => CoverOf(eye, face, piece.Body));

        private static Cover CoverOf(SteelEye eye, SteelFace face, int body)
        {
            // How near the plane of the face is where a point of the paper is.
            var (normal, start) = (face.Normal, face.Corners[0]);
            var (by, across, up, level) = (normal.Dot(eye.Viewer), normal.Dot(eye.Right), normal.Dot(eye.Up), normal.Dot(start));
            return new Cover(face.Corners.Select(eye.OnPaper).ToArray(), point => (level - point.X * across - point.Y * up) / by, body);
        }

        private static SteelColumnShapeKind KindOf(SteelColumnPieceKind kind) => kind switch
        {
            SteelColumnPieceKind.Profile => SteelColumnShapeKind.Profile,
            SteelColumnPieceKind.Stiffener => SteelColumnShapeKind.Stiffener,
            SteelColumnPieceKind.Gusset or SteelColumnPieceKind.CapGusset or SteelColumnPieceKind.SeatStiffener or SteelColumnPieceKind.Rib => SteelColumnShapeKind.Gusset,
            SteelColumnPieceKind.Washer or SteelColumnPieceKind.Nut or SteelColumnPieceKind.Rod => SteelColumnShapeKind.Anchor,
            SteelColumnPieceKind.Grout => SteelColumnShapeKind.Grout,
            _ => SteelColumnShapeKind.Plate,
        };

        // The pieces with their holes; «over» are the faces of something that is not one of them.
        private static IReadOnlyList<SteelColumnShape> Solids(SteelEye eye, IReadOnlyList<SteelColumnPiece> pieces, IReadOnlyList<Cover> over)
        {
            var own = pieces.ToDictionary(piece => piece, piece => CoversOf(eye, piece).ToArray());
            var covers = own.Values.SelectMany(faces => faces).Concat(over).ToArray();
            var shapes = new List<SteelColumnShape>();
            foreach (var piece in pieces)
            {
                var kind = KindOf(piece.Kind);
                if (piece.Radius > 0)
                {
                    // A bar: its circle, or what is seen of its side.
                    var middle = piece.Base.Aggregate(default(SteelPoint), (sum, point) => sum + point) * (1.0 / piece.Base.Count);
                    var (one, other) = (eye.OnPaper(middle), eye.OnPaper(middle + piece.Along));
                    var isEnd = Math.Abs(one.X - other.X) + Math.Abs(one.Y - other.Y) < Hair;
                    var near = Math.Max(eye.Near(middle), eye.Near(middle + piece.Along)) + (isEnd ? 0 : piece.Radius);
                    if (isEnd) shapes.Add(new SteelColumnShape(kind, new[] { one }, true, IsCovered(one, near, covers), piece.Radius) { Mark = piece.Mark });
                    else shapes.AddRange(Cut(kind, new[] { new Point2D(one.X - piece.Radius, one.Y), new Point2D(one.X + piece.Radius, one.Y), new Point2D(one.X + piece.Radius, other.Y), new Point2D(one.X - piece.Radius, other.Y) }, true, _ => near, piece.Body, covers));
                    continue;
                }

                foreach (var face in own[piece])
                {
                    var cut = Cut(kind, face.Outline, true, face.Near, piece.Body, covers);
                    shapes.AddRange(piece.Mark == SteelColumnMark.None ? cut : cut.Select(shape => shape with { Mark = piece.Mark }));
                }
            }

            shapes.AddRange(DrillsOf(eye, pieces, covers));
            return Once(shapes);
        }

        // Points all over a hole of radius 1: its center, and around it at the same distance from each other.
        private static readonly Point2D[] InHole = Enumerable.Range(-4, 9).SelectMany(x => Enumerable.Range(-4, 9).Select(y => new Point2D(x / 4.0, y / 4.0))).Where(point => point.X * point.X + point.Y * point.Y < 0.95).ToArray();

        // Its holes: circles on a face, seen from whichever side, and hidden, whole, when something covers more than half of it; and through an edge, the two sides of each, hidden.
        private static IEnumerable<SteelColumnShape> DrillsOf(SteelEye eye, IEnumerable<SteelColumnPiece> pieces, IReadOnlyList<Cover> covers)
        {
            foreach (var piece in pieces)
                foreach (var drill in piece.Drills)
                {
                    var facing = drill.Out.Dot(eye.Viewer);
                    if (Math.Abs(facing) > 0.5)
                    {
                        var middle = facing > 0 ? drill.Middle : drill.Middle - drill.Out * drill.Depth;
                        var at = eye.OnPaper(middle);
                        var near = eye.Near(middle);
                        var (halfWidth, halfHeight) = (drill.Width / 2, drill.Height / 2);
                        var over = covers.Where(cover => cover.MaxX > at.X - halfWidth && cover.MinX < at.X + halfWidth && cover.MaxY > at.Y - halfHeight && cover.MinY < at.Y + halfHeight).ToArray(); // the few that may
                        var isHidden = over.Length > 0 && InHole.Count(part => IsCovered(new Point2D(at.X + part.X * halfWidth, at.Y + part.Y * halfHeight), near, over)) * 2 > InHole.Length;
                        yield return Math.Abs(drill.Height - drill.Width) > Hair ? Slot(at, drill.Width, drill.Height, isHidden) with { Mark = drill.Mark } : new SteelColumnShape(SteelColumnShapeKind.Hole, new[] { at }, true, isHidden, drill.Width / 2) { Mark = drill.Mark };
                        continue;
                    }

                    var (one, other) = (eye.OnPaper(drill.Middle), eye.OnPaper(drill.Middle - drill.Out * drill.Depth));
                    var isUpright = Math.Abs(one.X - other.X) < Hair;
                    var half = (Math.Abs((isUpright ? eye.Right : eye.Up).Dot(drill.Wide)) > 0.5 ? drill.Width : drill.Height) / 2;
                    foreach (var side in new[] { -half, half })
                        yield return new SteelColumnShape(SteelColumnShapeKind.Hole, isUpright ? new[] { new Point2D(one.X + side, one.Y), new Point2D(other.X + side, other.Y) } : new[] { new Point2D(one.X, one.Y + side), new Point2D(other.X, other.Y + side) }, false, true) { Mark = drill.Mark };
                }
        }

        private static SteelColumnShape Slot(Point2D at, double width, double height, bool isHidden)
        {
            // Half of it, with a round end, and the other half: up or, in one that lies down, to the right.
            var (radius, straight, lies) = (Math.Min(width, height) / 2, Math.Abs(height - width) / 2, width > height);
            var over = Enumerable.Range(0, 9).Select(step => Math.PI * step / 8 - (lies ? Math.PI / 2 : 0))
                .Select(angle => new Point2D(at.X + (lies ? straight : 0) + radius * Math.Cos(angle), at.Y + (lies ? 0 : straight) + radius * Math.Sin(angle))).ToArray();
            return new SteelColumnShape(SteelColumnShapeKind.Hole, over.Concat(over.Select(point => new Point2D(2 * at.X - point.X, 2 * at.Y - point.Y))).ToArray(), true, isHidden);
        }

        private static bool IsCovered(Point2D point, double near, IReadOnlyList<Cover> covers) => IsHidden(point, 0.6, 0.8, near, covers);

        // Behind something at both sides of it. On the edge of what is in front it is seen, unless something else goes on from there: a flange, where the web ends.
        private static bool IsHidden(Point2D point, double nx, double ny, double near, IReadOnlyList<Cover> covers)
        {
            bool Is(double by) => new Point2D(point.X + nx * by, point.Y + ny * by) is var there && covers.Any(cover => cover.Has(there) && cover.Near(there) > near + 5e-4); // also behind the other half of its own piece
            return Is(1e-4) && Is(-1e-4);
        }

        private enum Seen
        {
            Yes,
            Hidden,

            /// <summary>Where two halves of one piece join there is no line.</summary>
            Joined,
        }

        // A line or an outline, whole when all of it is seen or hidden, or cut where something starts and stops covering it.
        private static IReadOnlyList<SteelColumnShape> Cut(SteelColumnShapeKind kind, IReadOnlyList<Point2D> points, bool isClosed, Func<Point2D, double> near, int body, IReadOnlyList<Cover> covers)
        {
            var (minX, maxX, minY, maxY) = (points.Min(point => point.X), points.Max(point => point.X), points.Min(point => point.Y), points.Max(point => point.Y));
            var about = covers.Where(cover => cover.MinX < maxX + Hair && cover.MaxX > minX - Hair && cover.MinY < maxY + Hair && cover.MaxY > minY - Hair).ToArray();
            var centre = new Point2D(points.Average(point => point.X), points.Average(point => point.Y));
            var pieces = new List<(List<Point2D> Points, Seen Seen)>();
            for (var at = 0; at < points.Count - (isClosed ? 0 : 1); at++)
            {
                var (one, other) = (points[at], points[(at + 1) % points.Count]);
                var (dx, dy) = (other.X - one.X, other.Y - one.Y);
                var length = Math.Sqrt(dx * dx + dy * dy);
                if (length < Hair) continue;
                Point2D On(double cut) => new Point2D(one.X + dx * cut, one.Y + dy * cut);
                var cuts = new List<double> { 0, 1 };
                foreach (var cover in about)
                {
                    // Where the line, or the face, slopes one goes through the other: from there on it is at its other side.
                    var (first, last) = (cover.Near(one) - near(one), cover.Near(other) - near(other));
                    if (first * last < 0 && Math.Min(Math.Abs(first), Math.Abs(last)) > 1e-3) cuts.Add(first / (first - last));
                    for (var side = 0; side < cover.Outline.Count; side++)
                    {
                        var (from, to) = (cover.Outline[side], cover.Outline[(side + 1) % cover.Outline.Count]);
                        var (ex, ey) = (to.X - from.X, to.Y - from.Y);
                        var cross = dx * ey - dy * ex;
                        if (Math.Abs(cross) > 1e-12)
                        {
                            var (here, there) = (((from.X - one.X) * ey - (from.Y - one.Y) * ex) / cross, ((from.X - one.X) * dy - (from.Y - one.Y) * dx) / cross);
                            if (here > 0 && here < 1 && there > -1e-9 && there < 1 + 1e-9) cuts.Add(here);
                        }
                        else if (Math.Abs((from.X - one.X) * dy - (from.Y - one.Y) * dx) < Hair * length) // along the same line
                            cuts.AddRange(new[] { from, to }.Select(end => ((end.X - one.X) * dx + (end.Y - one.Y) * dy) / (length * length)).Where(cut => cut > 0 && cut < 1));
                    }
                }

                var places = cuts.OrderBy(cut => cut).ToList();
                var goesOn = false; // the last stretch is of this same side
                for (var part = 0; part + 1 < places.Count; part++)
                {
                    if ((places[part + 1] - places[part]) * length < Hair) continue;
                    var middle = On((places[part] + places[part + 1]) / 2);
                    var depth = near(middle);
                    var seen = IsHidden(middle, dy / length, -dx / length, depth, about) ? Seen.Hidden : isClosed && IsJoined(middle, depth) ? Seen.Joined : Seen.Yes;
                    var (from, to) = (On(places[part]), On(places[part + 1]));
                    if (pieces.Count == 0 || pieces[^1].Seen != seen || Math.Abs(pieces[^1].Points[^1].X - from.X) + Math.Abs(pieces[^1].Points[^1].Y - from.Y) > 1e-4)
                    {
                        pieces.Add((new List<Point2D> { from, to }, seen));
                        goesOn = true;
                    }
                    else if (goesOn) pieces[^1].Points[^1] = to;
                    else
                    {
                        pieces[^1].Points.Add(to);
                        goesOn = true;
                    }
                }

                // Just out of its own face there is the other half of the piece, at the same depth.
                bool IsJoined(Point2D middle, double depth)
                {
                    var (nx, ny) = (dy / length, -dx / length);
                    if ((centre.X - middle.X) * nx + (centre.Y - middle.Y) * ny > 0) (nx, ny) = (-nx, -ny);
                    var past = new Point2D(middle.X + nx * 1e-3, middle.Y + ny * 1e-3);
                    return about.Any(cover => cover.Body == body && cover.Has(past) && Math.Abs(cover.Near(past) - depth) < 1e-4);
                }
            }

            if (pieces.Count == 0) return Array.Empty<SteelColumnShape>();
            if (isClosed && pieces.Count == 1) return pieces[0].Seen == Seen.Joined ? Array.Empty<SteelColumnShape>() : new[] { new SteelColumnShape(kind, points, true, pieces[0].Seen == Seen.Hidden) };
            if (isClosed && pieces[0].Seen == pieces[^1].Seen)
            {
                // The outline starts in the middle of a stretch.
                pieces[^1].Points.AddRange(pieces[0].Points.Skip(1));
                pieces.RemoveAt(0);
            }

            return pieces.Where(piece => piece.Seen != Seen.Joined).Select(piece => new SteelColumnShape(kind, piece.Points, false, piece.Seen == Seen.Hidden)).ToArray();
        }

        // Two equal shapes, one behind the other, are one of the drawing; if one of the two is seen, it is seen.
        private static IReadOnlyList<SteelColumnShape> Once(IEnumerable<SteelColumnShape> shapes) => shapes.GroupBy(KeyOf).Select(same => same.OrderBy(shape => shape.IsHidden).First()).ToArray();

        private static string KeyOf(SteelColumnShape shape)
        {
            string At(Point2D point) => Math.Round(point.X, 4).ToString(System.Globalization.CultureInfo.InvariantCulture) + "," + Math.Round(point.Y, 4).ToString(System.Globalization.CultureInfo.InvariantCulture);
            var points = shape.Points.Select(At).ToArray();
            var ordered = shape.IsClosed ? points.OrderBy(point => point, StringComparer.Ordinal).ToArray() : string.CompareOrdinal(points[0], points[^1]) > 0 ? points.Reverse().ToArray() : points;
            return (int)shape.Kind + "|" + shape.IsClosed + "|" + Math.Round(shape.Radius, 4).ToString(System.Globalization.CultureInfo.InvariantCulture) + "|" + string.Join(" ", ordered);
        }
    }
}
