using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Bom;
using RackCad.Application.StructuralSections;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Application.Systems.SteelColumns;
using RackCad.Domain.Systems.SteelFrames;

namespace RackCad.Application.Systems.SteelFrames
{
    /// <summary>
    /// I-88 (ADR-0087): the BOM of a frame: its two columns, once when they are the same piece, and its beam, each with the pieces that are welded or bolted to it in the shop. A piece of
    /// a joint is counted with what carries it. Bolts, washers, anchors, grout and the shim over the beam are not counted; the weight is not there (D-9).
    /// </summary>
    public static class SteelFrameBom
    {
        public static BillOfMaterials Build(SteelFrame frame, StructuralSectionCatalog catalog)
        {
            if (SteelFrameRules.ErrorsOf(frame, catalog).FirstOrDefault() is string error) throw new InvalidOperationException(error);
            return Build(SteelFrameParts.Of(frame, catalog));
        }

        public static BillOfMaterials Build(SteelFrameParts parts)
        {
            var (left, right) = (ColumnOf(parts, parts.Left), ColumnOf(parts, parts.Right));
            // The same piece turned around has the same mark. The anchors are not of the piece, but its base plate says which ones it is for.
            static double? AnchorOf(SteelFramePlacedSide side) => side.Parts.Column.Content.Base?.AnchorDiameter;
            var columns = left.ProfileId == right.ProfileId && Math.Abs(left.Length - right.Length) < 1e-6 && AnchorOf(parts.Left) == AnchorOf(parts.Right) ? new[] { left } : new[] { left, right };
            if (columns.Length == 1) left.Quantity = 2;
            return new BillOfMaterials(columns.Append(BeamOf(parts)).ToArray());
        }

        /// <summary>«Columnas W12X65, viga W18X35, placa de extremo con cartabón»: a frame in one line, without its measures.</summary>
        public static string DescriptionOf(SteelFrameParts parts)
        {
            static string Lower(string text) => char.ToLowerInvariant(text[0]) + text.Substring(1);
            string Two(Func<SteelFramePlacedSide, string> of) => of(parts.Left) == of(parts.Right) ? of(parts.Left) : of(parts.Left) + " y " + of(parts.Right);
            return "Columnas " + Two(side => side.Section.Designation) + ", viga " + parts.Beam.Section.Designation + ", " + Two(side => Lower(SteelFrameJoints.LabelOf(side.Joint.Kind)));
        }

        private static string Inches(double value) => SteelColumnBom.Inches(value);

        private static BomComponent ColumnOf(SteelFrameParts parts, SteelFramePlacedSide side)
        {
            var (column, content) = (side.Parts, side.Parts.Column.Content);
            var pieces = new List<BomLine> { new BomLine { Category = SteelColumnBom.Section, ProfileId = content.SectionId, Description = side.Section.Designation, Length = Math.Round(column.CutLength, 4), Quantity = 1 } };
            var hasOwnCap = side.Joint.Over != null || side.IsCapExtended;
            pieces.AddRange(SteelColumnBom.LinesOf(SteelColumnBom.PiecesOf(column, !hasOwnCap).Concat(ExtrasOf(parts, side))));
            var plates = side.Joint.FlangePlates == null ? Array.Empty<string>() : new[] { side.IsCapExtended ? "1 placa de patín" : "2 placas de patín" };
            var gussets = side.Joint.Over?.CapGusset == null ? Array.Empty<string>() : new[] { "2 cartabones de la tapa" };
            // Turned back, so the one at the right says the same as the one at the left.
            SteelPoint Back(SteelPoint point) => new SteelPoint(side.Towards * (point.X - side.Axis), point.Y, side.Towards * point.Z);
            var own = side.Pieces.Select(piece => piece with
            {
                Base = piece.Base.Select(Back).ToArray(), Along = new SteelPoint(side.Towards * piece.Along.X, piece.Along.Y, side.Towards * piece.Along.Z),
                Drills = piece.Drills.Select(drill => drill with { Middle = Back(drill.Middle), Out = new SteelPoint(side.Towards * drill.Out.X, drill.Out.Y, side.Towards * drill.Out.Z) }).ToArray(),
            });
            return new BomComponent
            {
                Category = SteelColumnBom.Column, ProfileId = side.Section.Designation + "-" + SteelColumnBom.MarkOf(own), Description = SteelColumnBom.DescriptionOf(column, plates.Concat(gussets).ToArray()) + SteelColumnBom.WorkOf(column),
                Length = Math.Round(column.Column.Height, 4), Quantity = 1, Pieces = pieces,
            };
        }

