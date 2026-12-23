using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Geometry;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Application.Systems.SteelColumns;
using RackCad.Domain.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelColumns;

namespace RackCad.Application.Systems.SteelFrames
{
    /// <summary>How much of the two pieces the pictures of a joint show: down from the bottom of the beam, up from its top, and out of the column.</summary>
    public sealed record SteelFrameNear(double Down, double Up, double Out)
    {
        /// <summary>What two pictures side by side have to show to be of the same place.</summary>
        internal SteelFrameNear And(SteelFrameNear other) => new SteelFrameNear(Math.Max(Down, other.Down), Math.Max(Up, other.Up), Math.Max(Out, other.Out));
    }

    /// <summary>What an area of the picture of the holes is of.</summary>
    public enum SteelFrameAreaKind
    {
        Column = 0,
        ColumnPlate,
        Beam,
        BeamPlate,
    }

    /// <summary>A rectangle of the picture of the holes; a dashed one is only an outline.</summary>
    public sealed record SteelFrameArea(SteelFrameAreaKind Kind, double MinX, double MinY, double MaxX, double MaxY, bool IsDashed = false);

    /// <summary>The holes of the two pieces of a joint one over the other, looked at from the beam, from the front or from over it.</summary>
    public sealed record SteelFrameHolesPicture(SteelFramePlane Plane, IReadOnlyList<SteelFrameArea> Areas, IReadOnlyList<(Point2D Middle, double Diameter, bool IsOfBeam, bool IsOfColumn)> Holes, string BeamText, string ColumnText)
    {
        /// <summary>Every hole of one is in front of the one of the other.</summary>
        public bool AreTogether => Holes.Count > 0 && Holes.All(hole => hole.IsOfBeam && hole.IsOfColumn);
    }

    /// <summary>
    /// I-88: what the page shows of a frame, whole or near, with the lines of <see cref="SteelFrameViews"/>. The drawing only has the three views. Everything is measured in the frame.
    /// </summary>
    public static class SteelFrameDetails
    {
        private static readonly IReadOnlyList<IReadOnlyList<Point2D>> NoCut = Array.Empty<IReadOnlyList<Point2D>>();

        /// <summary>How far the beam is from the column in the picture that takes them apart.</summary>
        internal const double Opened = 15;

        /// <summary>A view of the drawing.</summary>
        public static SteelColumnDetail Whole(SteelFrameParts parts, SteelColumnViewKind kind)
        {
            var eye = kind switch { SteelColumnViewKind.Frontal => SteelEye.Front, SteelColumnViewKind.LateralRight => SteelEye.FromRight, _ => SteelEye.Top };
            var pieces = kind == SteelColumnViewKind.Planta ? SteelFrameViews.OfPlan(parts) : parts.Pieces;
            return new SteelColumnDetail(SteelFrameViews.Build(parts, kind).Shapes, null, SteelColumnIsometric.Flat(pieces, eye));
        }

        /// <summary>The frame in three dimensions.</summary>
        public static IReadOnlyList<SteelColumnSolidFace> Solid(SteelFrameParts parts) => SteelColumnIsometric.Paint(parts.Pieces.ToArray(), SteelEye.From(0.42, 0.22, 0.88));

        // ------------------------------------------------------------------ a joint, near

        /// <summary>What there is to see of a joint.</summary>
        public static SteelFrameNear NearOf(SteelFrameParts parts, SteelFramePlacedSide side)
        {
            var pieces = side.Pieces.Where(piece => IsOfJoint(side, piece) && piece.Kind is not (SteelColumnPieceKind.Profile or SteelColumnPieceKind.Stiffener or SteelColumnPieceKind.Cap)).ToArray();
            var ends = parts.BeamPieces.Where(piece => piece.Kind != SteelColumnPieceKind.Profile && Points(piece).All(point => side.Towards * (point.X - side.Tip) < 40)).ToArray();
            var all = pieces.Concat(ends).SelectMany(Points).ToArray();
            var joint = new SteelFrameJoint(parts, side);
            var holes = joint.Beam == SteelFrameUnion.None || side.IsOver || joint.Shown is not { } pair || pair.Plane == SteelFramePlane.Face ? 0 : pair.Beam.Select(hole => hole.Along).DefaultIfEmpty(0).Max();
            var away = side.IsOver ? Math.Max(side.Half + Math.Max(0, side.Overhang), all.Select(point => side.Towards * (point.X - side.Axis)).DefaultIfEmpty(0).Max()) - side.Half : all.Select(point => side.Towards * (point.X - side.Inner)).DefaultIfEmpty(0).Max();
            return new SteelFrameNear(Math.Max(0, parts.Bottom - all.Select(point => point.Y).DefaultIfEmpty(parts.Bottom).Min()) + (side.IsOver ? 14 : 9), Math.Max(0, all.Select(point => point.Y).DefaultIfEmpty(parts.Top).Max() - parts.Top) + 7,
                Math.Min(Math.Max(26, Math.Max(away, holes) + 13), parts.SpanOfFaces / 2));
        }

