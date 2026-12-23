using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Geometry;
using RackCad.Application.StructuralSections;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Application.Systems.SteelColumns;
using RackCad.Domain.Systems.SteelFrames;

namespace RackCad.Application.Systems.SteelFrames
{
    /// <summary>
    /// I-88 (ADR-0087): the views of a frame, made as the ones of a column: every solid comes in its place from <see cref="SteelFrameParts"/>, and what is behind something is hidden. The
    /// zero is the axis of column A at the underside of its base plate. The plan is cut over the beam: a column that goes on is there with its real contour, and one that ends under its
    /// cap has its contour hidden.
    /// </summary>
    public static class SteelFrameViews
    {
        /// <summary>The view of a frame that can be drawn (<see cref="SteelFrameRules.ErrorsOf"/>).</summary>
        public static SteelColumnView Build(SteelFrame frame, StructuralSectionCatalog catalog, SteelColumnViewKind kind) =>
            Build(SteelFrameParts.Of(frame, catalog) ?? throw new InvalidOperationException("Un perfil del marco no está en el catálogo."), kind);

        public static SteelColumnView Build(SteelFrameParts parts, SteelColumnViewKind kind)
        {
            if (parts == null) throw new ArgumentNullException(nameof(parts));
            return new SteelColumnView(kind, kind switch
            {
                SteelColumnViewKind.Planta => Plan(parts),
                SteelColumnViewKind.Frontal => SteelColumnViews.Whole(SteelEye.Front, parts.Pieces.ToArray(), Array.Empty<IReadOnlyList<Point2D>>()),
                _ => SteelColumnViews.Whole(SteelEye.FromRight, parts.Pieces.ToArray(), Array.Empty<IReadOnlyList<Point2D>>()),
            });
        }

        /// <summary>The column goes on over the beam: the plan cuts it there.</summary>
        internal static bool IsCut(SteelFrameParts parts, SteelFramePlacedSide side) => !side.IsOver && side.Parts.ProfileEnd > parts.Top + 1e-6;

        // What is seen from over the cut: not what is on the column over the beam, nor what is in it lower down, which is of its own drawing.
        private static bool IsInPlan(SteelFrameParts parts, SteelFramePlacedSide side, SteelColumnPiece piece) => piece.Kind switch
        {
            SteelColumnPieceKind.Profile or SteelColumnPieceKind.Stiffener => false,
            SteelColumnPieceKind.Cap or SteelColumnPieceKind.CapGusset => !IsCut(parts, side),
            SteelColumnPieceKind.BasePlate or SteelColumnPieceKind.Grout or SteelColumnPieceKind.Washer or SteelColumnPieceKind.Rod or SteelColumnPieceKind.Gusset => true,
            SteelColumnPieceKind.Nut => false,
            _ => !side.IsOver && piece.Of == side.Arrival,
        };

        internal static IReadOnlyList<SteelColumnPiece> OfPlan(SteelFrameParts parts) => parts.Sides.SelectMany(side => side.Pieces.Where(piece => IsInPlan(parts, side, piece))).Concat(parts.BeamPieces).ToArray();

        private static IReadOnlyList<SteelColumnShape> Plan(SteelFrameParts parts)
        {
            Point2D On(SteelFramePlacedSide side, double x, double z) => new Point2D(side.Axis + x, -z - side.Shift);
            var pieces = OfPlan(parts);
            var cut = parts.Sides.Where(side => IsCut(parts, side)).SelectMany(side => side.Section.Boxes.Where(box => box.Part != SteelBeamSectionPart.Bore).Select(box => (IReadOnlyList<Point2D>)new[]
            {
                On(side, box.MinX, box.MinZ), On(side, box.MaxX, box.MinZ), On(side, box.MaxX, box.MaxZ), On(side, box.MinX, box.MaxZ),
            }));
            var contours = parts.Sides.SelectMany(side => side.Section.Contour().Select(contour => new SteelColumnShape(SteelColumnShapeKind.Profile, contour.Select(point => On(side, point.X, point.Y)).ToArray(), true, !IsCut(parts, side))));
            return contours.Concat(SteelColumnViews.Whole(SteelEye.Top, pieces, cut)).ToArray();
        }
    }
}