        private static BomComponent BeamOf(SteelFrameParts parts)
        {
            var beam = parts.Beam;
            var pieces = new List<BomLine> { new BomLine { Category = SteelBeamBom.Section, ProfileId = beam.Beam.Content.SectionId, Description = beam.Section.Designation, Length = Math.Round(beam.CutLength, 4), Quantity = 1 } };
            pieces.AddRange(SteelColumnBom.LinesOf(parts.Sides.SelectMany(PlatesOf).Concat(SteelBeamBom.PiecesOf(beam, false))));
            return new BomComponent
            {
                Category = SteelBeamBom.Beam, ProfileId = beam.Section.Designation + "-" + SteelColumnBom.MarkOf(parts.BeamPieces.Select(piece => piece with
                {
                    Base = piece.Base.Select(point => point - new SteelPoint(parts.Left.Tip, parts.Top, 0)).ToArray(),
                    Drills = piece.Drills.Select(drill => drill with { Middle = drill.Middle - new SteelPoint(parts.Left.Tip, parts.Top, 0) }).ToArray(),
                })),
                Description = SteelBeamBom.DescriptionOf(beam) + SteelBeamBom.WorkOf(beam), Length = Math.Round(beam.Beam.Length, 4), Quantity = 1, Pieces = pieces,
            };
        }

        // «4 barrenos Ø 13/16" a 5" y 3 1/2"»: how far apart they are along the beam and across it.
        private static string OverHoles(SteelFramePlacedSide side)
        {
            var over = side.Joint.Over;
            var along = side.CapHoles.Select(hole => Math.Round(2 * Math.Abs(hole.X), 4)).Distinct().OrderBy(apart => apart).Select(Inches).ToArray();
            return ", " + SteelColumnBom.Holes(side.CapHoles.Count, over.HoleDiameter) + " (a lo largo, separados " + string.Join(" y ", along) + "; gramil " + Inches(over.Gage.Value) + ")";
        }

        // What only a frame puts on a column.
        private static IEnumerable<(string Category, string Description, double Length)> ExtrasOf(SteelFrameParts parts, SteelFramePlacedSide side)
        {
            var joint = side.Joint;
            if (joint.FlangePlates is { } plates)
            {
                var length = SteelFrameJoints.LengthOf(plates);
                var holes = ", " + SteelColumnBom.Holes(2 * plates.Rows, plates.HoleDiameter) + (plates.Rows > 1 ? " cada " + Inches(plates.Pitch) : string.Empty) + ", a " + Inches(plates.FromColumn) + ", gramil " + Inches(plates.Gage.Value);
                var plate = (SteelColumnBom.Plate, "Placa de patín " + SteelBeamBom.TextOf(plates.Thickness, plates.Width.Value, length) + holes, 0.0);
                yield return plate;
                if (!side.IsCapExtended) yield return plate;
                else yield return (SteelColumnBom.Plate, "Tapa y placa de arriba, de una pieza: " + SteelBeamBom.TextOf(plates.Thickness, side.Cap.Depth, Math.Round(side.Cap.Width / 2 + side.Half + length, 4)) + ", de " + Inches(plates.Width.Value) + " de ancho sobre la viga" + holes, 0);
            }

            if (joint.Over is { } over)
            {
                yield return (SteelColumnBom.Plate, "Tapa " + SteelBeamBom.TextOf(over.CapThickness, over.CapAlong.Value, over.CapAcross.Value) + OverHoles(side), 0);
                if (over.CapGusset is { } gusset)
                    foreach (var _ in SteelFrameJoints.Both) yield return (SteelColumnBom.Gusset, "Cartabón de la tapa " + SteelBeamBom.TextOf(gusset.Thickness, side.CapGussetAlong, gusset.Tall), 0);
            }

            if (joint.Bracket?.HasTopAngle == true) yield return (SteelColumnBom.Angle, "Ángulo de arriba " + SteelColumnParts.TopAngleName, Math.Round(Math.Min(SteelColumnParts.TopAngleLeg, parts.Beam.Section.FlangeWidth), 4));
        }

        // The plates of the beam with the holes of the joint.
        private static IEnumerable<(string Category, string Description, double Length)> PlatesOf(SteelFramePlacedSide side)
        {
            if (side.Joint.EndPlate is { } plate)
                yield return (SteelBeamBom.Plate, "Placa de extremo " + SteelBeamBom.TextOf(plate.Thickness, side.EndPlate.Width, Math.Round(side.EndPlate.Height, 4)) + ", " + SteelColumnBom.Holes(2 * side.EndPlate.Rows.Count, plate.HoleDiameter)
                    + " (gramil " + Inches(plate.Gage) + ", filas a " + SteelBeamNumbers.Listed(side.EndPlate.Rows.Select(row => Inches(Math.Round(row * 16) / 16)).ToArray()) + " de arriba)", 0);
            if (side.Joint.Over is { Bearing: { } bearing })
                yield return (SteelBeamBom.Plate, "Placa de apoyo " + SteelBeamBom.TextOf(bearing.Thickness, bearing.Along.Value, bearing.Across.Value) + OverHoles(side), 0);
        }
    }
}