        /// <summary>What there is to see of a joint before and after a proposal, so both pictures show the same.</summary>
        public static SteelFrameNear NearOf(SteelFrameParts before, SteelFrameParts after, bool isRight) => NearOf(before, before.SideAt(isRight)).And(NearOf(after, after.SideAt(isRight)));

        private static IEnumerable<SteelPoint> Points(SteelColumnPiece piece) => piece.Base.Concat(piece.Base.Select(point => point + piece.Along));

        // All but what is at the foot, and the beams of the pages of the columns, which are not in the frame.
        private static bool IsOfJoint(SteelFramePlacedSide side, SteelColumnPiece piece) => piece.Kind switch
        {
            SteelColumnPieceKind.BasePlate or SteelColumnPieceKind.Grout or SteelColumnPieceKind.Washer or SteelColumnPieceKind.Nut or SteelColumnPieceKind.Rod or SteelColumnPieceKind.Gusset => false,
            SteelColumnPieceKind.Profile or SteelColumnPieceKind.Stiffener => true,
            SteelColumnPieceKind.Cap or SteelColumnPieceKind.CapGusset => side.IsOver,
            _ => !side.IsOver && piece.Of == side.Arrival,
        };

        // The stretch of the column by the joint, with everything of it that is there whole.
        private static (IReadOnlyList<SteelColumnPiece> Pieces, double From, double To) ColumnOf(SteelFrameParts parts, SteelFramePlacedSide side, SteelFrameNear near)
        {
            var (from, to) = (Math.Max(parts.Bottom - near.Down, side.Parts.ProfileStart), Math.Min(parts.Top + near.Up, side.Parts.ProfileEnd));
            bool IsIn(SteelColumnPiece piece) => IsOfJoint(side, piece) || piece.Kind is not (SteelColumnPieceKind.BasePlate or SteelColumnPieceKind.Grout or SteelColumnPieceKind.Washer or SteelColumnPieceKind.Nut or SteelColumnPieceKind.Rod or SteelColumnPieceKind.Gusset);
            return (side.Pieces.Where(piece => piece.Kind == SteelColumnPieceKind.Profile || IsIn(piece) && Points(piece).All(point => point.Y > from - 1e-6 && point.Y < to + (piece.Kind == SteelColumnPieceKind.Cap ? 4 : 1e-6))).Select(piece =>
                piece.Kind != SteelColumnPieceKind.Profile ? piece : piece with
                {
                    Base = piece.Base.Select(point => point with { Y = from }).ToArray(), Along = new SteelPoint(0, to - from, 0),
                    Drills = piece.Drills.Where(drill => drill.Middle.Y - drill.Height / 2 > from && drill.Middle.Y + drill.Height / 2 < to).ToArray(),
                }).ToArray(), from, to);
        }

        // The end of the beam by the joint, up to where the picture goes.
        private static (IReadOnlyList<SteelColumnPiece> Pieces, double X) BeamOf(SteelFrameParts parts, SteelFramePlacedSide side, SteelFrameNear near)
        {
            var end = side.Inner + side.Towards * near.Out;
            bool IsIn(double x) => side.Towards * (end - x) > -1e-6;
            return (parts.BeamPieces.Where(piece => piece.Kind == SteelColumnPieceKind.Profile || Points(piece).All(point => IsIn(point.X))).Select(piece => piece.Kind != SteelColumnPieceKind.Profile ? piece : piece with
            {
                Base = piece.Base.Select(point => IsIn(point.X) ? point : point with { X = end }).ToArray(), Along = IsIn(piece.Base[0].X + piece.Along.X) && IsIn(piece.Base[0].X) ? piece.Along : ShortOf(piece, end, IsIn),
                Drills = piece.Drills.Where(drill => IsIn(drill.Middle.X + side.Towards * drill.Width / 2)).ToArray(),
            }).ToArray(), end);
        }

