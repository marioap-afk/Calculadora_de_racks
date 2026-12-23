using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using RackCad.Application.Bom;
using RackCad.Application.Persistence;
using RackCad.Application.StructuralSections;
using RackCad.Domain.Systems.SteelBeams;

namespace RackCad.Application.Systems.SteelBeams
{
    /// <summary>
    /// I-88: the BOM of a beam: one component, the beam, with its pieces: the section with the length it is cut to, and each plate, stiffener and gusset by its measures. It has no
    /// weight nor bolts (D-06, D-16). Two beams that are the same piece are one item of two in the total of the drawing.
    /// </summary>
    public static class SteelBeamBom
    {
        public const string Beam = "Viga";
        public const string Section = "Perfil estructural";
        public const string Plate = "Placa";
        public const string Angle = "Ángulo de conexión";
        public const string Stiffener = "Atiesador";
        public const string Gusset = "Cartabón";

        public static BillOfMaterials Build(SteelBeam beam, StructuralSectionCatalog catalog)
        {
            if (SteelBeamRules.ErrorsOf(beam, catalog).FirstOrDefault() is string error) throw new InvalidOperationException(error);
            var parts = SteelBeamParts.Of(beam, catalog);
            var cut = Math.Round(parts.CutLength, 4);
            var pieces = new List<BomLine>
            {
                new BomLine { Category = Section, ProfileId = beam.Content.SectionId, Description = parts.Section.Designation, Length = cut, Quantity = 1 },
            };
            pieces.AddRange(PiecesOf(parts).GroupBy(piece => (piece.Category, piece.Description, piece.Length)).Select(same => new BomLine
            {
                Category = same.Key.Category,
                ProfileId = same.Key.Description,
                Description = same.Key.Description,
                Length = same.Key.Length,
                Quantity = same.Count(),
            }));
            return new BillOfMaterials(new[]
            {
                new BomComponent
                {
                    Category = Beam,
                    ProfileId = parts.Section.Designation + "-" + MarkOf(beam.Content),
                    Description = DescriptionOf(parts) + WorkOf(parts),
                    Length = beam.Length,
                    Quantity = 1,
                    Pieces = pieces,
                },
            });
        }

        /// <summary>What the beam is, in one line: «W21X44, con placa de extremo y placa de apoyo, 8 atiesadores».</summary>
        public static string DescriptionOf(SteelBeamParts parts)
        {
            var plates = parts.Plates.Select(plate => plate.Kind == SteelBeamEndKind.EndPlate ? "placa de extremo" : "placa de apoyo").ToArray();
            var with = new List<string>();
            if (plates.Length == 2 && plates[0] == plates[1]) with.Add("2 placas" + plates[0].Substring("placa".Length));
            else with.AddRange(plates);
            if (parts.Angles.Count > 0) with.Add(parts.Angles.Count + (parts.Angles.Count == 1 ? " ángulo de conexión" : " ángulos de conexión"));
            if (parts.Stiffeners.Count > 0) with.Add(parts.Stiffeners.Count + (parts.Stiffeners.Count == 1 ? " atiesador" : " atiesadores"));
            if (parts.Gussets.Count > 0) with.Add(parts.Gussets.Count + (parts.Gussets.Count == 1 ? " cartabón" : " cartabones"));
            return parts.Section.Designation + (with.Count == 0 ? string.Empty : ", con " + (with.Count == 1 ? with[0] : string.Join(", ", with.Take(with.Count - 1)) + " y " + with.Last()));
        }

        /// <summary>«3/8" × 8" × 18", 6 barrenos Ø 13/16"».</summary>
        public static string TextOf(SteelBeamPlate plate) => SteelBeamSizes.ThicknessText(plate.Thickness) + " × " + SteelBeamNumbers.Inches(plate.Width) + " × " + SteelBeamNumbers.Inches(plate.Height)
            + (plate.Holes == null ? ", sin barrenos" : ", " + plate.Holes.Count + (plate.Holes.Count == 1 ? " barreno Ø " : " barrenos Ø ") + SteelBeamNumbers.Inches(plate.Holes.Diameter));

        public static string TextOf(double thickness, double one, double other) => SteelBeamSizes.ThicknessText(thickness) + " × " + SteelBeamNumbers.Inches(one) + " × " + SteelBeamNumbers.Inches(other);

