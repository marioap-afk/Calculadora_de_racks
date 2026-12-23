using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Geometry;
using RackCad.Domain.Systems.SteelColumns;

namespace RackCad.Application.Systems.SteelColumns
{
    /// <summary>A face of a piece on the paper: its outline, how dark it is (zero for the ones that look up) and the holes seen on it.</summary>
    public sealed record SteelColumnSolidFace(SteelColumnPieceKind Kind, IReadOnlyList<Point2D> Points, double Shade, IReadOnlyList<IReadOnlyList<Point2D>> Holes)
    {
        public SteelColumnMark Mark { get; init; }

        /// <summary>What is said of each hole; empty when nothing is said of any.</summary>
        public IReadOnlyList<SteelColumnMark> HoleMarks { get; init; } = Array.Empty<SteelColumnMark>();
    }

    /// <summary>
    /// I-88: a part of a column in three dimensions, for the page, seen from over it. Its faces come in the order they are painted, the furthest first. Only the page uses it: the
    /// drawing has the views of <see cref="SteelColumnViews"/>.
    /// </summary>
    public static class SteelColumnIsometric
    {
        /// <summary>The base, up to a little over its gussets.</summary>
        public static IReadOnlyList<SteelColumnSolidFace> Base(SteelColumnParts parts) =>
            Paint(Cut(parts, IsOfBase, double.NegativeInfinity, BaseTop(parts)), SteelEye.From(0.55, 0.6, 0.72));

        internal static bool IsOfBase(SteelColumnPiece piece) => piece.Kind is SteelColumnPieceKind.BasePlate or SteelColumnPieceKind.Grout or SteelColumnPieceKind.Washer or SteelColumnPieceKind.Nut or SteelColumnPieceKind.Rod
            or SteelColumnPieceKind.Gusset;

        /// <summary>How high the pictures of the base go.</summary>
        internal static double BaseTop(SteelColumnParts parts) => Math.Min(parts.ProfileEnd, parts.ProfileStart + Math.Max(17, parts.Column.Content.Gussets.Where(gusset => !gusset.IsAtTop).Select(gusset => gusset.Tall + 7).DefaultIfEmpty(0).Max()));

        /// <summary>The top, with its cap; with gussets under it, seen from below.</summary>
        public static IReadOnlyList<SteelColumnSolidFace> Top(SteelColumnParts parts)
        {
            var isFromBelow = parts.Column.Content.Gussets.Any(gusset => gusset.IsAtTop);
            return Paint(Cut(parts, IsOfTop, TopStart(parts), double.PositiveInfinity), SteelEye.From(0.55, isFromBelow ? -0.45 : 0.55, 0.72));
        }

        internal static bool IsOfTop(SteelColumnPiece piece) => piece.Kind is SteelColumnPieceKind.Cap or SteelColumnPieceKind.CapGusset or SteelColumnPieceKind.Stiffener;

        /// <summary>How low the pictures of the top go.</summary>
        internal static double TopStart(SteelColumnParts parts) => Math.Max(parts.ProfileStart, parts.ProfileEnd - Math.Max(14, parts.Column.Content.Gussets.Where(gusset => gusset.IsAtTop).Select(gusset => gusset.Tall + 5).DefaultIfEmpty(0).Max()));

        /// <summary>Where a beam arrives, without the beam: from the side it comes from.</summary>
        public static IReadOnlyList<SteelColumnSolidFace> Arrival(SteelColumnParts parts, SteelColumnPlacedArrival arrival)
        {
            var (from, to) = StretchOf(parts, arrival);
            var (x, z) = SteelColumnRoom.OutOf(arrival.Room.Face);
            return Paint(Cut(parts, piece => piece.Kind == SteelColumnPieceKind.Stiffener || (!SteelColumnViews.IsOfBeam(piece) && piece.Of == arrival.Index && IsOfArrival(piece)), from, to),
                SteelEye.From(x != 0 ? x * 0.62 : 0.55, 0.42, z != 0 ? z * 0.72 : 0.68));
        }