        // A solid carried along the beam ends where the picture does; one carried across it is as wide as it was.
        private static SteelPoint ShortOf(SteelColumnPiece piece, double end, Func<double, bool> isIn) =>
            Math.Abs(piece.Along.X) < 1e-9 ? piece.Along : isIn(piece.Base[0].X) ? piece.Along with { X = end - piece.Base[0].X } : piece.Along with { X = piece.Base[0].X + piece.Along.X - end };

        /// <summary>A joint from the front, with a stretch of its column and of the beam; what the other frame does not have is marked.</summary>
        public static SteelColumnDetail Joint(SteelFrameParts parts, SteelFramePlacedSide side, SteelFrameNear near, SteelFrameParts other = null, SteelColumnMark mark = SteelColumnMark.None)
        {
            var (column, from, to) = ColumnOf(parts, side, near);
            var (beam, end) = BeamOf(parts, side, near);
            var pieces = Marked(parts, side, column.Concat(beam).ToArray(), other, mark);
            // Where they are cut there is no edge: a mark says they go on.
            var (isDown, isUp, isAway) = (from > side.Parts.ProfileStart + 1e-6, to < side.Parts.ProfileEnd - 1e-6, side.Towards * (parts.SideAt(!side.IsRight).Tip - end) > 1e-6);
            bool IsBreak(Point2D one, Point2D next) => (isAway && Is(one.X, end) && Is(next.X, end)) || (isDown && Is(one.Y, from) && Is(next.Y, from)) || (isUp && Is(one.Y, to) && Is(next.Y, to));
            return new SteelColumnDetail(SteelColumnViews.Whole(SteelEye.Front, pieces, NoCut).SelectMany(shape => Without(shape, IsBreak)).ToArray(), null, SteelColumnIsometric.Flat(pieces, SteelEye.Front))
            {
                From = from, To = to, Left = side.Axis - side.Half, Right = side.Axis + side.Half, GoesOnDown = isDown, GoesOnUp = isUp, BeamGoesOn = isAway ? (end, parts.Bottom, parts.Top) : null,
            };
        }

        private static bool Is(double one, double other) => Math.Abs(one - other) < 1e-6;

        // A line, or an outline, without some of its sides.
        private static IEnumerable<SteelColumnShape> Without(SteelColumnShape shape, Func<Point2D, Point2D, bool> isOut)
        {
            var points = shape.Points;
            var sides = Enumerable.Range(0, shape.IsCircle || points.Count < 2 ? 0 : points.Count - (shape.IsClosed ? 0 : 1)).Select(at => (points[at], points[(at + 1) % points.Count])).ToArray();
            if (shape.Kind != SteelColumnShapeKind.Profile || !sides.Any(side => isOut(side.Item1, side.Item2)))
            {
                yield return shape;
                yield break;
            }

            // An outline starts after one of the sides that go.
            var first = shape.IsClosed ? Array.FindIndex(sides, side => isOut(side.Item1, side.Item2)) + 1 : 0;
            var line = new List<Point2D>();
            foreach (var (one, other) in sides.Skip(first).Concat(sides.Take(first)))
            {
                if (isOut(one, other))
                {
                    if (line.Count > 1) yield return shape with { Points = line.ToArray(), IsClosed = false };
                    line = new List<Point2D>();
                    continue;
                }

                if (line.Count == 0) line.Add(one);
                line.Add(other);
            }

            if (line.Count > 1) yield return shape with { Points = line.ToArray(), IsClosed = false };
        }

        /// <summary>A joint in three dimensions with the beam away from the column, so what each of them has is seen; what the other frame does not have is marked.</summary>
        public static IReadOnlyList<SteelColumnSolidFace> JointApart(SteelFrameParts parts, SteelFramePlacedSide side, SteelFrameNear near, SteelFrameParts other = null, SteelColumnMark mark = SteelColumnMark.None)
        {
            var away = side.IsOver ? new SteelPoint(0, Opened, 0) : new SteelPoint(side.Towards * Opened, 0, 0);
            var (column, beam) = (ColumnOf(parts, side, near).Pieces, BeamOf(parts, side, near).Pieces);
            var marked = Marked(parts, side, column.Concat(beam).ToArray(), other, mark);
            // What fills the room over the beam is only there with both together.
            return SteelColumnIsometric.Paint(marked.Take(column.Count).Where(piece => piece.Kind != SteelColumnPieceKind.Shim).Concat(marked.Skip(column.Count).Select(piece => SteelFrameParts.Moved(piece, away))).ToArray(),
                SteelEye.From(side.Towards * 0.62, 0.3, 0.72));
        }

