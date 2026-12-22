using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Geometry;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Application.Systems.SteelColumns;
using RackCad.Domain.Systems.SteelFrames;

namespace RackCad.Application.Systems.SteelFrames
{
    /// <summary>
    /// I-88: what the page shows of a frame, whole or near, with the lines of <see cref="SteelFrameViews"/>. The drawing only has the three views. Everything is measured in the frame, but
    /// in a picture from the side of a column, where the front of the frame is at the left of the one of column A and at the right of the one of column B.
    /// </summary>
    public static class SteelFrameDetails
    {
        private static readonly IReadOnlyList<IReadOnlyList<Point2D>> NoCut = Array.Empty<IReadOnlyList<Point2D>>();

        /// <summary>A view of the drawing.</summary>
        public static SteelColumnDetail Whole(SteelFrameParts parts, SteelColumnViewKind kind)
        {
            var eye = kind switch { SteelColumnViewKind.Frontal => SteelEye.Front, SteelColumnViewKind.LateralRight => SteelEye.FromRight, _ => SteelEye.Top };
            var pieces = kind == SteelColumnViewKind.Planta ? SteelFrameViews.OfPlan(parts) : parts.Pieces;
            return new SteelColumnDetail(SteelFrameViews.Build(parts, kind).Shapes, null, SteelColumnIsometric.Flat(pieces, eye));
        }

        /// <summary>The frame in three dimensions.</summary>
        public static IReadOnlyList<SteelColumnSolidFace> Solid(SteelFrameParts parts) => SteelColumnIsometric.Paint(parts.Pieces.ToArray(), SteelEye.From(0.42, 0.22, 0.88));

        /// <summary>A column alone, from the front, with what its joint puts on it.</summary>
        public static SteelColumnDetail Column(SteelFramePlacedSide side) => Alone(side.Pieces);

        /// <summary>The beam alone, from the front, with what is at its ends.</summary>
        public static SteelColumnDetail Beam(SteelFrameParts parts) => Alone(parts.BeamPieces.Where(piece => piece.Kind != SteelColumnPieceKind.Shim).ToArray());

        private static SteelColumnDetail Alone(IReadOnlyList<SteelColumnPiece> pieces) =>
            new SteelColumnDetail(SteelColumnViews.Whole(SteelEye.Front, pieces, NoCut), null, SteelColumnIsometric.Flat(pieces, SteelEye.Front));

        // ------------------------------------------------------------------ a joint, near

        /// <summary>From where to where what the joint has goes.</summary>
        public static (double From, double To) HeightOf(SteelFrameParts parts, SteelFramePlacedSide side)
        {
            var (joint, top, bottom) = (side.Joint, parts.Top, parts.Top - parts.Beam.Section.Height);
            var angle = joint.Seat?.HasTopAngle == true || joint.Bracket?.HasTopAngle == true ? SteelColumnParts.TopAngleLeg : 0;
            if (joint.EndPlate is { } plate) return (top + plate.Above - side.EndPlate.Height, top + plate.Above);
            if (joint.FlangePlates is { } plates) return (bottom - plates.Thickness, top + plates.Shim + plates.Thickness);
            if (joint.Seat != null) return (bottom - LegUp(side), top + angle);
            if (joint.Bracket is { } bracket) return (bottom - bracket.Thickness - bracket.RibHeight, top + angle);
            return joint.Over is { } over ? (side.Height - over.CapThickness - (over.CapGusset?.Tall ?? 0) - 5, top) : (bottom, top);
        }

        private static double LegUp(SteelFramePlacedSide side) => side.Parts.ArrivalAt(side.Arrival ?? -1)?.Legs?.Up ?? 0;

