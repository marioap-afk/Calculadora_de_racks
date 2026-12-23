using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Geometry;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelColumns;

namespace RackCad.Application.Systems.SteelColumns
{
    /// <summary>
    /// What a picture of the page has: lines of the column and, apart, the ones of what is not of it and is only there to be seen (<see cref="Others"/>: the beams that arrive). The
    /// stretch of the section it shows goes from <see cref="From"/> to <see cref="To"/>, and on the paper from <see cref="Left"/> to <see cref="Right"/>.
    /// </summary>
    public sealed class SteelColumnDetail
    {
        internal SteelColumnDetail(IReadOnlyList<SteelColumnShape> shapes, IReadOnlyList<SteelColumnShape> others = null, IReadOnlyList<SteelColumnSolidFace> faces = null)
        {
            Shapes = shapes;
            Others = others ?? Array.Empty<SteelColumnShape>();
            Faces = faces ?? Array.Empty<SteelColumnSolidFace>();
            Bounds = new SteelColumnView(SteelColumnViewKind.Frontal, shapes.Concat(Others).ToArray()).Bounds;
        }

        public IReadOnlyList<SteelColumnShape> Shapes { get; }

        public IReadOnlyList<SteelColumnShape> Others { get; }

        /// <summary>What goes under the lines to fill them, the furthest first; none when the lines are whole outlines.</summary>
        public IReadOnlyList<SteelColumnSolidFace> Faces { get; }

        public Bounds2D Bounds { get; }

        public double From { get; internal init; }

        public double To { get; internal init; }

        public double Left { get; internal init; }

        public double Right { get; internal init; }

        /// <summary>The column goes on under what is shown, or over it.</summary>
        public bool GoesOnDown { get; internal init; }

        public bool GoesOnUp { get; internal init; }

        /// <summary>A flange, or a leg, that would hide what the picture is about is not in it.</summary>
        public bool IsOpened { get; internal init; }

        /// <summary>Where the beam of a frame goes on out of the picture, and from where to where it is there; null when it does not.</summary>
        public (double X, double From, double To)? BeamGoesOn { get; internal init; }
    }

    /// <summary>
    /// I-88: the parts of a column the page shows near, with the lines of <see cref="SteelColumnViews"/>. The drawing has none of them. A picture from the front has X to the right; one
    /// from the right side has the front of the column at its left; the height is always the one of the column.
    /// </summary>
    public static class SteelColumnDetails
    {
        /// <summary>A view of the drawing, with the beams that arrive.</summary>
        public static SteelColumnDetail Whole(SteelColumnParts parts, SteelColumnViewKind kind)
        {
            var shapes = SteelColumnViews.Build(parts, kind).Shapes;
            return kind == SteelColumnViewKind.Planta ? new SteelColumnDetail(shapes, null, SteelColumnIsometric.Flat(parts.Pieces.Where(SteelColumnIsometric.IsOfBase), SteelEye.Top))
                : In(parts, kind == SteelColumnViewKind.Frontal ? SteelEye.Front : SteelEye.FromRight, shapes, parts.Pieces, parts.ProfileStart, parts.ProfileEnd);
        }

        /// <summary>The base, up to a little over its gussets.</summary>
        public static SteelColumnDetail Base(SteelColumnParts parts, bool isFromFront)
        {
            var (from, to) = (parts.ProfileStart, SteelColumnIsometric.BaseTop(parts));
            return Near(parts, isFromFront ? SteelEye.Front : SteelEye.FromRight, SteelColumnIsometric.Cut(parts, SteelColumnIsometric.IsOfBase, from, to), from, to);
        }

        /// <summary>The top, down to a little under the gussets of its cap.</summary>
        public static SteelColumnDetail Top(SteelColumnParts parts, bool isFromFront)
        {
            var (from, to) = (SteelColumnIsometric.TopStart(parts), parts.ProfileEnd);
            return Near(parts, isFromFront ? SteelEye.Front : SteelEye.FromRight, SteelColumnIsometric.Cut(parts, SteelColumnIsometric.IsOfTop, from, to), from, to);
        }