        // ------------------------------------------------------------------ what is not in the other

        private static bool Near(double one, double other) => Math.Abs(one - other) <= SteelFramePieces.Still;

        private static bool Near(SteelPoint one, SteelPoint other) => Near(one.X, other.X) && Near(one.Y, other.Y) && Near(one.Z, other.Z);

        // The pieces with a mark on the ones, and on the holes, the other frame does not have in the same place. The beam sets the height: with the clear height the whole joint goes up or down.
        private static IReadOnlyList<SteelColumnPiece> Marked(SteelFrameParts parts, SteelFramePlacedSide side, IReadOnlyList<SteelColumnPiece> pieces, SteelFrameParts other, SteelColumnMark mark)
        {
            if (other == null || mark == SteelColumnMark.None) return pieces;
            var by = new SteelPoint(parts.SideAt(side.IsRight).Axis - other.SideAt(side.IsRight).Axis, parts.Top - other.Top, 0);
            var others = other.SideAt(side.IsRight).Pieces.Concat(other.BeamPieces).Select(piece => SteelFrameParts.Moved(piece, by)).ToArray();
            (SteelColumnPieceKind Kind, SteelPoint From, SteelPoint To) RoomOf(SteelColumnPiece piece)
            {
                var points = Points(piece).ToArray();
                return (piece.Kind, new SteelPoint(points.Min(point => point.X), points.Min(point => point.Y), points.Min(point => point.Z)), new SteelPoint(points.Max(point => point.X), points.Max(point => point.Y), points.Max(point => point.Z)));
            }

            var had = others.Where(piece => piece.Kind != SteelColumnPieceKind.Profile).Select(RoomOf).ToArray();
            bool Had(SteelColumnPiece piece) { var room = RoomOf(piece); return had.Any(one => one.Kind == room.Kind && Near(one.From, room.From) && Near(one.To, room.To)); }
            var drills = others.SelectMany(piece => piece.Drills).ToArray();
            return pieces.Select(piece => piece.Kind != SteelColumnPieceKind.Profile && !Had(piece) ? piece with { Mark = mark }
                : piece.Drills.Count == 0 ? piece : piece with { Drills = piece.Drills.Select(drill => drills.Any(one => Near(one.Middle, drill.Middle) && Near(one.Width, drill.Width)) ? drill : drill with { Mark = mark }).ToArray() }).ToArray();
        }

        // ------------------------------------------------------------------ the holes, and from over the joint