        /// <summary>How far from the face of the column the picture of a joint goes.</summary>
        internal static double ReachOf(SteelFrameParts parts, SteelFramePlacedSide side)
        {
            var joint = side.Joint;
            var reach = joint.EndPlate?.Haunch is { } haunch ? haunch.Along + 16 : joint.Bracket is { } bracket ? bracket.Reach + 16 : joint.FlangePlates is { } plates ? SteelFrameJoints.LengthOf(plates) + 14
                : joint.Over is { } over ? Math.Max(20, over.CapAlong.Value / 2 - side.Half + 16) : 0;
            return Math.Min(joint.Over != null ? reach : Math.Max(30, reach), parts.SpanOfFaces);
        }

        private static bool IsOfJoint(SteelFramePlacedSide side, SteelColumnPiece piece) => piece.Kind switch
        {
            SteelColumnPieceKind.BasePlate or SteelColumnPieceKind.Grout or SteelColumnPieceKind.Washer or SteelColumnPieceKind.Nut or SteelColumnPieceKind.Rod => false,
            SteelColumnPieceKind.Gusset => piece.Of < 0, // the ones under the cap
            SteelColumnPieceKind.Profile or SteelColumnPieceKind.Stiffener or SteelColumnPieceKind.Cap => true,
            _ => piece.Of == side.Arrival,
        };

        // The stretch of the column by the joint, and what is on it there.
        private static (IReadOnlyList<SteelColumnPiece> Pieces, double From, double To) ColumnOf(SteelFrameParts parts, SteelFramePlacedSide side)
        {
            var (low, high) = HeightOf(parts, side);
            var (from, to) = (Math.Max(low - 9, side.Parts.ProfileStart), Math.Min(high + 9, side.Parts.ProfileEnd));
            var isEnd = high + 9 >= side.Parts.ProfileEnd;
            return (side.Pieces.Where(piece => IsOfJoint(side, piece) && (piece.Kind != SteelColumnPieceKind.Cap || isEnd) && (piece.Kind != SteelColumnPieceKind.Stiffener || (piece.Base[0].Y > from && piece.Base[0].Y < to))).Select(piece =>
                piece.Kind != SteelColumnPieceKind.Profile ? piece : piece with
                {
                    Base = piece.Base.Select(point => point with { Y = from }).ToArray(), Along = new SteelPoint(0, to - from, 0),
                    Drills = piece.Drills.Where(drill => drill.Middle.Y - drill.Height / 2 > from && drill.Middle.Y + drill.Height / 2 < to).ToArray(),
                }).ToArray(), from, to);
        }

        // The end of the beam by the joint, up to where the picture goes.
        private static (IReadOnlyList<SteelColumnPiece> Pieces, double X) BeamOf(SteelFrameParts parts, SteelFramePlacedSide side)
        {
            var end = side.Face + side.Towards * ReachOf(parts, side);
            bool IsIn(double x) => side.Towards * (end - x) > -1e-6;
            return (parts.BeamPieces.Where(piece => piece.Kind == SteelColumnPieceKind.Profile || piece.Base.All(point => IsIn(point.X) && IsIn(point.X + piece.Along.X))).Select(piece => piece.Kind != SteelColumnPieceKind.Profile ? piece : piece with
            {
                Base = piece.Base.Select(point => IsIn(point.X) ? point : point with { X = end }).ToArray(), Drills = piece.Drills.Where(drill => IsIn(drill.Middle.X + side.Towards * drill.Width / 2)).ToArray(),
            }).ToArray(), end);
        }

