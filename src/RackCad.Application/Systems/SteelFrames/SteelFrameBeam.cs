using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Application.Systems.SteelColumns;
using RackCad.Domain.Systems.SteelBeams;

namespace RackCad.Application.Systems.SteelFrames
{
    /// <summary>
    /// I-88 (ADR-0087): a whole beam as solids, to be seen with the columns of its frame. It has the coordinates of <see cref="SteelBeamParts"/>: along it from its left tip, and up from
    /// its top. <see cref="SteelColumnPiece.Of"/> of a piece of an end is 0 at the left and 1 at the right; of a stiffener, its group.
    /// </summary>
    internal static class SteelFrameBeam
    {
        private static readonly SteelPoint Up = new SteelPoint(0, 1, 0);

        private static readonly SteelPoint Front = new SteelPoint(0, 0, 1);

        internal static IEnumerable<SteelColumnPiece> PiecesOf(SteelBeamParts beam, Func<int> next)
        {
            static int Of(bool isRight) => isRight ? 1 : 0;
            var profile = next();
            foreach (var box in beam.Section.Boxes.Where(box => box.Part != SteelBeamSectionPart.Bore))
            {
                var drills = beam.GroupHoles.Where(hole => hole.Through == box).Select(hole => hole.IsVertical
                    ? new SteelColumnDrill(new SteelPoint(hole.X, box.MaxY, hole.Middle), Up, hole.Length, hole.Height, box.MaxY - box.MinY)
                    : new SteelColumnDrill(new SteelPoint(hole.X, hole.Middle, box.MaxZ), Front, hole.Length, hole.Height, box.MaxZ - box.MinZ));
                if (box.Part == SteelBeamSectionPart.Web)
                    drills = drills.Concat(beam.Angles.Where(angle => angle.IsFront && angle.WebHoleX != null).SelectMany(angle => angle.Rows.Select(y =>
                        new SteelColumnDrill(new SteelPoint(angle.WebHoleX.Value, y, box.MaxZ), Front, beam.EndAt(angle.IsRight).Angles.HoleDiameter, beam.EndAt(angle.IsRight).Angles.HoleDiameter, box.MaxZ - box.MinZ))));
                yield return SteelFrameParts.Box(SteelColumnPieceKind.Profile, 0, profile, beam.ProfileStart, beam.ProfileEnd, box.MinY, box.MaxY, box.MinZ, box.MaxZ, drills);
            }

            foreach (var plate in beam.Plates)
            {
                // An end plate from its outer face, and a bearing plate from its top.
                var (isEnd, box, diameter) = (plate.Kind == SteelBeamEndKind.EndPlate, plate.Box, plate.Plate.Holes?.Diameter ?? 0);
                yield return SteelFrameParts.Box(SteelColumnPieceKind.Plate, Of(plate.IsRight), next(), box.MinX, box.MaxX, box.MinY, box.MaxY, box.MinZ, box.MaxZ, plate.Holes.Select(hole => isEnd
                    ? new SteelColumnDrill(new SteelPoint(plate.IsRight ? box.MaxX : box.MinX, hole.Y, hole.Z), new SteelPoint(plate.IsRight ? 1 : -1, 0, 0), diameter, diameter, plate.Plate.Thickness)
                    : new SteelColumnDrill(new SteelPoint(hole.X, box.MaxY, hole.Z), Up, diameter, diameter, plate.Plate.Thickness)));
            }

            foreach (var angle in beam.Angles)
            {
                var (body, of, diameter) = (next(), Of(angle.IsRight), beam.EndAt(angle.IsRight).Angles.HoleDiameter);
                var (heel, inner, toe, tip) = (angle.Outline[0], angle.Outline[3], angle.Outline[2], angle.Outline[5]);
                var (out_, side) = (new SteelPoint(angle.IsRight ? 1 : -1, 0, 0), new SteelPoint(0, 0, angle.IsFront ? 1 : -1));
                yield return SteelFrameParts.Box(SteelColumnPieceKind.Seat, of, body, heel.X, inner.X, angle.MinY, angle.MaxY, Math.Min(heel.Y, tip.Y), Math.Max(heel.Y, tip.Y),
                    angle.Rows.Select(y => new SteelColumnDrill(new SteelPoint(heel.X, y, angle.OtherHoleZ), out_, diameter, diameter, angle.Thickness)));
                yield return SteelFrameParts.Box(SteelColumnPieceKind.Seat, of, body, inner.X, toe.X, angle.MinY, angle.MaxY, Math.Min(heel.Y, toe.Y), Math.Max(heel.Y, toe.Y),
                    angle.WebHoleX is not double x ? null : angle.Rows.Select(y => new SteelColumnDrill(new SteelPoint(x, y, toe.Y), side, diameter, diameter, angle.Thickness)));
            }

            foreach (var stiffener in beam.Stiffeners)
                yield return new SteelColumnPiece(SteelColumnPieceKind.Stiffener, stiffener.Group, next(), stiffener.Outline.Select(point => new SteelPoint(stiffener.MinX, point.Y, point.X)).ToArray(), new SteelPoint(stiffener.Thickness, 0, 0));
            foreach (var gusset in beam.Gussets)
                yield return new SteelColumnPiece(SteelColumnPieceKind.Gusset, Of(gusset.IsRight), next(), gusset.Triangle.Select(point => new SteelPoint(point.X, point.Y, gusset.MinZ)).ToArray(), new SteelPoint(0, 0, gusset.MaxZ - gusset.MinZ));
            foreach (var plate in beam.GussetPlates)
                yield return new SteelColumnPiece(SteelColumnPieceKind.Bracket, Of(plate.IsRight), next(), plate.Outline.Select(point => new SteelPoint(point.X, point.Y, -plate.Width / 2)).ToArray(), new SteelPoint(0, 0, plate.Width));
        }
    }
}