        /// <summary>What is done to the section itself: its holes, those of the bolted angles among them, and what is cut of its ends; empty for nothing.</summary>
        public static string WorkOf(SteelBeamParts parts)
        {
            // Two groups with a hole at the same place are one hole.
            (bool, double, double) PlaceOf(SteelBeamPlacedGroupHole hole) => (hole.IsTop, Math.Round(hole.X, 4), Math.Round(hole.Across, 4));
            var inWeb = parts.GroupHoles.Where(hole => hole.IsInWeb).Select(PlaceOf).Distinct().Count()
                + parts.Angles.Where(angle => angle.IsFront && angle.WebHoleX != null).Sum(angle => angle.Rows.Count);
            var inFlanges = parts.GroupHoles.Where(hole => !hole.IsInWeb).Select(PlaceOf).Distinct().Count();
            var holes = new[] { inWeb > 0 ? inWeb + " en el alma" : null, inFlanges > 0 ? inFlanges + " en los patines" : null }.Where(text => text != null).ToArray();
            var work = new List<string>();
            if (holes.Length > 0) work.Add("troqueles: " + string.Join(" y ", holes));
            foreach (var isRight in new[] { false, true })
            {
                var copes = new[] { (Cope: parts.CopeAt(isRight, true), Where: "arriba "), (Cope: parts.CopeAt(isRight, false), Where: "abajo ") }.Where(one => one.Cope != null)
                    .Select(one => one.Where + SteelBeamNumbers.Inches(one.Cope.Length) + " × " + SteelBeamNumbers.Inches(one.Cope.Depth)).ToArray();
                if (copes.Length > 0) work.Add("despatinado " + (isRight ? "derecho " : "izquierdo ") + string.Join(" y ", copes));
            }

            return work.Count == 0 ? string.Empty : " (" + string.Join("; ", work) + ")";
        }

        internal static IEnumerable<(string Category, string Description, double Length)> PiecesOf(SteelBeamParts parts, bool hasPlates = true)
        {
            foreach (var plate in parts.Plates.Where(_ => hasPlates)) yield return (Plate, (plate.Kind == SteelBeamEndKind.EndPlate ? "Placa de extremo " : "Placa de apoyo ") + TextOf(plate.Plate) + GridOf(plate.Plate), 0);
            foreach (var angle in parts.Angles)
            {
                var angles = parts.EndAt(angle.IsRight).Angles;
                yield return (Angle, "Ángulo de conexión " + parts.NameOf(angles.SectionId) + (Math.Abs(angle.WebLeg - angle.OtherLeg) < 1e-6 ? string.Empty : angles.LongLegOnWeb ? ", el ala larga en el alma" : ", el ala corta en el alma") + ", " + angles.Rows + (angles.Rows == 1 ? " fila" : " filas") + " de barrenos Ø " + SteelBeamNumbers.Inches(angles.HoleDiameter)
                    + (angles.Rows > 1 ? " cada " + SteelBeamNumbers.Inches(angles.Pitch) : string.Empty) + ", orilla " + SteelBeamNumbers.Inches(angles.FirstRow) + ", gramil " + SteelBeamNumbers.Inches(angles.OtherGage)
                    + (angles.IsBolted ? " y " + SteelBeamNumbers.Inches(angles.WebGage) + ", atornillado" : ", soldado"), angles.Height);
            }

            foreach (var one in parts.Stiffeners) yield return (Stiffener, "Atiesador " + TextOf(one.Thickness, one.Width, one.Height) + (parts.Beam.Content.Stiffeners[one.Group].Clip is var clip && clip > 0 ? ", chaflán " + SteelBeamNumbers.Inches(clip) : string.Empty), 0);
            foreach (var one in parts.Gussets.Select(gusset => parts.Beam.Content.Gussets[gusset.Group])) yield return (Gusset, "Cartabón " + TextOf(one.Thickness, one.Along, one.Tall), 0);
            foreach (var one in parts.GussetPlates)
                yield return (Plate, "Placa de cartabón " + SteelBeamSizes.ThicknessText(parts.Beam.Content.Gussets[one.Group].Plate.Thickness) + " × " + SteelBeamNumbers.Inches(one.Width) + " × " + SteelBeamNumbers.Inches(Math.Round(one.Length * 16) / 16), 0);
        }

        // Two plates of the same measures with their holes in other places are two pieces.
        private static string GridOf(SteelBeamPlate plate) => plate.Holes is not { } holes ? string.Empty
            : " (" + holes.Rows + " × " + holes.Columns
              + (holes.Rows > 1 ? ", paso " + SteelBeamNumbers.Inches(holes.Pitch) : string.Empty) + (holes.Columns > 1 ? ", gramil " + SteelBeamNumbers.Inches(holes.Gage) : string.Empty)
              + (holes.FirstRow is double first ? ", orilla " + SteelBeamNumbers.Inches(first) : string.Empty) + (holes.LowerRow is double lower ? ", y una fila a " + SteelBeamNumbers.Inches(lower) + " de abajo" : string.Empty) + ")";

        // What tells two beams of the same section apart in the total of the drawing: the same content always gives the same mark. The beam that receives it is not a part of it.
        private static string MarkOf(SteelBeamContent content) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(SteelBeamDocument.TextOf(content with
        {
            Left = content.Left with { ReceivingSectionId = null }, Right = content.Right with { ReceivingSectionId = null },
        })))).Substring(0, 6);
    }
}