        /// <summary>A joint from the front, with a stretch of its column and of the beam.</summary>
        public static SteelColumnDetail Joint(SteelFrameParts parts, SteelFramePlacedSide side)
        {
            var (column, from, to) = ColumnOf(parts, side);
            var (beam, end) = BeamOf(parts, side);
            var pieces = column.Concat(beam).ToArray();
            // Where they are cut there is no edge: a mark says they go on.
            var (isDown, isUp, isAway) = (from > side.Parts.ProfileStart + 1e-6, to < side.Parts.ProfileEnd - 1e-6, side.Towards * (parts.SideAt(!side.IsRight).Tip - end) > 1e-6);
            bool IsBreak(Point2D one, Point2D other) => (isAway && Is(one.X, end) && Is(other.X, end)) || (isDown && Is(one.Y, from) && Is(other.Y, from)) || (isUp && Is(one.Y, to) && Is(other.Y, to));
            return new SteelColumnDetail(SteelColumnViews.Whole(SteelEye.Front, pieces, NoCut).SelectMany(shape => Without(shape, IsBreak)).ToArray(), null, SteelColumnIsometric.Flat(pieces, SteelEye.Front))
            {
                From = from, To = to, Left = side.Axis - side.Half, Right = side.Axis + side.Half, GoesOnDown = isDown, GoesOnUp = isUp,
                BeamGoesOn = isAway ? (end, parts.Top - parts.Beam.Section.Height, parts.Top) : null,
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

        /// <summary>The column of a joint from where the beam comes: with the plate or the angles the beam has there, and the beam itself, dashed. One that goes over the column is cut.</summary>
        public static SteelColumnDetail JointFace(SteelFrameParts parts, SteelFramePlacedSide side)
        {
            var (column, from, to) = ColumnOf(parts, side);
            var over = side.Joint.Over != null;
            var ends = BeamOf(parts, side).Pieces;
            var pieces = column.Concat(over ? ends : ends.Where(piece => piece.Kind == SteelColumnPieceKind.Plate || (piece.Kind == SteelColumnPieceKind.Seat && side.Joint.Angles != null))).ToArray();
            var eye = side.IsRight ? SteelEye.At(Domain.Systems.SteelColumns.SteelColumnFace.Left) : SteelEye.FromRight;
            var (isDown, isUp) = (from > side.Parts.ProfileStart + 1e-6, to < side.Parts.ProfileEnd - 1e-6);
            bool IsBreak(Point2D one, Point2D other) => (isDown && Is(one.Y, from) && Is(other.Y, from)) || (isUp && Is(one.Y, to) && Is(other.Y, to));
            var beam = new List<SteelColumnShape>();
            if (!over)
            {
                // The section of the beam, and the plate of its haunch.
                SteelColumnShape Dashed(double z0, double z1, double y0, double y1) =>
                    new SteelColumnShape(SteelColumnShapeKind.Profile, new[] { new Point2D(z0, y0), new Point2D(z1, y0), new Point2D(z1, y1), new Point2D(z0, y1) }, true, true);
                beam.AddRange(parts.Beam.Section.Boxes.Where(box => box.Part != SteelBeamSectionPart.Bore).Select(box => Dashed(eye.OnPaper(new SteelPoint(0, 0, box.MinZ)).X, eye.OnPaper(new SteelPoint(0, 0, box.MaxZ)).X, parts.Top + box.MinY, parts.Top + box.MaxY)));
                if (side.Joint.EndPlate?.Haunch is { } haunch)
                {
                    var (y, half) = (parts.Top - parts.Beam.Section.Height - haunch.Tall, parts.Beam.Section.Width / 2);
                    beam.Add(Dashed(-half, half, y - side.EndPlate.HaunchPlateTall, y));
                }
            }

            return new SteelColumnDetail(SteelColumnViews.Whole(eye, pieces, NoCut).SelectMany(shape => Without(shape, IsBreak)).ToArray(), beam, SteelColumnIsometric.Flat(pieces, eye))
            {
                From = from, To = to, Left = -side.Section.Deep / 2, Right = side.Section.Deep / 2, GoesOnDown = isDown, GoesOnUp = isUp,
            };
        }

        /// <summary>A joint in three dimensions, from the side the beam comes from.</summary>
        public static IReadOnlyList<SteelColumnSolidFace> JointSolid(SteelFrameParts parts, SteelFramePlacedSide side) =>
            SteelColumnIsometric.Paint(ColumnOf(parts, side).Pieces.Concat(BeamOf(parts, side).Pieces).ToArray(), SteelEye.From(side.Towards * 0.55, 0.3, 0.78));

        /// <summary>The joint has something flat that is bolted from over or under it.</summary>
        public static bool HasTop(SteelFrameJoint joint) => joint.FlangePlates != null || joint.Seat != null || joint.Bracket != null || joint.Over != null;

        /// <summary>
        /// The flat piece the beam is bolted to, from the top: the upper plate, the seat, the bracket or the cap, with the column cut over it and the beam dashed. Null in the joints
        /// without one.
        /// </summary>
        public static SteelColumnDetail JointTop(SteelFrameParts parts, SteelFramePlacedSide side)
        {
            var (joint, eye, beam) = (side.Joint, SteelEye.Top, parts.Beam.Section);
            if (!HasTop(joint)) return null;
            var bottom = parts.Top - beam.Height;
            var pieces = side.Pieces.Where(piece => joint.FlangePlates != null ? piece.Kind is SteelColumnPieceKind.Tab or SteelColumnPieceKind.Cap && piece.Base[0].Y > parts.Top - 1e-6 && (piece.Kind == SteelColumnPieceKind.Tab || side.IsCapExtended)
                : joint.Over != null ? piece.Kind == SteelColumnPieceKind.Cap
                : piece.Of == side.Arrival && piece.Kind is SteelColumnPieceKind.Seat or SteelColumnPieceKind.SeatStiffener or SteelColumnPieceKind.Bracket or SteelColumnPieceKind.Rib).ToArray();
            var isUnder = joint.Over != null || side.IsCapExtended; // the column ends under the plate
            Point2D On(double x, double z) => new Point2D(side.Axis + x, -z);
            var contour = side.Section.Contour().Select(points => new SteelColumnShape(SteelColumnShapeKind.Profile, points.Select(point => On(point.X, point.Y)).ToArray(), true, isUnder)).ToArray();
            var cut = isUnder ? NoCut : side.Section.Boxes.Where(box => box.Part != SteelBeamSectionPart.Bore).Select(box => (IReadOnlyList<Point2D>)new[] { On(box.MinX, box.MinZ), On(box.MaxX, box.MinZ), On(box.MaxX, box.MaxZ), On(box.MinX, box.MaxZ) }).ToArray();
            var plate = pieces.SelectMany(piece => piece.Base.Append(piece.Base[0] + piece.Along)).Select(point => side.Towards * (point.X - side.Face)).DefaultIfEmpty(0).Max();
            var (start, end) = (side.Tip, side.Face + side.Towards * Math.Max(plate, 0) + side.Towards * (joint.Over != null ? 3 : 4));
            SteelColumnShape Strip(double z0, double z1) => new SteelColumnShape(SteelColumnShapeKind.Profile, new[] { new Point2D(start, -z0), new Point2D(end, -z0), new Point2D(end, -z1), new Point2D(start, -z1) }, true, true);
            var others = new List<SteelColumnShape> { Strip(-beam.Width / 2, beam.Width / 2), Strip(-beam.WebThickness / 2, beam.WebThickness / 2) };
            if (isUnder) others.AddRange(contour);
            if (joint.Over?.Bearing is { } bearing && (!Is(bearing.Along.Value, joint.Over.CapAlong.Value) || !Is(bearing.Across.Value, joint.Over.CapAcross.Value)))
            {
                var (x, z) = (bearing.Along.Value / 2, bearing.Across.Value / 2);
                others.Add(new SteelColumnShape(SteelColumnShapeKind.Plate, new[] { On(-x, -z), On(x, -z), On(x, z), On(-x, z) }, true, true));
            }

            // Only what is seen: what is under the plate is in the other pictures.
            var shapes = (isUnder ? Array.Empty<SteelColumnShape>() : contour).Concat(SteelColumnViews.Whole(eye, pieces, cut).Where(shape => !shape.IsHidden)).ToArray();
            return new SteelColumnDetail(shapes, others, SteelColumnIsometric.Flat(pieces, eye));
        }
    }
}
