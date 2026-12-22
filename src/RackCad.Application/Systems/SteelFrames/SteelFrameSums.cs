using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Application.Systems.SteelColumns;
using RackCad.Domain.Systems.SteelFrames;

namespace RackCad.Application.Systems.SteelFrames
{
    /// <summary>How a length comes out: what is added and what is taken away, the total, and what the section is cut to when it is not the same.</summary>
    public sealed record SteelFrameSum(IReadOnlyList<(string Text, double Value)> Lines, string TotalText, double Total, double Cut)
    {
        public bool IsCutShorter => Total - Cut > 1e-6;
    }

    /// <summary>I-88 (D-57): how the length of the beam and the height of each column come out of the span and of the height, said for the page; and what a joint puts on each piece.</summary>
    public static class SteelFrameSums
    {
        private static string Inches(double value) => SteelBeamNumbers.Inches(Math.Round(value * 16) / 16);

        /// <summary>From the span to the length of the beam, from tip to tip.</summary>
        public static SteelFrameSum BeamOf(SteelFrameParts parts)
        {
            var isOfAxes = parts.Frame.SpanMode == SteelFrameSpanMode.Axes;
            // At each end: what it does, of what, and how much; «{0}» is which column, or which side.
            IReadOnlyList<(string Text, bool IsOfColumn, double Value)> Of(SteelFramePlacedSide side)
            {
                var lines = new List<(string, bool, double)>();
                if (side.Joint.Over is { } over)
                {
                    lines.Add((isOfAxes ? "más medio peralte" : "más el peralte", true, isOfAxes ? side.Half : 2 * side.Half));
                    lines.Add(("más el vuelo", false, over.Overhang));
                }
                else
                {
                    if (isOfAxes) lines.Add(("menos medio peralte", true, -side.Half));
                    if (side.Joint.Kind != SteelFrameJointKind.WebAngles) lines.Add(("menos la holgura", false, -side.Joint.Gap));
                }

                return lines.Where(line => line.Item3 != 0).ToArray();
            }

            var sum = new List<(string, double)> { (isOfAxes ? "Claro, de eje a eje" : "Claro, entre caras", parts.Frame.Span) };
            var (left, right) = (Of(parts.Left), Of(parts.Right));
            if (left.SequenceEqual(right)) sum.AddRange(left.Select(line => (line.Text + (line.IsOfColumn ? " de las dos columnas" : " en las dos puntas") + " (2 × " + Inches(Math.Abs(line.Value)) + ")", 2 * line.Value)));
            else
                foreach (var (letter, lines) in new[] { ("A", left), ("B", right) })
                    sum.AddRange(lines.Select(line => (line.Text + (line.IsOfColumn ? " de la columna " : " del lado ") + letter, line.Value)));
            return new SteelFrameSum(sum, "De punta a punta", parts.Beam.Beam.Length, parts.Beam.CutLength);
        }

        /// <summary>From the top of the beam to the height of a column.</summary>
        public static SteelFrameSum ColumnOf(SteelFrameParts parts, SteelFramePlacedSide side)
        {
            var sum = new List<(string, double)> { ("Arriba de la viga", parts.Top) };
            if (side.Joint.Over is { } over)
            {
                sum.Add(("menos el peralte de la viga", -parts.Beam.Section.Height));
                if (over.Bearing is { } bearing) sum.Add(("menos su placa de apoyo", -bearing.Thickness));
            }
            else if (side.Side.Top.Above is double above)
            {
                if (above > 0) sum.Add(("más lo que sigue arriba", above));
            }
            else if (side.Joint.FlangePlates is { } plates) sum.Add((plates.Shim > 0 ? "más la calza y la placa de arriba" : "más la placa de arriba", plates.Shim + plates.Thickness));
            else sum.Add(("más la tapa", side.Side.Top.CapThickness));
            return new SteelFrameSum(sum, "Alto de la columna", side.Height, side.Parts.CutLength);
        }

