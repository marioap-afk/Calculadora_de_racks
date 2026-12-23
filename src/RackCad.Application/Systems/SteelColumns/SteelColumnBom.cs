using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using RackCad.Application.Bom;
using RackCad.Application.StructuralSections;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelColumns;

namespace RackCad.Application.Systems.SteelColumns
{
    /// <summary>
    /// I-88: the BOM of a column: one component, the column, with its pieces: the section with the length it is cut to, and each plate and angle by its measures. It has no weight, no
    /// bolts, no fillers, no anchors and no grout (D-06, D-16, D-43), nor anything of the beams that arrive. Two columns that are the same piece are one item of two in the total of the drawing.
    /// </summary>
    public static class SteelColumnBom
    {
        public const string Column = "Columna";
        public const string Section = "Perfil estructural";
        public const string Plate = "Placa";
        public const string Angle = "Ángulo de asiento";
        public const string Stiffener = "Atiesador";
        public const string Gusset = "Cartabón";

        public static BillOfMaterials Build(SteelColumn column, StructuralSectionCatalog catalog)
        {
            if (SteelColumnRules.ErrorsOf(column, catalog).FirstOrDefault() is string error) throw new InvalidOperationException(error);
            var parts = SteelColumnParts.Of(column, catalog);
            var pieces = new List<BomLine>
            {
                new BomLine { Category = Section, ProfileId = column.Content.SectionId, Description = parts.Section.Designation, Length = Math.Round(parts.CutLength, 4), Quantity = 1 },
            };
            pieces.AddRange(LinesOf(PiecesOf(parts)));
            return new BillOfMaterials(new[]
            {
                new BomComponent
                {
                    Category = Column,
                    ProfileId = parts.Section.Designation + "-" + MarkOf(parts),
                    Description = DescriptionOf(parts) + WorkOf(parts),
                    Length = column.Height,
                    Quantity = 1,
                    Pieces = pieces,
                },
            });
        }

        /// <summary>The equal pieces, once and with how many there are.</summary>
        internal static IEnumerable<BomLine> LinesOf(IEnumerable<(string Category, string Description, double Length)> pieces) => pieces.GroupBy(piece => piece).Select(same => new BomLine
        {
            Category = same.Key.Category,
            ProfileId = same.Key.Description,
            Description = same.Key.Description,
            Length = same.Key.Length,
            Quantity = same.Count(),
        });

        /// <summary>What the column is, in one line: «W12X65, con placa base, 2 cartabones, tapa y 1 asiento». <paramref name="more"/> is what a frame puts on it.</summary>
        public static string DescriptionOf(SteelColumnParts parts, params string[] more)
        {
            var content = parts.Column.Content;
            var with = new List<string>();
            void Say(int count, string one, string many)
            {
                if (count > 0) with.Add(count + " " + (count == 1 ? one : many));
            }

            if (content.Base != null) with.Add("placa base");
            Say(parts.Gussets.Count, "cartabón", "cartabones");
            if (content.Cap != null) with.Add("tapa");
            int Of(SteelColumnArrivalKind kind) => parts.Arrivals.Count(arrival => arrival.Arrival.Kind == kind);
            Say(Of(SteelColumnArrivalKind.Seat), "asiento", "asientos");
            Say(Of(SteelColumnArrivalKind.ShearTab), "placa de cortante", "placas de cortante");
            Say(Of(SteelColumnArrivalKind.Bracket), "ménsula", "ménsulas");
            Say(Of(SteelColumnArrivalKind.FlangePlates), "juego de placas de patín", "juegos de placas de patín");
            Say(parts.Stiffeners.Count, "atiesador", "atiesadores");
            with.AddRange(more);
            return parts.Section.Designation + (with.Count == 0 ? string.Empty : ", con " + (with.Count == 1 ? with[0] : string.Join(", ", with.Take(with.Count - 1)) + " y " + with.Last()));
        }

        /// <summary>What is done to the section itself: its holes, those of the beams among them; empty for nothing.</summary>
        public static string WorkOf(SteelColumnParts parts)
        {
            // Two groups with a hole at the same place are one hole, and the web is the same plate from both of its faces.
            var holes = parts.GroupHoles.Select(hole => hole.Hole).Concat(parts.Arrivals.SelectMany(arrival => arrival.Holes)).Select(hole => (hole.Room, At: hole.Room.At(0, hole.Across), Y: Math.Round(hole.Y, 4)))
                .Select(hole => (hole.Room.Box, hole.Room.Part, At: Math.Round(hole.At.X + hole.At.Z, 4), hole.Y)).Distinct().GroupBy(hole => hole.Part).ToDictionary(same => same.Key, same => same.Count());
            var said = new[]
            {
                (SteelBeamSectionPart.Web, " en el alma"), (SteelBeamSectionPart.Flange, " en los patines"), (SteelBeamSectionPart.Wall, " en las caras"), (SteelBeamSectionPart.Leg, " en las alas"),
            }.Where(part => holes.ContainsKey(part.Item1)).Select(part => holes[part.Item1] + part.Item2).ToArray();
            return said.Length == 0 ? string.Empty : " (troqueles: " + string.Join(" y ", said) + ")";
        }