        /// <summary>The stiffeners of a group, with the beam they are in front of.</summary>
        public static IReadOnlyList<SteelColumnSolidFace> Stiffeners(SteelColumnParts parts, int group)
        {
            var ones = parts.Stiffeners.Where(one => one.Group == group).ToArray();
            if (ones.Length == 0) return Array.Empty<SteelColumnSolidFace>();
            var arrival = parts.Column.Content.Stiffeners[group].Arrival;
            var isAcross = ones[0].Room.Face is SteelColumnFace.Front or SteelColumnFace.Back;
            return Paint(Cut(parts, piece => piece.Kind == SteelColumnPieceKind.Stiffener || (IsOfArrival(piece) && piece.Of == arrival), ones.Min(one => one.Y) - 14, ones.Max(one => one.Y) + 12), SteelEye.From(isAcross ? 0.5 : 0.75, 0.4, isAcross ? 0.75 : 0.5));
        }

        internal static bool IsOfArrival(SteelColumnPiece piece) => piece.Kind is SteelColumnPieceKind.Seat or SteelColumnPieceKind.SeatStiffener or SteelColumnPieceKind.TopAngle or SteelColumnPieceKind.Tab or SteelColumnPieceKind.Bracket
            or SteelColumnPieceKind.Rib or SteelColumnPieceKind.FlangePlate or SteelColumnPieceKind.Shim or SteelColumnPieceKind.Beam;

        /// <summary>The stretch of the column the pictures of a beam that arrives show.</summary>
        internal static (double From, double To) StretchOf(SteelColumnParts parts, SteelColumnPlacedArrival arrival) =>
            (Math.Max(parts.ProfileStart, Math.Min(arrival.From, arrival.Bottom) - 5), Math.Min(parts.ProfileEnd, Math.Max(arrival.To, arrival.Top) + 5));

        /// <summary>Those pieces and a stretch of the section, with the holes that are in it.</summary>
        internal static IReadOnlyList<SteelColumnPiece> Cut(SteelColumnParts parts, Func<SteelColumnPiece, bool> isIn, double from, double to)
        {
            (from, to) = (Math.Max(from, parts.ProfileStart), Math.Min(to, parts.ProfileEnd));
            return parts.Pieces.Where(piece => piece.Kind == SteelColumnPieceKind.Profile ? to > from : isIn(piece)).Where(piece => piece.Kind != SteelColumnPieceKind.Stiffener || (piece.Base[0].Y > from && piece.Base[0].Y < to))
                .Select(piece => piece.Kind != SteelColumnPieceKind.Profile ? piece : piece with
                {
                    Base = piece.Base.Select(point => point with { Y = from }).ToArray(),
                    Along = new SteelPoint(0, to - from, 0),
                    Drills = piece.Drills.Where(drill => drill.Middle.Y - drill.Height / 2 > from && drill.Middle.Y + drill.Height / 2 < to).ToArray(),
                }).ToArray();
        }

        /// <summary>The faces of some pieces seen square to one of their sides, without their holes: there the nearest one covers the others.</summary>
        internal static IReadOnlyList<SteelColumnSolidFace> Flat(IEnumerable<SteelColumnPiece> pieces, SteelEye eye) => pieces.SelectMany(piece => SteelColumnViews.FacesOf(eye, piece).Select(face => (piece.Kind, face.Corners, piece.Mark)))
            .OrderBy(face => face.Corners.Max(eye.Near)).Select(face => new SteelColumnSolidFace(face.Kind, face.Corners.Select(eye.OnPaper).ToArray(), 0, Array.Empty<IReadOnlyList<Point2D>>()) { Mark = face.Mark }).ToArray();