        /// <summary>What the section of a column loses of its height: «Al perfil se le quitan la placa base, de 3/4", y la tapa, de 1/2"».</summary>
        public static string CutTextOf(SteelFramePlacedSide side)
        {
            var plates = new[] { (Name: "la placa base", side.Parts.Column.Content.Base?.Thickness), (Name: "la tapa", side.Cap?.Thickness) }.Where(plate => plate.Thickness > 0)
                .Select(plate => plate.Name + ", de " + SteelBeamSizes.ThicknessText(plate.Thickness.Value)).ToArray();
            return plates.Length == 0 ? "El perfil mide lo mismo que la columna." : "Al perfil se le " + (plates.Length == 1 ? "quita " : "quitan ") + string.Join(plates.Length == 1 ? string.Empty : ", y ", plates) + ".";
        }

        /// <summary>What the joint of a side puts on the beam and on the column, each in a few words; the BOM has it with its measures.</summary>
        public static (IReadOnlyList<string> OfBeam, IReadOnlyList<string> OfColumn) PiecesOf(SteelFrameParts parts, SteelFramePlacedSide side)
        {
            static string Count(int count, string one, string many) => count + " " + (count == 1 ? one : many);
            var (joint, beam, column) = (side.Joint, new List<string>(), new List<string>());
            if (joint.EndPlate is { } plate)
            {
                beam.Add("placa de extremo");
                if (plate.Haunch != null) beam.Add("cartabón, con la placa que lo cierra");
            }

            if (joint.Angles is { } angles) beam.Add(Count(angles.AtBothSides ? 2 : 1, "ángulo", "ángulos") + (angles.IsBolted ? ", atornillado" : ", soldado") + (angles.AtBothSides ? "s al alma" : " al alma"));
            if (joint.FlangePlates != null) column.Add(side.IsCapExtended ? "tapa, que es también la placa de arriba" : "placa de patín de arriba");
            if (joint.FlangePlates != null) column.Add("placa de patín de abajo");
            if (joint.Tab != null) column.Add("placa de cortante");
            if (joint.Seat is { } seat)
            {
                column.Add("ángulo de asiento, " + (seat.IsBolted ? "atornillado" : "soldado"));
                if (seat.StiffenerThickness != null) column.Add("cartabón debajo del asiento");
            }

            if (joint.Bracket is { } bracket) column.Add("ménsula de placa con " + Count(bracket.Ribs, "cartabón", "cartabones"));
            if ((joint.Seat?.HasTopAngle ?? joint.Bracket?.HasTopAngle) == true) column.Add("ángulo de arriba");
            if (joint.Over is { } over)
            {
                if (over.Bearing != null) beam.Add("placa de apoyo");
                column.Add("tapa, con " + Count(side.CapHoles.Count, "barreno", "barrenos"));
                if (over.CapGusset != null) column.Add("2 cartabones debajo de la tapa");
            }
            else if (side.IsCapOfFrame && !side.IsCapExtended) column.Add("tapa");

            var template = parts.Frame.Content.Beam;
            var from = side.IsRight ? Domain.Systems.SteelBeams.SteelBeamFrom.RightEnd : Domain.Systems.SteelBeams.SteelBeamFrom.LeftEnd;
            var content = parts.Beam.Beam.Content;
            var stiffeners = parts.Beam.Stiffeners.Count(one => one.Group >= template.Stiffeners.Count && content.Stiffeners[one.Group].From == from);
            if (stiffeners > 0) beam.Add(Count(stiffeners, "atiesador", "atiesadores"));
            if (side.StiffenerHeights.Count > 0) column.Add(Count(side.Parts.Stiffeners.Count(one => one.Group >= side.FirstStiffener), "atiesador", "atiesadores"));

            var ofBeam = parts.Beam.GroupHoles.Count(hole => hole.Group >= template.HoleGroups.Count && content.HoleGroups[hole.Group].From == from) + (joint.Angles is { IsBolted: true } bolted ? bolted.Rows.Value : 0);
            if (ofBeam > 0) beam.Add(Count(ofBeam, "barreno", "barrenos") + " en su perfil");
            var ofColumn = side.Parts.GroupHoles.Count(hole => hole.Group >= side.FirstGroup) + (side.Arrival is int own ? side.Parts.ArrivalAt(own)?.Holes.Count ?? 0 : 0);
            if (ofColumn > 0) column.Add(Count(ofColumn, "barreno", "barrenos") + " en su patín");
            return (beam, column);
        }
    }
}