        public static string TextOf(double thickness, double one, double other) => SteelBeamBom.TextOf(thickness, one, other);

        internal static string Inches(double value) => SteelBeamNumbers.Inches(Math.Round(value, 4));

        internal static string Holes(int count, double diameter) => count + (count == 1 ? " barreno Ø " : " barrenos Ø ") + Inches(diameter);

        /// <summary>«1 1/4" × 22" × 22", 4 barrenos Ø 1 7/8" para ancla de 1"».</summary>
        public static string TextOf(SteelColumnParts parts, SteelColumnBasePlate plate) => TextOf(plate.Thickness, plate.Width, plate.Depth) + ", " + Holes(parts.Anchors.Count, parts.AnchorHole) + " para ancla de " + Inches(plate.AnchorDiameter);

        public static string TextOf(SteelColumnParts parts, SteelColumnCap cap) => TextOf(cap.Thickness, cap.Width, cap.Depth) + (cap.Holes == null ? ", sin barrenos" : ", " + Holes(parts.CapHoles.Count, cap.Holes.Diameter));

        internal static IEnumerable<(string Category, string Description, double Length)> PiecesOf(SteelColumnParts parts, bool hasCap = true)
        {
            var content = parts.Column.Content;
            if (content.Base is { } plate)
                yield return (Plate, "Placa base " + TextOf(parts, plate) + " (" + plate.AnchorsAcross + " × " + plate.AnchorsDeep + (plate.AnchorsAcross > 2 && plate.AnchorsDeep > 2 && plate.OnlyAround ? ", solo en la orilla" : string.Empty)
                    + EdgesOf(plate) + ")" + (plate.GroutHole is { } grout ? ", y uno de Ø " + Inches(grout.Diameter) + " para el grout" : string.Empty), 0);
            foreach (var gusset in parts.Gussets.Select(one => content.Gussets[one.Group])) yield return (Gusset, (gusset.IsAtTop ? "Cartabón de la tapa " : "Cartabón de la base ") + TextOf(gusset.Thickness, gusset.Along, gusset.Tall) + ClipOf(gusset.Clip), 0);
            if (hasCap && content.Cap is { } cap)
                yield return (Plate, "Tapa " + TextOf(parts, cap) + (cap.Holes is not { } holes ? string.Empty : " (" + holes.Across + " × " + holes.Deep
                    + (holes.Across > 1 ? ", cada " + Inches(holes.SpacingX) + " a lo ancho" : string.Empty) + (holes.Deep > 1 ? ", cada " + Inches(holes.SpacingZ) + " a lo fondo" : string.Empty) + ")"), 0);
            foreach (var placed in parts.Arrivals)
                foreach (var piece in PiecesOf(parts, placed)) yield return piece;
            foreach (var one in parts.Stiffeners.Select(one => content.Stiffeners[one.Group])) yield return (Stiffener, "Atiesador " + TextOf(one.Thickness, parts.StiffenerWidth, parts.StiffenerLength) + ClipOf(one.Clip), 0);
        }

        // A single row goes in the middle, whatever its edge says.
        private static string EdgesOf(SteelColumnBasePlate plate) => plate.AnchorsAcross > 1 && plate.AnchorsDeep > 1 ? ", a " + Inches(plate.EdgeX) + " y " + Inches(plate.EdgeZ) + " de las orillas"
            : plate.AnchorsAcross > 1 || plate.AnchorsDeep > 1 ? ", a " + Inches(plate.AnchorsAcross > 1 ? plate.EdgeX : plate.EdgeZ) + " de la orilla" : string.Empty;

        private static string ClipOf(double clip) => clip > 0 ? ", chaflán " + Inches(clip) : string.Empty;