        /// <summary>Where a beam arrives, seen from a side of the beam, or from where it comes.</summary>
        public static SteelColumnDetail Arrival(SteelColumnParts parts, SteelColumnPlacedArrival arrival, bool isFromBeam)
        {
            var (from, to) = SteelColumnIsometric.StretchOf(parts, arrival);
            var pieces = SteelColumnIsometric.Cut(parts, piece => piece.Kind == SteelColumnPieceKind.Stiffener || (SteelColumnIsometric.IsOfArrival(piece) && piece.Of == arrival.Index), from, to);
            var room = arrival.Room;
            var eye = isFromBeam ? SteelEye.At(room.Face) : IsSeenFromFront(room.Face) ? SteelEye.Front : SteelEye.FromRight;
            if (isFromBeam) return Near(parts, eye, pieces, from, to);

            // A flange, or the other leg, between the eye and the place where the beam arrives.
            bool Covers(SteelColumnPiece piece)
            {
                if (piece.Kind != SteelColumnPieceKind.Profile || (piece.Base[0].X == room.Box.MinX && piece.Base[1].X == room.Box.MaxX && piece.Base[0].Z == room.Box.MinZ && piece.Base[2].Z == room.Box.MaxZ)) return false;
                var (here, out_) = (room.At(room.Offset, room.Middle), room.At(1, 0));
                return piece.Base.Max(eye.Near) > eye.Near(new SteelPoint(here.X, 0, here.Z)) + 1e-6 && piece.Base.Max(point => point.X * out_.X + point.Z * out_.Z) > room.Offset + 1e-6;
            }

            var left = pieces.Where(piece => !Covers(piece)).ToArray();
            return Near(parts, eye, left, from, to, isOpened: left.Length < pieces.Count);
        }

        /// <summary>The first time a group of holes is there, seen from its side.</summary>
        public static SteelColumnDetail Holes(SteelColumnParts parts, int group)
        {
            var one = parts.Column.Content.HoleGroups[group];
            var holes = parts.GroupHoles.Where(hole => hole.Group == group).Take(one.Rows * one.Across).Select(hole => hole.Hole).ToArray();
            var room = holes[0].Room;
            // Out of the section, or by one of its ends, what there is of it near them is shown.
            const double Around = 6;
            var (from, to) = (Math.Max(parts.ProfileStart, holes.Min(hole => hole.Y - hole.Height / 2) - Around), Math.Min(parts.ProfileEnd, holes.Max(hole => hole.Y + hole.Height / 2) + Around));
            if (to - from < Around) (from, to) = from > parts.ProfileEnd - Around ? (Math.Max(parts.ProfileStart, parts.ProfileEnd - Around), parts.ProfileEnd) : (parts.ProfileStart, Math.Min(parts.ProfileEnd, parts.ProfileStart + Around));
            return Near(parts, SteelEye.At(room.Face), SteelColumnIsometric.Cut(parts, piece => piece.Kind == SteelColumnPieceKind.Stiffener, from, to), from, to);
        }

        /// <summary>The column cut over the stiffeners of a group, from the top, with its front below.</summary>
        public static SteelColumnDetail Stiffeners(SteelColumnParts parts, int group)
        {
            var height = parts.Stiffeners.First(one => one.Group == group).Y;
            return new SteelColumnDetail(Contour(parts, isHidden: false).Concat(parts.Pieces.Where(piece => piece.Kind == SteelColumnPieceKind.Stiffener && piece.Of == group && piece.Base[0].Y <= height && piece.Base[0].Y + piece.Along.Y >= height)
                .Select(piece => new SteelColumnShape(SteelColumnShapeKind.Stiffener, piece.Base.Select(SteelEye.Top.OnPaper).ToArray(), true, false))).ToArray());
        }