        // The furthest first: a piece goes when nothing left is behind it. With two that are each behind the other, the boxes around them cannot say it: any goes.
        internal static IReadOnlyList<SteelColumnSolidFace> Paint(IReadOnlyList<SteelColumnPiece> pieces, SteelEye eye)
        {
            var left = pieces.Select(piece => new Solid(piece, eye)).ToList();
            var faces = new List<SteelColumnSolidFace>();
            while (left.Count > 0)
            {
                var next = left.FirstOrDefault(one => !left.Any(other => !ReferenceEquals(other, one) && other.IsOver(one) && other.IsBehind(one, eye) && !one.IsBehind(other, eye))) ?? left[0];
                left.Remove(next);
                faces.AddRange(next.Faces);
            }

            return faces;
        }

        private sealed class Solid
        {
            private readonly SteelPoint _low;
            private readonly SteelPoint _high;
            private readonly Bounds2D _on;

            internal Solid(SteelColumnPiece piece, SteelEye eye)
            {
                var points = piece.Base.Concat(piece.Base.Select(point => point + piece.Along)).ToArray();
                _low = new SteelPoint(points.Min(point => point.X), points.Min(point => point.Y), points.Min(point => point.Z));
                _high = new SteelPoint(points.Max(point => point.X), points.Max(point => point.Y), points.Max(point => point.Z));
                _on = Bounds2D.FromPoints(points.Select(eye.OnPaper));
                Faces = SteelColumnViews.FacesOf(eye, piece).Select(face => new SteelColumnSolidFace(piece.Kind, face.Corners.Select(eye.OnPaper).ToArray(),
                    face.Normal.Y > 0.5 ? 0 : Math.Abs(face.Normal.Z) > 0.5 ? 0.12 : 0.24, HolesOf(piece, face, eye))
                {
                    Mark = piece.Mark, HoleMarks = piece.Drills.All(drill => drill.Mark == SteelColumnMark.None) ? Array.Empty<SteelColumnMark>() : DrillsOf(piece, face).Select(drill => drill.Mark).ToArray(),
                }).ToArray();
            }

            internal IReadOnlyList<SteelColumnSolidFace> Faces { get; }

            internal bool IsOver(Solid other) => _on.MinX < other._on.MaxX - 1e-6 && other._on.MinX < _on.MaxX - 1e-6 && _on.MinY < other._on.MaxY - 1e-6 && other._on.MinY < _on.MaxY - 1e-6;

            internal bool IsBehind(Solid other, SteelEye eye)
            {
                bool Is(double towards, double low, double high, double otherLow, double otherHigh) => towards > 1e-6 ? high <= otherLow + 1e-6 : towards < -1e-6 && low >= otherHigh - 1e-6;
                return Is(eye.Viewer.X, _low.X, _high.X, other._low.X, other._high.X) || Is(eye.Viewer.Y, _low.Y, _high.Y, other._low.Y, other._high.Y) || Is(eye.Viewer.Z, _low.Z, _high.Z, other._low.Z, other._high.Z);
            }

            private static IEnumerable<SteelColumnDrill> DrillsOf(SteelColumnPiece piece, SteelFace face) => piece.Drills.Where(drill => Math.Abs(drill.Out.Dot(face.Normal)) > 0.99);

            private static IReadOnlyList<IReadOnlyList<Point2D>> HolesOf(SteelColumnPiece piece, SteelFace face, SteelEye eye) => DrillsOf(piece, face).Select(drill =>
            {
                // On the face that is seen, whichever of the two it goes through.
                var middle = drill.Out.Dot(face.Normal) > 0 ? drill.Middle : drill.Middle - drill.Out * drill.Depth;
                var radius = Math.Min(drill.Width, drill.Height) / 2;
                // A slotted hole is a round one whose two halves are apart.
                double At(double turn, double size) => radius * turn + (turn >= 0 ? 1 : -1) * (size / 2 - radius);
                return (IReadOnlyList<Point2D>)Enumerable.Range(0, 32).Select(at => at * Math.PI / 16).Select(angle => eye.OnPaper(middle + drill.Wide * At(Math.Cos(angle), drill.Width) + drill.Tall * At(Math.Sin(angle), drill.Height))).ToArray();
            }).ToArray();
        }
    }
}