        private static IEnumerable<(string Category, string Description, double Length)> PiecesOf(SteelColumnParts parts, SteelColumnPlacedArrival placed)
        {
            switch (placed.Arrival.Kind)
            {
                case SteelColumnArrivalKind.Seat when placed.Legs is { } legs:
                    var seat = placed.Arrival.Seat;
                    yield return (Angle, "Ángulo de asiento " + parts.NameOf(seat.SectionId) + (Math.Abs(legs.Up - legs.Out) < 1e-6 ? string.Empty : seat.LongLegUp ? ", el ala larga en la columna" : ", el ala corta en la columna")
                        + ", 2 barrenos Ø " + Inches(seat.HoleDiameter) + ", gramil " + Inches(seat.Gage) + ", a " + Inches(seat.FromColumn) + (seat.IsBolted ? ", atornillado con " + placed.Holes.Count : ", soldado"), seat.Length);
                    if (seat.StiffenerThickness is double under && SteelColumnParts.StiffenerOf(legs) is { } corner)
                        yield return (Gusset, "Cartabón de asiento " + TextOf(under, Math.Round(corner[1].Out - corner[0].Out, 4), Math.Round(corner[0].Y - corner[2].Y, 4)), 0);
                    if (seat.HasTopAngle) yield return TopAngle();
                    break;
                case SteelColumnArrivalKind.ShearTab:
                    yield return Tab();
                    break;
                case SteelColumnArrivalKind.FlangePlates:
                    var plates = placed.Arrival.FlangePlates;
                    for (var one = 0; one < 2; one++)
                        yield return (Plate, "Placa de patín " + TextOf(plates.Thickness, plates.Width, plates.Reach) + ", " + Holes(2 * plates.Rows, plates.HoleDiameter) + (plates.Rows > 1 ? " cada " + Inches(plates.Pitch) : string.Empty)
                            + ", gramil " + Inches(plates.Gage) + ", a " + Inches(plates.FromColumn), 0);
                    yield return Tab();
                    break;
                case SteelColumnArrivalKind.Bracket:
                    var bracket = placed.Arrival.Bracket;
                    yield return (Plate, "Placa de ménsula " + TextOf(bracket.Thickness, bracket.Width, bracket.Reach) + ", 2 barrenos Ø " + Inches(bracket.HoleDiameter) + ", gramil " + Inches(bracket.Gage) + ", a " + Inches(bracket.FromColumn), 0);
                    for (var rib = 0; rib < bracket.Ribs; rib++) yield return (Gusset, "Cartabón de ménsula " + TextOf(bracket.RibThickness, Math.Round(SteelColumnParts.RibReachOf(bracket), 4), bracket.RibHeight), 0);
                    if (bracket.HasTopAngle) yield return TopAngle();
                    break;
            }

            (string, string, double) TopAngle() => (Angle, "Ángulo de arriba " + SteelColumnParts.TopAngleName, Math.Round(SteelColumnParts.TopAngleLengthOf(placed), 4));
            (string, string, double) Tab() => placed.Arrival.Tab is var tab ? (Plate, "Placa de cortante " + TextOf(tab.Thickness, tab.Width, tab.Height) + ", " + Holes(tab.Rows, tab.HoleDiameter)
                + (tab.Rows > 1 ? " cada " + Inches(tab.Pitch) : string.Empty) + ", orilla " + Inches(tab.FirstRow) + ", a " + Inches(tab.FromColumn), 0) : default;
        }

        // What tells two columns of the same section apart in the total of the drawing: where everything that is made is. Which beam asked for a hole says nothing, nor from which side of
        // its plate, nor in which order the pieces were described: only the pieces and the holes.
        private static string MarkOf(SteelColumnParts parts) => MarkOf(parts.Pieces);

        /// <summary>The mark of what those pieces make: each one by its corners, however it is told.</summary>
        internal static string MarkOf(IEnumerable<SteelColumnPiece> pieces)
        {
            // Twice, so what falls in the middle of two numbers falls to the same one wherever the piece stands.
            static string Number(double value) => (Math.Round(Math.Round(value, 6), 3) is var round && round != 0 ? round : 0).ToString(CultureInfo.InvariantCulture) + " "; // never «-0»
            static string Point(SteelPoint point) => Number(point.X) + Number(point.Y) + Number(point.Z);
            static string Drill(SteelColumnDrill drill) => Point(drill.Middle - drill.Out * (drill.Depth / 2)) + Number(drill.Width) + Number(drill.Height);
            static string Piece(SteelColumnPiece piece) => (int)piece.Kind + ":" + string.Concat(piece.Base.Concat(piece.Base.Select(point => point + piece.Along)).Select(Point).OrderBy(point => point, StringComparer.Ordinal)) + "|" + string.Join(";", piece.Drills.Select(Drill).Distinct().OrderBy(text => text, StringComparer.Ordinal));
            var text = string.Join("\n", pieces.Where(piece => piece.Kind is not (SteelColumnPieceKind.Beam or SteelColumnPieceKind.Shim or SteelColumnPieceKind.Grout or SteelColumnPieceKind.Washer or SteelColumnPieceKind.Nut or SteelColumnPieceKind.Rod))
                .Select(Piece).OrderBy(piece => piece, StringComparer.Ordinal));
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).Substring(0, 6);
        }
    }
}