        /// <summary>The holes of both pieces one over the other, in the plane that says the most of the joint; null when none of the two has any place for them.</summary>
        public static SteelFrameHolesPicture HolesOf(SteelFrameJoint joint)
        {
            if (joint.Shown is not { } pair) return null;
            var (parts, side, beam) = (joint.Frame, joint.Side, joint.Frame.Beam);
            var section = beam.Section;
            var areas = new List<SteelFrameArea>();
            // On the side of the column it is seen from the beam: the front is at the left of the one of column A. The other planes go out of the column as in the front view.
            var isFace = pair.Plane == SteelFramePlane.Face;
            Point2D On(SteelFrameHole hole) => isFace ? new Point2D(-side.Towards * hole.Across, -hole.Along) : new Point2D(side.Towards * hole.Along, -hole.Across);
            void Area(SteelFrameAreaKind kind, double x0, double x1, double y0, double y1, bool isDashed = false)
            {
                var (one, other) = ((isFace ? -1 : 1) * side.Towards * x0, (isFace ? -1 : 1) * side.Towards * x1);
                areas.Add(new SteelFrameArea(kind, Math.Min(one, other), Math.Min(y0, y1), Math.Max(one, other), Math.Max(y0, y1), isDashed));
            }

            var holes = pair.Beam.Concat(pair.Column).ToArray();
            var far = Math.Max(holes.Select(hole => hole.Along).DefaultIfEmpty(0).Max(), side.IsOver ? side.Half : 0) + 5;
            switch (pair.Plane)
            {
                case SteelFramePlane.Face:
                    var room = side.Section.Room(side.Face);
                    var (low, high) = (Math.Min(-section.Height, -holes.Select(hole => hole.Along).DefaultIfEmpty(0).Max()) - 5, Math.Max(3, Math.Min(6, side.Above)));
                    Area(SteelFrameAreaKind.Column, room.Box.MinZ + side.Shift, room.Box.MaxZ + side.Shift, low, high);
                    if (beam.PlateAt(side.IsRight) is { } plate) Area(SteelFrameAreaKind.BeamPlate, plate.Box.MinZ, plate.Box.MaxZ, plate.Box.MinY, plate.Box.MaxY);
                    foreach (var angle in beam.AnglesAt(side.IsRight)) Area(SteelFrameAreaKind.BeamPlate, angle.Outline.Min(point => point.Y), angle.Outline.Max(point => point.Y), angle.MinY, angle.MaxY);
                    foreach (var box in section.Boxes.Where(box => box.Part != SteelBeamSectionPart.Bore)) Area(SteelFrameAreaKind.Beam, box.MinZ, box.MaxZ, box.MinY, box.MaxY, true);
                    break;
                case SteelFramePlane.Web:
                    Area(SteelFrameAreaKind.Column, -3, 0, -section.Height - 3, 3);
                    Area(SteelFrameAreaKind.Beam, side.Gap, far, -section.Height, 0);
                    foreach (var y in new[] { -section.FlangeThickness, -section.Height + section.FlangeThickness }) Area(SteelFrameAreaKind.Beam, side.Gap, far, y, y, true);
                    if (side.Placed is { Arrival.Tab: { } tab } ofTab) Area(SteelFrameAreaKind.ColumnPlate, 0, tab.Width, ofTab.TabTop - parts.Top - tab.Height, ofTab.TabTop - parts.Top);
                    break;
                case SteelFramePlane.Cap:
                    var cap = side.Parts.Column.Content.Cap;
                    if (cap != null) Area(SteelFrameAreaKind.ColumnPlate, side.Towards * cap.MoveX - cap.Width / 2, side.Towards * cap.MoveX + cap.Width / 2, -cap.MoveZ - cap.Depth / 2, -cap.MoveZ + cap.Depth / 2);
                    var back = side.IsOver ? -side.Half - side.Overhang : side.Half;
                    if (beam.PlateAt(side.IsRight) is { Kind: SteelBeamEndKind.BearingPlate } bearing)
                    {
                        double Out(double x) => side.Towards * (parts.Left.Tip + x - side.Axis);
                        Area(SteelFrameAreaKind.BeamPlate, Out(bearing.Box.MinX), Out(bearing.Box.MaxX), -bearing.Box.MinZ, -bearing.Box.MaxZ);
                    }

                    if (side.IsOver) Area(SteelFrameAreaKind.Beam, back, Math.Max(far, (cap?.Width ?? 0) / 2 + 4), -section.FlangeWidth / 2, section.FlangeWidth / 2);
                    foreach (var box in side.Section.Boxes.Where(box => box.Part != SteelBeamSectionPart.Bore)) Area(SteelFrameAreaKind.Column, side.Towards * box.MinX, side.Towards * box.MaxX, -box.MinZ, -box.MaxZ, true);
                    break;
                default:
                    Area(SteelFrameAreaKind.Column, -3, 0, -side.Section.Deep / 2, side.Section.Deep / 2);
                    if (joint.Beam != SteelFrameUnion.None || pair.Column.Count > 0) Area(SteelFrameAreaKind.Beam, side.Gap, far, -section.FlangeWidth / 2, section.FlangeWidth / 2);
                    if (side.Placed is { } placed && SizeOf(placed) is var (reach, wide)) Area(SteelFrameAreaKind.ColumnPlate, 0, reach, -wide / 2, wide / 2);
                    break;
            }

            return new SteelFrameHolesPicture(pair.Plane, areas, pair.Beam.Select(hole => (On(hole), hole.Diameter, true, pair.IsMet(hole))).Concat(pair.Column.Where(hole => !pair.Beam.Any(hole.Meets)).Select(hole => (On(hole), hole.Diameter, false, true))).ToArray(),
                Said(pair, pair.Beam), Said(pair, pair.Column));
        }

        // How far out what the beam rests on goes, and how wide it is.
        private static (double Reach, double Wide)? SizeOf(SteelColumnPlacedArrival placed) => placed.Arrival switch
        {
            { FlangePlates: { } plates } => (plates.Reach, plates.Width), { Bracket: { } bracket } => (bracket.Reach, bracket.Width), { Seat: { } seat } => (placed.Legs?.Out ?? 0, seat.Length), _ => null,
        };