        /// <summary>The cap from the top, with the section under it and the beam that goes over it.</summary>
        public static SteelColumnDetail Cap(SteelColumnParts parts)
        {
            var cap = parts.Column.Content.Cap;
            static SteelColumnShape Box(SteelColumnShapeKind kind, double x0, double x1, double z0, double z1, bool isHidden) =>
                new SteelColumnShape(kind, new[] { new Point2D(x0, -z0), new Point2D(x1, -z0), new Point2D(x1, -z1), new Point2D(x0, -z1) }, true, isHidden);
            var shapes = new[] { Box(SteelColumnShapeKind.Plate, cap.MoveX - cap.Width / 2, cap.MoveX + cap.Width / 2, cap.MoveZ - cap.Depth / 2, cap.MoveZ + cap.Depth / 2, false) }.Concat(Contour(parts, isHidden: true))
                .Concat(parts.Gussets.Where(one => parts.Column.Content.Gussets[one.Group].IsAtTop).Select(one => one.Foot(parts.Column.Content.Gussets[one.Group])).Select(foot => Box(SteelColumnShapeKind.Gusset, foot.MinX, foot.MaxX, foot.MinZ, foot.MaxZ, true)))
                .Concat(parts.CapHoles.Select(hole => new SteelColumnShape(SteelColumnShapeKind.Hole, new[] { new Point2D(hole.X, -hole.Z) }, true, false, cap.Holes.Diameter / 2))).ToArray();
            if (parts.CapBeam is not { } beam) return new SteelColumnDetail(shapes);
            var reach = cap.BeamRunsDeep ? Math.Abs(cap.MoveZ) + cap.Depth / 2 + 2 : Math.Abs(cap.MoveX) + cap.Width / 2 + 2;
            // Its front looks to the front of the column, or to its right when it runs deep.
            var strips = beam.WebBoxes.Select(web => (web.MinZ, web.MaxZ)).Prepend((-beam.Width / 2, beam.Width / 2));
            return new SteelColumnDetail(shapes, strips.Select(strip => cap.BeamRunsDeep ? Box(SteelColumnShapeKind.Profile, strip.Item1, strip.Item2, -reach, reach, true) : Box(SteelColumnShapeKind.Profile, -reach, reach, strip.Item1, strip.Item2, true)).ToArray());
        }

        /// <summary>A beam that comes from there is seen from its side from the front of the column; else, from its right.</summary>
        public static bool IsSeenFromFront(SteelColumnFace face) => face is SteelColumnFace.Right or SteelColumnFace.Left;

        private static IEnumerable<SteelColumnShape> Contour(SteelColumnParts parts, bool isHidden) =>
            parts.Section.Contour().Select(contour => new SteelColumnShape(SteelColumnShapeKind.Profile, contour.Select(point => new Point2D(point.X, -point.Y)).ToArray(), true, isHidden));

        private static SteelColumnDetail Near(SteelColumnParts parts, SteelEye eye, IReadOnlyList<SteelColumnPiece> pieces, double from, double to, bool isOpened = false)
        {
            var shapes = SteelColumnViews.Shapes(parts, eye, pieces.Where(piece => !SteelColumnViews.IsOfBeam(piece)).ToArray(), (from, to));
            return In(parts, eye, shapes, pieces, from, to, isOpened);
        }

        private static SteelColumnDetail In(SteelColumnParts parts, SteelEye eye, IReadOnlyList<SteelColumnShape> shapes, IReadOnlyList<SteelColumnPiece> pieces, double from, double to, bool isOpened = false)
        {
            var across = parts.Section.Boxes.Where(box => box.Part != SteelBeamSectionPart.Bore).SelectMany(box => new[] { new SteelPoint(box.MinX, 0, box.MinZ), new SteelPoint(box.MaxX, 0, box.MaxZ) }).Select(point => eye.OnPaper(point).X).ToArray();
            return new SteelColumnDetail(shapes, SteelColumnViews.Apart(eye, pieces.Where(SteelColumnViews.IsOfBeam).ToArray()), SteelColumnIsometric.Flat(pieces.Where(piece => !SteelColumnViews.IsOfBeam(piece)), eye))
            {
                From = from, To = to, Left = across.Min(), Right = across.Max(), GoesOnDown = from > parts.ProfileStart + 1e-6, GoesOnUp = to < parts.ProfileEnd - 1e-6, IsOpened = isOpened,
            };
        }
    }
}
