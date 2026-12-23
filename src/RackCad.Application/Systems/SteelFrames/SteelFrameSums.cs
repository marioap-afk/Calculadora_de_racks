using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelFrames;

namespace RackCad.Application.Systems.SteelFrames
{
    /// <summary>How a length comes out: what is added and what is taken away, the total, and what the section is cut to when it is not the same.</summary>
    public sealed record SteelFrameSum(IReadOnlyList<(string Text, double Value)> Lines, string TotalText, double Total, double Cut)
    {
        public bool IsCutShorter => Total - Cut > 1e-6;
    }

    /// <summary>I-88 (D-57): how the length of the beam and the height of each column come out of the span and of the height, said for the page.</summary>
    public static class SteelFrameSums
    {
        private static string Inches(double value) => SteelBeamNumbers.Inches(Math.Round(value * 16) / 16);

        /// <summary>From the span to the length of the beam, from tip to tip.</summary>
        public static SteelFrameSum BeamOf(SteelFrameParts parts)
        {
            var isOfAxes = parts.Frame.SpanMode == SteelFrameSpanMode.Axes;
            // At each end: what it does, of what, and how much.
            IReadOnlyList<(string Text, bool IsOfColumn, double Value)> Of(SteelFramePlacedSide side)
            {
                var lines = new List<(string, bool, double)>();
                if (side.IsOver)
                {
                    lines.Add((isOfAxes ? "más medio peralte" : "más el peralte", true, isOfAxes ? side.Half : 2 * side.Half));
                    lines.Add((side.Overhang < 0 ? "menos lo que no llega" : "más el vuelo", false, side.Overhang));
                }
                else
                {
                    if (isOfAxes) lines.Add(("menos medio peralte", true, -side.Half));
                    // Between its flanges it goes as far as its web.
                    lines.Add(("más hasta el alma", true, side.Half - side.Contact));
                    lines.Add(("menos la holgura", false, -side.Gap));
                }

                return lines.Where(line => Math.Abs(line.Item3) > 1e-6).ToArray();
            }

            var sum = new List<(string, double)> { (isOfAxes ? "Claro, de eje a eje" : "Claro, entre caras", parts.Frame.Span) };
            var (left, right) = (Of(parts.Left), Of(parts.Right));
            if (left.SequenceEqual(right)) sum.AddRange(left.Select(line => (line.Text + (line.IsOfColumn ? " de las dos columnas" : " en las dos puntas") + " (2 × " + Inches(Math.Abs(line.Value)) + ")", 2 * line.Value)));
            else
                foreach (var (letter, lines) in new[] { ("A", left), ("B", right) })
                    sum.AddRange(lines.Select(line => (line.Text + (line.IsOfColumn ? " de la columna " : " del lado ") + letter, line.Value)));
            return new SteelFrameSum(sum, "De punta a punta", parts.Beam.Beam.Length, parts.Beam.CutLength);
        }

        /// <summary>From the height of the frame to the height of a column.</summary>
        public static SteelFrameSum ColumnOf(SteelFrameParts parts, SteelFramePlacedSide side)
        {
            var sum = new List<(string, double)>();
            if (parts.Frame.HeightMode == SteelFrameHeightMode.TopOfBeam) sum.Add(("Arriba de la viga", parts.Top));
            else
            {
                sum.Add(("Libre abajo", parts.Clear));
                if (parts.Under > 1e-6) sum.Add(("más lo que baja la unión", parts.Under));
                sum.Add(("más el peralte de la viga", parts.Beam.Section.Height));
            }

            if (side.IsOver)
            {
                sum.Add(("menos el peralte de la viga", -parts.Beam.Section.Height));
                if (parts.Beam.PlateAt(side.IsRight) is { Kind: SteelBeamEndKind.BearingPlate } bearing) sum.Add(("menos su placa de apoyo", -bearing.Plate.Thickness));
            }
            else if (side.Above > 0) sum.Add(("más lo que sigue arriba", side.Above));

            return new SteelFrameSum(sum, "Alto de la columna", side.Height, side.OwnParts.CutLength);
        }

        /// <summary>What the section of a column loses of its height: «Al perfil se le quitan la placa base, de 3/4", y la tapa, de 1/2"».</summary>
        public static string CutTextOf(SteelFramePlacedSide side)
        {
            var plates = new[] { (Name: "la placa base", side.Side.Column.Base?.Thickness), (Name: "la tapa", side.Side.Column.Cap?.Thickness) }.Where(plate => plate.Thickness > 0)
                .Select(plate => plate.Name + ", de " + SteelBeamSizes.ThicknessText(plate.Thickness.Value)).ToArray();
            return plates.Length == 0 ? "El perfil mide lo mismo que la columna." : "Al perfil se le " + (plates.Length == 1 ? "quita " : "quitan ") + string.Join(plates.Length == 1 ? string.Empty : ", y ", plates) + ".";
        }
    }
}