        private static string Said(SteelFrameHolePair pair, IReadOnlyList<SteelFrameHole> holes)
        {
            if (holes.Count == 0) return "ninguno";
            var gage = holes.Max(hole => hole.Across) - holes.Min(hole => hole.Across);
            return holes.Count + (holes.Count == 1 ? " barreno Ø " : " barrenos Ø ") + SteelBeamNumbers.Inches(holes[0].Diameter) + (pair.Plane != SteelFramePlane.Web && gage > 0.1 ? ", gramil " + SteelBeamNumbers.Inches(Math.Round(gage * 16) / 16) : string.Empty);
        }

        /// <summary>The joint has something flat that is bolted from over or under it.</summary>
        public static bool HasTop(SteelFrameJoint joint) => joint.Beam is SteelFrameUnion.Flanges or SteelFrameUnion.Rest or SteelFrameUnion.Over;

        /// <summary>
        /// The flat piece the beam is bolted to, from the top: the upper plate, the seat, the bracket or the cap, with the column cut over it and the beam dashed. Null in the joints
        /// without one.
        /// </summary>
        public static SteelColumnDetail JointTop(SteelFrameJoint joint)
        {
            if (!HasTop(joint)) return null;
            var (parts, side, eye, beam) = (joint.Frame, joint.Side, SteelEye.Top, joint.Frame.Beam.Section);
            var pieces = side.Pieces.Where(piece => side.IsOver ? piece.Kind == SteelColumnPieceKind.Cap
                : piece.Of == side.Arrival && (piece.Kind == SteelColumnPieceKind.FlangePlate ? piece.Base[0].Y > parts.Top - 1e-6 : piece.Kind is SteelColumnPieceKind.Seat or SteelColumnPieceKind.SeatStiffener or SteelColumnPieceKind.Bracket or SteelColumnPieceKind.Rib)).ToArray();
            if (pieces.Length == 0) return null;
            Point2D On(double x, double z) => new Point2D(side.Axis + x, -z - side.Shift);
            // The column ends under its cap.
            var contour = side.Section.Contour().Select(points => new SteelColumnShape(SteelColumnShapeKind.Profile, points.Select(point => On(point.X, point.Y)).ToArray(), true, side.IsOver)).ToArray();
            var cut = side.IsOver ? NoCut : side.Section.Boxes.Where(box => box.Part != SteelBeamSectionPart.Bore).Select(box => (IReadOnlyList<Point2D>)new[] { On(box.MinX, box.MinZ), On(box.MaxX, box.MinZ), On(box.MaxX, box.MaxZ), On(box.MinX, box.MaxZ) }).ToArray();
            var plate = pieces.SelectMany(Points).Select(point => side.Towards * (point.X - side.Inner)).Append(0).Max();
            var (start, end) = (side.Tip, side.Inner + side.Towards * (plate + (side.IsOver ? 3 : 4)));
            SteelColumnShape Strip(double z0, double z1) => new SteelColumnShape(SteelColumnShapeKind.Profile, new[] { new Point2D(start, -z0), new Point2D(end, -z0), new Point2D(end, -z1), new Point2D(start, -z1) }, true, true);
            var others = new List<SteelColumnShape> { Strip(-beam.Width / 2, beam.Width / 2), Strip(-beam.WebThickness / 2, beam.WebThickness / 2) };
            if (side.IsOver) others.AddRange(contour);
            if (side.IsOver && parts.Beam.PlateAt(side.IsRight) is { } bearing)
            {
                var (x0, x1, z0, z1) = (parts.Left.Tip + bearing.Box.MinX, parts.Left.Tip + bearing.Box.MaxX, bearing.Box.MinZ, bearing.Box.MaxZ);
                others.Add(new SteelColumnShape(SteelColumnShapeKind.Plate, new[] { new Point2D(x0, -z0), new Point2D(x1, -z0), new Point2D(x1, -z1), new Point2D(x0, -z1) }, true, true));
            }

            // Only what is seen: what is under the plate is in the other pictures.
            var shapes = (side.IsOver ? Array.Empty<SteelColumnShape>() : contour).Concat(SteelColumnViews.Whole(eye, pieces, cut).Where(shape => !shape.IsHidden)).ToArray();
            return new SteelColumnDetail(shapes, others, SteelColumnIsometric.Flat(pieces, eye));
        }
    }
}
