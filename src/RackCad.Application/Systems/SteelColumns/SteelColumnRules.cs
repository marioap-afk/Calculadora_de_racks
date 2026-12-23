using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.StructuralSections;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelColumns;

namespace RackCad.Application.Systems.SteelColumns
{
    /// <summary>What is worth a look of the anchors or of the holes of the cap, with the numbers of the ones it is about.</summary>
    public sealed record SteelColumnHoleNotice(string Text, IReadOnlyList<int> Numbers);

    /// <summary>
    /// I-88: what is wrong with a column. An error keeps it from being drawn: a measure with which there is no piece. A notice does not (D-16): it can be made, and it is worth a
    /// look. Both come from the pieces in their place (<see cref="SteelColumnParts"/>).
    /// </summary>
    public static class SteelColumnRules
    {
        public const double LeastHeight = 6;

        public const double MostHeight = 2400;

        /// <summary>The largest measure of a plate, a gusset or a stiffener.</summary>
        public const double MostMeasure = SteelBeamRules.MostMeasure;

        public const double MostThickness = SteelBeamRules.MostThickness;

        public const int MostCount = SteelBeamRules.MostCount;

        public const int MostGroupHoles = SteelBeamRules.MostGroupHoles;

        /// <summary>The rows of anchors, or of holes of the cap, that fit in a list to read.</summary>
        public const int MostRows = 12;

        private const double NutRoom = SteelBeamRules.NutRoom;

        private const double EdgeDiameters = SteelBeamRules.EdgeDiameters;

        /// <summary>The bolts of a plate on the web of a beam are at most this far from the column: with more it is not a conventional one, which lets the beam turn.</summary>
        public const double MostTabReach = 3.5;

        /// <summary>The thinnest grout the page takes: without it, the column has none.</summary>
        public const double LeastGrout = 0.125;

        /// <summary>The most room left over a beam for the plate of its flange.</summary>
        public const double MostShim = 2;

        /// <summary>OSHA 1926.755: a column has four anchors at least; a light post may have less.</summary>
        public const int LeastAnchors = 4;

        /// <summary>A column that can be read and opened, even with errors: none of its parts is missing.</summary>
        public static bool IsWhole(SteelColumn column) => column?.Content is { } content && !string.IsNullOrWhiteSpace(content.SectionId)
            && Has(content.Gussets) && Has(content.Arrivals) && Has(content.Stiffeners) && Has(content.HoleGroups) && content.Arrivals.All(IsWhole);

        private static bool Has<T>(IReadOnlyList<T> all) where T : class => all != null && all.All(one => one != null);

        private static bool IsWhole(SteelColumnArrival arrival) => SteelBeamRules.IsWhole(new SteelBeam { Content = arrival.Beam }) && arrival.Kind switch
        {
            SteelColumnArrivalKind.Seat => !string.IsNullOrWhiteSpace(arrival.Seat?.SectionId),
            SteelColumnArrivalKind.ShearTab => arrival.Tab != null,
            SteelColumnArrivalKind.Bracket => arrival.Bracket != null,
            SteelColumnArrivalKind.FlangePlates => arrival.FlangePlates != null && arrival.Tab != null,
            _ => true,
        };

        // ------------------------------------------------------------------ the errors

        /// <summary>Why the column cannot be drawn; none when it can.</summary>
        public static IReadOnlyList<string> ErrorsOf(SteelColumn column, StructuralSectionCatalog catalog)
        {
            if (!IsWhole(column)) return new[] { "A la columna le faltan datos: elige su perfil." };
            var content = column.Content;
            var errors = new List<string>();
            var section = SteelColumnSection.Of(content, catalog);
            if (section == null) errors.Add("El perfil «" + content.SectionId + "» no está en el catálogo, o no trae sus medidas: elige otro.");
            if (content.Rotation is not (0 or 90 or 180 or 270)) errors.Add("La posición del perfil no es una de las que se dibujan.");
            if (!Between(column.Height, LeastHeight, MostHeight)) errors.Add("El alto va de " + SteelBeamNumbers.Plain(LeastHeight) + " a " + SteelBeamNumbers.Plain(MostHeight) + " in.");
            if (content.Base != null) errors.AddRange(BaseErrors(content.Base).Select(error => "Placa base: " + error));
            if (content.Cap != null) errors.AddRange(CapErrors(content.Cap).Select(error => "Tapa: " + error));
            void Each<T>(string what, IReadOnlyList<T> all, Func<T, IEnumerable<string>> of)
            {
                for (var at = 0; at < all.Count; at++) errors.AddRange(of(all[at]).Select(error => what + " " + (at + 1) + ": " + error));
            }

            Each("Cartabones", content.Gussets, GussetErrors);
            Each("Viga", content.Arrivals, arrival => ArrivalErrors(arrival, catalog));
            Each("Atiesadores", content.Stiffeners, stiffener => StiffenerErrors(stiffener, content.Arrivals.Count));
            Each("Troqueles", content.HoleGroups, GroupErrors);
            if (errors.Count > 0) return errors;

            // With every measure right, what only the pieces in their place say.
            var parts = SteelColumnParts.Of(column, catalog);
            if (parts.CutLength < 1) errors.Add("La placa base y la tapa no dejan alto para el perfil.");
            bool Touches(double x, double z, double width, double depth) => Math.Abs(x) < (width + section.Width) / 2 - 1e-6 && Math.Abs(z) < (depth + section.Deep) / 2 - 1e-6;
            if (content.Base is { } plate && !Touches(plate.MoveX, plate.MoveZ, plate.Width, plate.Depth)) errors.Add("Placa base: no toca la columna: revisa cuánto se corre.");
            if (content.Cap is { } cap && !Touches(cap.MoveX, cap.MoveZ, cap.Width, cap.Depth)) errors.Add("Tapa: no toca la columna: revisa cuánto se corre.");
            Each("Cartabones", content.Gussets, gusset => GussetErrors(gusset, parts));
            foreach (var arrival in parts.Arrivals.Where(arrival => arrival.To <= parts.ProfileStart + 1e-6 || arrival.From >= parts.ProfileEnd - 1e-6))
                errors.Add("Viga " + (arrival.Index + 1) + ": queda fuera de la columna, que va de " + SteelBeamNumbers.Inches(parts.ProfileStart) + " a " + SteelBeamNumbers.Inches(parts.ProfileEnd) + " de alto.");
            if (content.Stiffeners.Count > 0 && !section.TakesStiffeners)
                errors.Add("Un " + SteelBeamRules.FamilyName(section.Definition.Family) + " no lleva atiesadores: no tiene alma y patines donde ponerlos. Quítalos o elige un IPR (W), un S o un canal.");
            else
                Each("Atiesadores", content.Stiffeners, stiffener => StiffenerErrors(stiffener, parts));
            Each("Troqueles", content.HoleGroups, group => !section.HolePlaces().Any(place => place.Place == group.Place) ? new[] { "este perfil no tiene esa parte: elige dónde van." } : Array.Empty<string>());
            return errors;
        }

        private static IEnumerable<string> BaseErrors(SteelColumnBasePlate plate)
        {
            foreach (var error in PlateErrors(plate.Width, plate.Depth, plate.Thickness, plate.MoveX, plate.MoveZ)) yield return error;
            if (SteelColumnAnchorSize.Of(plate.AnchorDiameter) == null) yield return "su ancla no es una de las de la tabla: elige otra.";
            else if (plate.HoleDiameter is double hole && !(hole >= plate.AnchorDiameter && hole <= 12)) yield return "el barreno no puede ser más chico que el ancla, ni pasar de 12 in.";
            if (!Between(plate.AnchorsAcross, 1, MostRows) || !Between(plate.AnchorsDeep, 1, MostRows)) yield return "las anclas van de 1 a " + MostRows + " filas de cada lado.";
            if (!Between(plate.EdgeX, 0, MostMeasure) || !Between(plate.EdgeZ, 0, MostMeasure)) yield return "la orilla de las anclas no se puede dibujar.";
            else if ((plate.AnchorsAcross > 1 && plate.Width - 2 * plate.EdgeX <= 0) || (plate.AnchorsDeep > 1 && plate.Depth - 2 * plate.EdgeZ <= 0)) yield return "hay anclas en el mismo lugar o cruzadas: la orilla es muy grande para la placa.";
            if (!Between(plate.Grout, 0, 12)) yield return "el grout va de 0 a 12 in.";
            if (plate.GroutHole is { } grout && (!Between(grout.Diameter, 0.05, 12) || !Between(grout.X, -MostMeasure, MostMeasure) || !Between(grout.Z, -MostMeasure, MostMeasure))) yield return "el barreno para el grout no se puede dibujar.";
        }

        private static IEnumerable<string> CapErrors(SteelColumnCap cap)
        {
            foreach (var error in PlateErrors(cap.Width, cap.Depth, cap.Thickness, cap.MoveX, cap.MoveZ)) yield return error;
            if (cap.Holes is not { } holes) yield break;
            if (!Between(holes.Diameter, 0.05, 12)) yield return DiameterError;
            if (!Between(holes.Across, 1, MostRows) || !Between(holes.Deep, 1, MostRows)) yield return "los barrenos van de 1 a " + MostRows + " filas de cada lado.";
            if (!Between(holes.SpacingX, 0, MostMeasure) || !Between(holes.SpacingZ, 0, MostMeasure)) yield return "la separación de los barrenos no se puede dibujar.";
            else if ((holes.Across > 1 && holes.SpacingX <= 0) || (holes.Deep > 1 && holes.SpacingZ <= 0)) yield return NoSpacingError;
        }

        private static IEnumerable<string> PlateErrors(double width, double depth, double thickness, double moveX, double moveZ)
        {
            if (!Measure(width) || !Measure(depth)) yield return "necesita sus dos medidas, de más de 0 a " + SteelBeamNumbers.Plain(MostMeasure) + " in.";
            if (!Between(thickness, 0.01, MostThickness)) yield return ThicknessError;
            if (!Between(moveX, -MostMeasure, MostMeasure) || !Between(moveZ, -MostMeasure, MostMeasure)) yield return "su lugar no se puede dibujar.";
        }

        private static IEnumerable<string> GussetErrors(SteelColumnGusset gusset)
        {
            if (!Between(gusset.Thickness, 0.01, MostThickness)) yield return ThicknessError;
            if (!Between(gusset.Count, 1, MostCount)) yield return "van de 1 a " + MostCount + " en cada cara.";
            if (!Measure(gusset.Along) || !Measure(gusset.Tall)) yield return "sus dos lados van de más de 0 a " + SteelBeamNumbers.Plain(MostMeasure) + " in.";
            if (!Between(gusset.Spacing, 0, MostMeasure) || (gusset.Count > 1 && gusset.Spacing <= gusset.Thickness)) yield return "se enciman: la separación tiene que ser mayor que su espesor.";
            if (!Between(gusset.Clip, 0, MostMeasure)) yield return "su chaflán no se puede dibujar.";
        }

        private static IEnumerable<string> GussetErrors(SteelColumnGusset gusset, SteelColumnParts parts)
        {
            if (gusset.Place == SteelColumnPlace.FlangeTips && !parts.Section.HasTips) yield return "este perfil no tiene patines a los dos lados del alma: elige dónde van.";
            if (gusset.Tall > parts.CutLength) yield return "son más altos que la columna.";
            if (gusset.Clip > SteelColumnParts.MostClipOf(gusset) + 1e-6) yield return ClipError(SteelColumnParts.MostClipOf(gusset));
        }

        private static IEnumerable<string> ArrivalErrors(SteelColumnArrival arrival, StructuralSectionCatalog catalog)
        {
            if (!Between(arrival.At, 0, MostHeight)) yield return "su altura no se puede dibujar.";
            var beam = SteelBeamParts.Of(new SteelBeam { Length = SteelBeamEditing.StartLength, Content = arrival.Beam }, catalog);
            if (beam == null)
            {
                yield return "el perfil «" + arrival.Beam.SectionId + "» no está en el catálogo, o no trae sus medidas: elige otra viga.";
                yield break;
            }

            switch (arrival.Kind)
            {
                case SteelColumnArrivalKind.BeamPlate when beam.PlateAt(arrival.AtRightEnd)?.Kind != SteelBeamEndKind.EndPlate: yield return "ese extremo de la viga no lleva placa de extremo: elige qué lleva la columna."; break;
                case SteelColumnArrivalKind.BeamAngles when !beam.AnglesAt(arrival.AtRightEnd).Any(): yield return "ese extremo de la viga no lleva ángulos de conexión: elige qué lleva la columna."; break;
                case SteelColumnArrivalKind.Seat:
                    var seat = arrival.Seat;
                    if (!catalog.TryGetById(seat.SectionId, out var angle) || angle.Dimensions is not AngleSectionDimensions { LongLeg: not null, ShortLeg: not null, Thickness: not null }) yield return "el ángulo «" + seat.SectionId + "» no está en el catálogo: elige otro.";
                    if (!Between(seat.Length, 2, MostMeasure)) yield return "el largo del asiento va de 2 a " + SteelBeamNumbers.Plain(MostMeasure) + " in.";
                    else if (seat.IsBolted && seat.Length / 2 - 1.25 <= seat.HoleDiameter / 2) yield return "el asiento es muy corto para atornillarlo a la columna.";
                    if (seat.StiffenerThickness is double thickness && !Between(thickness, 0.01, MostThickness)) yield return ThicknessError;
                    foreach (var error in RestErrors(seat.HoleDiameter, seat.Gage, seat.FromColumn)) yield return error;
                    break;
                case SteelColumnArrivalKind.ShearTab:
                    foreach (var error in TabErrors(arrival.Tab)) yield return error;
                    break;
                case SteelColumnArrivalKind.FlangePlates:
                    var plates = arrival.FlangePlates;
                    if (!Measure(plates.Width) || !Measure(plates.Reach)) yield return "las placas de los patines necesitan sus dos medidas, de más de 0 a " + SteelBeamNumbers.Plain(MostMeasure) + " in.";
                    if (!Between(plates.Thickness, 0.01, MostThickness)) yield return ThicknessError;
                    if (!Between(plates.Shim, 0, MostShim)) yield return "la holgura sobre la viga va de 0 a " + SteelBeamNumbers.Plain(MostShim) + " in.";
                    if (!Between(plates.HoleDiameter, 0.05, 12)) yield return DiameterError;
                    if (!Between(plates.Rows, 1, MostCount)) yield return "los barrenos van de 1 a " + MostCount + " filas.";
                    if (!Between(plates.Pitch, 0, MostMeasure) || !Measure(plates.Gage) || !Measure(plates.FromColumn)) yield return "el lugar de los barrenos de la viga no se puede dibujar.";
                    else if (plates.Rows > 1 && plates.Pitch <= 0) yield return NoSpacingError;
                    foreach (var error in TabErrors(arrival.Tab)) yield return error;
                    break;
                case SteelColumnArrivalKind.Bracket:
                    var bracket = arrival.Bracket;
                    if (!Measure(bracket.Width) || !Measure(bracket.Reach) || !Measure(bracket.RibHeight)) yield return "la ménsula necesita su ancho, cuánto sale y el alto de sus cartabones, de más de 0 a " + SteelBeamNumbers.Plain(MostMeasure) + " in.";
                    if (!Between(bracket.Thickness, 0.01, MostThickness) || !Between(bracket.RibThickness, 0.01, MostThickness)) yield return ThicknessError;
                    if (!Between(bracket.Ribs, 1, MostRows)) yield return "los cartabones de la ménsula van de 1 a " + MostRows + ".";
                    if (!Between(bracket.RibSpacing, 0, MostMeasure) || (bracket.Ribs > 1 && bracket.RibSpacing <= bracket.RibThickness)) yield return "los cartabones de la ménsula se enciman: sepáralos más.";
                    foreach (var error in RestErrors(bracket.HoleDiameter, bracket.Gage, bracket.FromColumn)) yield return error;
                    break;
            }
        }

        private static IEnumerable<string> TabErrors(SteelColumnTab tab)
        {
            if (!Measure(tab.Width) || !Measure(tab.Height)) yield return "la placa necesita sus dos medidas, de más de 0 a " + SteelBeamNumbers.Plain(MostMeasure) + " in.";
            if (!Between(tab.Thickness, 0.01, MostThickness)) yield return ThicknessError;
            if (!Between(tab.HoleDiameter, 0.05, 12)) yield return DiameterError;
            if (!Between(tab.Rows, 1, MostCount)) yield return "los barrenos van de 1 a " + MostCount + " filas.";
            if ((tab.Top is double top && !Between(top, 0, MostMeasure)) || !Between(tab.Pitch, 0, MostMeasure) || !Between(tab.FirstRow, 0, MostMeasure) || !Measure(tab.FromColumn)) yield return "el lugar de la placa o de sus barrenos no se puede dibujar.";
            else if (tab.Rows > 1 && tab.Pitch <= 0) yield return NoSpacingError;
        }

        private static IEnumerable<string> RestErrors(double diameter, double gage, double fromColumn)
        {
            if (!Between(diameter, 0.05, 12)) yield return DiameterError;
            if (!Measure(gage) || !Measure(fromColumn)) yield return "el lugar de los barrenos de la viga no se puede dibujar.";
        }

        private static IEnumerable<string> StiffenerErrors(SteelColumnStiffener stiffener, int arrivals)
        {
            if (stiffener.Arrival is int arrival && !(arrival >= 0 && arrival < arrivals)) yield return "la viga que siguen ya no está: elige dónde van.";
            if (!Between(stiffener.Thickness, 0.01, MostThickness)) yield return ThicknessError;
            if (!Between(stiffener.At, 0, MostHeight)) yield return "su altura no se puede dibujar.";
            if (!Between(stiffener.Clip, 0, MostMeasure)) yield return "su chaflán no se puede dibujar.";
        }

        private static IEnumerable<string> StiffenerErrors(SteelColumnStiffener stiffener, SteelColumnParts parts)
        {
            if (parts.HeightsOf(stiffener).Any(y => y - stiffener.Thickness / 2 < parts.ProfileStart - 1e-6 || y + stiffener.Thickness / 2 > parts.ProfileEnd + 1e-6)) yield return "alguno queda fuera del perfil.";
            if (stiffener.Clip > parts.MostStiffenerClip + 1e-6) yield return ClipError(parts.MostStiffenerClip);
        }

        private static IEnumerable<string> GroupErrors(SteelColumnHoleGroup group)
        {
            if (!Between(group.Diameter, 0.05, 48)) yield return "su diámetro va de 0.05 a 48 in.";
            if (group.SlotLength is double slot && !(slot >= group.Diameter && slot <= MostMeasure)) yield return "el largo de un troquel ovalado no puede ser menor que su ancho.";
            if (!Between(group.Across, 1, MostCount) || !Between(group.Rows, 1, MostCount) || !Between(group.Count, 1, MostGroupHoles)) yield return "sus filas, los de cada fila y sus veces empiezan en 1, y los dos primeros llegan a " + MostCount + ".";
            else if (group.Across * group.Rows * group.Count > MostGroupHoles) yield return "son más de " + MostGroupHoles + " troqueles: divídelos en varios grupos.";
            if (!Between(group.Gage, 0, MostMeasure) || !Between(group.Pitch, 0, MostHeight) || !Between(group.Every, 0, MostHeight)) yield return "su separación no se puede dibujar.";
            else if ((group.Across > 1 && group.Gage <= 0) || (group.Rows > 1 && group.Pitch <= 0) || (group.Count > 1 && group.Every <= 0)) yield return "hay troqueles en el mismo lugar: escribe cada cuánto van.";
            if (!Between(group.At, 0, MostHeight)) yield return "su lugar no se puede dibujar.";
        }

        private static string ClipError(double most) => "su chaflán no cabe en la placa: va hasta " + SteelBeamNumbers.Inches(Math.Floor(most * 16) / 16) + ".";

        private const string NoSpacingError = "hay barrenos en el mismo lugar: escribe cada cuánto van.";

        private const string DiameterError = "el diámetro de los barrenos va de 0.05 a 12 in.";

        private static readonly string ThicknessError = "el espesor va de 0.01 a " + SteelBeamNumbers.Plain(MostThickness) + " in.";

        private static bool Measure(double value) => value > 0 && Between(value, 0, MostMeasure);

        private static bool Between(double value, double least, double most) => value >= least && value <= most; // false for NaN

        // ------------------------------------------------------------------ the notices

        /// <summary>
        /// The notices a column has because of its height: the ones the same column would not have if it were very tall. They are what the page could not say of a column that follows
        /// a template.
        /// </summary>
        public static IReadOnlyList<string> HeightNoticesOf(SteelColumn column, StructuralSectionCatalog catalog) => NoticesOf(column, catalog).Except(NoticesOf(column with { Height = MostHeight }, catalog)).ToArray();

        /// <summary>What is worth a look in a column that can be drawn.</summary>
        public static IReadOnlyList<string> NoticesOf(SteelColumn column, StructuralSectionCatalog catalog) => NoticesOf(SteelColumnParts.Of(column, catalog));

        public static IReadOnlyList<string> NoticesOf(SteelColumnParts parts)
        {
            if (parts == null) return Array.Empty<string>();
            var content = parts.Column.Content;
            var notices = new List<string>();
            notices.AddRange(BaseNoticesOf(parts).Select(notice => "Placa base: " + notice.Text));
            void Each(string what, int count, Func<SteelColumnParts, int, IReadOnlyList<string>> of)
            {
                for (var at = 0; at < count; at++) notices.AddRange(of(parts, at).Select(notice => what + " " + (at + 1) + ": " + notice));
            }

            Each("Cartabones", content.Gussets.Count, GussetNoticesOf);
            notices.AddRange(CapNoticesOf(parts).Select(notice => "Tapa: " + notice.Text));
            Each("Viga", content.Arrivals.Count, ArrivalNoticesOf);
            Each("Atiesadores", content.Stiffeners.Count, StiffenerNoticesOf);
            Each("Troqueles", content.HoleGroups.Count, GroupNoticesOf);
            return notices;
        }

        // Whether a square with that half side, around a place, is over a box; sharing an edge is not.
        private static bool IsOver(SteelColumnBox box, double x, double z, double half) => x + half > box.MinX + 1e-6 && x - half < box.MaxX - 1e-6 && z + half > box.MinZ + 1e-6 && z - half < box.MaxZ - 1e-6;

        private static IEnumerable<SteelColumnBox> Steel(SteelColumnSection section) => section.Boxes.Where(box => box.Part != SteelBeamSectionPart.Bore);

        private static bool IsInTube(SteelColumnSection section, double x, double z) => section.Boxes.Any(box => box.Part == SteelBeamSectionPart.Bore && IsOver(box, x, z, 0));

        // «el ancla 1 queda…», «las anclas 1 y 2 quedan…».
        private static void Say(List<SteelColumnHoleNotice> notices, IEnumerable<SteelColumnPlacedHole> holes, string one, string many, string isSo, string areSo)
        {
            var numbers = holes.Select(hole => hole.Number).ToArray();
            if (numbers.Length > 0) notices.Add(new SteelColumnHoleNotice((numbers.Length == 1 ? one : many) + " " + SteelBeamNumbers.Listed(numbers) + " " + (numbers.Length == 1 ? isSo : areSo), numbers));
        }

        // The section goes past a plate.
        private static bool IsPast(SteelColumnSection section, double width, double depth, double moveX, double moveZ) =>
            section.Width / 2 > width / 2 - Math.Abs(moveX) + 1e-6 || section.Deep / 2 > depth / 2 - Math.Abs(moveZ) + 1e-6;

        private static double Edge(SteelColumnPlacedHole hole, double width, double depth, double moveX, double moveZ) => Math.Min(width / 2 - Math.Abs(hole.X - moveX), depth / 2 - Math.Abs(hole.Z - moveZ));

        /// <summary>What is to say of the base plate and its anchors.</summary>
        public static IReadOnlyList<SteelColumnHoleNotice> BaseNoticesOf(SteelColumnParts parts)
        {
            var notices = new List<SteelColumnHoleNotice>();
            if (parts.Column.Content.Base is not { } plate || parts.AnchorSize is not { } size) return notices;
            void Only(string text) => notices.Add(new SteelColumnHoleNotice(text, Array.Empty<int>()));
            void SayOf(Func<SteelColumnPlacedHole, bool> isSo, string one, string many) => Say(notices, parts.Anchors.Where(isSo), "el ancla", "las anclas", one, many);
            var (section, half, radius) = (parts.Section, size.Washer / 2, parts.AnchorHole / 2);
            double EdgeOf(SteelColumnPlacedHole anchor) => Edge(anchor, plate.Width, plate.Depth, plate.MoveX, plate.MoveZ);
            if (IsPast(section, plate.Width, plate.Depth, plate.MoveX, plate.MoveZ)) Only("el perfil se sale de la placa.");
            if (parts.Anchors.Count < LeastAnchors) Only("lleva " + parts.Anchors.Count + (parts.Anchors.Count == 1 ? " ancla" : " anclas") + ": OSHA pide cuatro como mínimo en una columna. Un poste ligero puede llevar menos.");
            SayOf(anchor => EdgeOf(anchor) < radius - 1e-6, "queda fuera de la placa.", "quedan fuera de la placa.");
            var washer = "tan a la orilla que su rondana, de " + SteelBeamNumbers.Inches(size.Washer) + ", se sale de la placa.";
            SayOf(anchor => EdgeOf(anchor) >= radius - 1e-6 && EdgeOf(anchor) < half - 1e-6, "queda " + washer, "quedan " + washer);
            bool HitsSteel(SteelColumnPlacedHole anchor) => Steel(section).Any(box => IsOver(box, anchor.X, anchor.Z, half));
            SayOf(HitsSteel, "choca con el perfil: no cabe su rondana.", "chocan con el perfil: no caben sus rondanas.");
            SayOf(anchor => !HitsSteel(anchor) && IsInTube(section, anchor.X, anchor.Z), "queda dentro del tubo: no se puede apretar.", "quedan dentro del tubo: no se pueden apretar.");
            var feet = parts.Gussets.Where(gusset => !parts.Column.Content.Gussets[gusset.Group].IsAtTop).Select(gusset => gusset.Foot(parts.Column.Content.Gussets[gusset.Group])).ToArray();
            SayOf(anchor => feet.Any(foot => IsOver(foot, anchor.X, anchor.Z, half)), "choca con un cartabón: no cabe su rondana.", "chocan con un cartabón: no caben sus rondanas.");
            if (parts.Anchors.Any(one => parts.Anchors.Any(other => other.Number > one.Number && Math.Abs(one.X - other.X) < size.Washer - 1e-6 && Math.Abs(one.Z - other.Z) < size.Washer - 1e-6))) Only("las rondanas de las anclas se enciman: sepáralas más.");
            if (plate.GroutHole is { } grout)
            {
                if (Steel(section).Any(box => IsOver(box, grout.X, grout.Z, grout.Diameter / 2))) Only("el barreno para el grout cae sobre el perfil.");
                if (Edge(new SteelColumnPlacedHole(0, grout.X, grout.Z), plate.Width, plate.Depth, plate.MoveX, plate.MoveZ) < grout.Diameter / 2 - 1e-6) Only("el barreno para el grout queda fuera de la placa.");
                if (parts.Anchors.Any(anchor => Math.Max(Math.Abs(anchor.X - grout.X), Math.Abs(anchor.Z - grout.Z)) < half + grout.Diameter / 2 - 1e-6)) Only("el barreno para el grout queda junto a un ancla.");
            }

            return notices;
        }

        /// <summary>What is to say of a group of gussets.</summary>
        public static IReadOnlyList<string> GussetNoticesOf(SteelColumnParts parts, int group)
        {
            var notices = new List<string>();
            var gusset = parts.Column.Content.Gussets[group];
            var placed = parts.Gussets.Where(one => one.Group == group).ToArray();
            if (placed.Length == 0) return notices;
            var feet = placed.Select(one => one.Foot(gusset)).ToArray();
            void Past(double width, double depth, double moveX, double moveZ, string of)
            {
                var past = feet.Max(foot => new[] { moveX - width / 2 - foot.MinX, foot.MaxX - moveX - width / 2, moveZ - depth / 2 - foot.MinZ, foot.MaxZ - moveZ - depth / 2 }.Max());
                if (past > 1e-6) notices.Add("se salen " + SteelBeamNumbers.Inches(Math.Round(past, 4)) + " de " + of + ".");
            }

            if (gusset.IsAtTop)
            {
                if (parts.Column.Content.Cap is not { } cap) notices.Add("van bajo la tapa y la columna no la lleva: ponla en «Punta».");
                else
                {
                    Past(cap.Width, cap.Depth, cap.MoveX, cap.MoveZ, "la tapa");
                    if (cap.Holes is { } holes && parts.CapHoles.Any(hole => feet.Any(foot => IsOver(foot, hole.X, hole.Z, holes.Diameter / 2 + NutRoom)))) notices.Add("quedan junto a un barreno de la tapa: no entra la tuerca.");
                }
            }
            else if (parts.Column.Content.Base is not { } plate) notices.Add("sin placa base, se sueldan a la pieza donde se apoya la columna.");
            else
            {
                Past(plate.Width, plate.Depth, plate.MoveX, plate.MoveZ, "la placa base");
                if (parts.AnchorSize is { } size && parts.Anchors.Any(anchor => feet.Any(foot => IsOver(foot, anchor.X, anchor.Z, size.Washer / 2)))) notices.Add("estorban a la rondana de un ancla.");
            }

            var room = placed[0].Room;
            if (gusset.Place != SteelColumnPlace.FlangeTips && (gusset.Count - 1) * gusset.Spacing + gusset.Thickness > room.Width + 1e-6) notices.Add("no caben a lo ancho: ahí hay " + SteelBeamNumbers.Inches(Math.Round(room.Width, 4)) + ".");
            if (parts.Arrivals.Any(arrival => (gusset.IsAtTop ? Math.Max(arrival.To, arrival.Top) > parts.ProfileEnd - gusset.Tall + 1e-6 : arrival.From < parts.ProfileStart + gusset.Tall - 1e-6) && placed.Any(one => one.Room.Face == arrival.Room.Face))) notices.Add("llegan a la altura de lo que recibe a una viga: revisa que no se estorben.");
            var others = Enumerable.Range(0, parts.Column.Content.Gussets.Count).Where(other => other != group && parts.Column.Content.Gussets[other].IsAtTop == gusset.IsAtTop && parts.Gussets.Where(one => one.Group == other).Any(one => placed.Any(own => Meet(own.Foot(gusset), one.Foot(parts.Column.Content.Gussets[other]))))).Select(other => other + 1).ToArray();
            if (others.Length > 0) notices.Add("se enciman con los del grupo " + SteelBeamNumbers.Listed(others) + ".");
            return notices;
        }

        private static bool Meet(SteelColumnBox one, SteelColumnBox other) => one.MinX < other.MaxX - 1e-6 && other.MinX < one.MaxX - 1e-6 && one.MinZ < other.MaxZ - 1e-6 && other.MinZ < one.MaxZ - 1e-6;

        /// <summary>What is to say of the cap and its holes.</summary>
        public static IReadOnlyList<SteelColumnHoleNotice> CapNoticesOf(SteelColumnParts parts)
        {
            var notices = new List<SteelColumnHoleNotice>();
            if (parts.Column.Content.Cap is not { } cap) return notices;
            var section = parts.Section;
            if (IsPast(section, cap.Width, cap.Depth, cap.MoveX, cap.MoveZ)) notices.Add(new SteelColumnHoleNotice("el perfil se sale de la placa.", Array.Empty<int>()));
            if (cap.Holes is not { } holes) return notices;
            void SayOf(Func<SteelColumnPlacedHole, bool> isSo, string one, string many) => Say(notices, parts.CapHoles.Where(isSo), "el barreno", "los barrenos", one, many);
            var (radius, least) = (holes.Diameter / 2, EdgeDiameters * holes.Diameter);
            double EdgeOf(SteelColumnPlacedHole hole) => Edge(hole, cap.Width, cap.Depth, cap.MoveX, cap.MoveZ);
            SayOf(hole => EdgeOf(hole) < radius - 1e-6, "queda fuera de la placa.", "quedan fuera de la placa.");
            SayOf(hole => EdgeOf(hole) >= radius - 1e-6 && EdgeOf(hole) < least - 1e-6, "queda a menos de 1 1/2 diámetros de la orilla.", "quedan a menos de 1 1/2 diámetros de la orilla.");
            bool HitsSteel(SteelColumnPlacedHole hole) => Steel(section).Any(box => IsOver(box, hole.X, hole.Z, radius + NutRoom));
            SayOf(HitsSteel, "choca con el perfil: no entra la tuerca.", "chocan con el perfil: no entra la tuerca.");
            SayOf(hole => !HitsSteel(hole) && IsInTube(section, hole.X, hole.Z), "queda dentro del tubo: no se puede apretar.", "quedan dentro del tubo: no se pueden apretar.");
            var feet = parts.Gussets.Where(gusset => parts.Column.Content.Gussets[gusset.Group].IsAtTop).Select(gusset => gusset.Foot(parts.Column.Content.Gussets[gusset.Group])).ToArray();
            SayOf(hole => feet.Any(foot => IsOver(foot, hole.X, hole.Z, radius + NutRoom)), "queda junto a un cartabón: no entra la tuerca.", "quedan junto a un cartabón: no entra la tuerca.");
            if ((holes.Across > 1 && holes.SpacingX < holes.Diameter) || (holes.Deep > 1 && holes.SpacingZ < holes.Diameter)) notices.Add(new SteelColumnHoleNotice("los barrenos se enciman: sepáralos más.", parts.CapHoles.Select(hole => hole.Number).ToArray()));
            if (parts.CapBeam is { } beam)
            {
                // The front of the beam looks to the front of the column, or to its right when it runs deep.
                double Off(SteelColumnPlacedHole hole) => cap.BeamRunsDeep ? hole.X : hole.Z;
                if (beam.TakesStiffeners) SayOf(hole => beam.WebBoxes.Any(web => Off(hole) > web.MinZ - radius - NutRoom + 1e-6 && Off(hole) < web.MaxZ + radius + NutRoom - 1e-6), "queda bajo el alma de la viga de encima.", "quedan bajo el alma de la viga de encima.");
                else if (beam.Definition.Family == StructuralSectionFamily.HssRectangular) notices.Add(new SteelColumnHoleNotice("la viga de encima es un tubo: por dentro no se puede apretar la tuerca.", Array.Empty<int>()));
                SayOf(hole => Math.Abs(Off(hole)) > beam.Width / 2 - radius + 1e-6, "queda fuera de la viga de encima: solo si la viga trae su placa de apoyo.", "quedan fuera de la viga de encima: solo si la viga trae su placa de apoyo.");
            }

            return notices;
        }

        /// <summary>What is to say of what the column has for a beam.</summary>
        public static IReadOnlyList<string> ArrivalNoticesOf(SteelColumnParts parts, int index)
        {
            var notices = new List<string>();
            if (parts.ArrivalAt(index) is not { } placed) return notices;
            var (arrival, room, section, beam) = (placed.Arrival, placed.Room, parts.Section, placed.Beam.Section);
            var isBetween = room.IsBetweenFlanges;
            string Wide(double value) => SteelBeamNumbers.Inches(Math.Round(value, 4));
            if (placed.Top > parts.Column.Height + 1e-6) notices.Add("queda " + Wide(placed.Top - parts.Column.Height) + " más arriba que la punta de la columna.");
            else if (placed.To > parts.ProfileEnd + 1e-6) notices.Add(arrival.Kind is SteelColumnArrivalKind.Seat or SteelColumnArrivalKind.Bracket ? "el ángulo de arriba no cabe: ahí termina el perfil. Quítalo o baja la viga." : "lo que la recibe pasa de donde termina el perfil.");
            if (Math.Min(placed.From, placed.Bottom) < parts.ProfileStart - 1e-6) notices.Add("choca con la base de la columna.");

            var (hasPlate, hasAngles) = (placed.Beam.PlateAt(arrival.AtRightEnd) is { Kind: SteelBeamEndKind.EndPlate, Holes.Count: > 0 }, placed.Beam.AnglesAt(arrival.AtRightEnd).Any());
            if (hasPlate && arrival.Kind != SteelColumnArrivalKind.BeamPlate) notices.Add("la viga trae placa en ese extremo y la columna no lleva sus barrenos.");
            if (hasAngles && arrival.Kind != SteelColumnArrivalKind.BeamAngles) notices.Add("la viga trae ángulos en ese extremo y la columna no lleva sus barrenos.");
            if (placed.Holes.Count > 0)
            {
                var radius = placed.Holes[0].Width / 2;
                var least = EdgeDiameters * 2 * radius;
                // A nut is at the other side of the web: also from the back of a channel, there it has the room its flanges leave.
                var half = (room.IsWeb ? section.Clear : room.Width) / 2;
                double Off(SteelColumnFaceHole hole) => Math.Abs(hole.Across - room.Middle);
                void SayOf(Func<SteelColumnFaceHole, bool> isSo, string one, string many)
                {
                    var count = placed.Holes.Count(isSo);
                    if (count > 0) notices.Add(count + (count == 1 ? " barreno " + one : " barrenos " + many));
                }

                SayOf(hole => Off(hole) > half - radius + 1e-6, "se sale de donde va: ahí hay " + Wide(2 * half) + " de ancho.", "se salen de donde van: ahí hay " + Wide(2 * half) + " de ancho.");
                bool IsNear(SteelColumnFaceHole hole) => Off(hole) <= half - radius + 1e-6 && half - Off(hole) < least - 1e-6;
                if (room.IsWeb) SayOf(IsNear, "queda junto a un patín de la columna: revisa que quepa la tuerca.", "quedan junto a un patín de la columna: revisa que quepa la tuerca.");
                else SayOf(IsNear, "queda a menos de 1 1/2 diámetros de la orilla.", "quedan a menos de 1 1/2 diámetros de la orilla.");
                SayOf(hole => IsByWeb(section, hole), "queda junto " + OtherOf(section) + " de la columna: no entra la tuerca.", "quedan junto " + OtherOf(section) + " de la columna: no entra la tuerca.");
                SayOf(hole => IsByStiffener(parts, hole), "queda junto a un atiesador de la columna: no entra la tuerca.", "quedan junto a un atiesador de la columna: no entra la tuerca.");
                if (section.IsTube) notices.Add("en un tubo no hay por dónde apretar la tuerca: hace falta tornillo ciego. Con placa de cortante, asiento soldado o ménsula no pasa.");
            }

            // Between the flanges what does not fit is in the way of them; on a flange, it only goes past it.
            void Fits(double width, string what)
            {
                if (width <= room.Width + 1e-6) return;
                notices.Add(isBetween ? what + " mide " + Wide(width) + " y entre los patines hay " + Wide(room.Width) + ": no cabe." : room.Corner != 0 ? what + " mide " + Wide(width) + " y dentro de la esquina hay " + Wide(room.Width) + ": choca con la otra ala."
                    : what + " sobresale: mide " + Wide(width) + " y ahí hay " + Wide(room.Width) + ".");
            }

            // What the beam brings at its end, which may not be in the middle.
            void FitsAt(string what, IEnumerable<double> sides)
            {
                var at = sides.Select(z => placed.Across(z) - room.Middle).ToArray();
                if (at.Length == 0) return;
                var reach = Math.Max(Math.Abs(at.Min()), Math.Abs(at.Max()));
                if (reach <= room.Width / 2 + 1e-6) return;
                // Inside of a corner it hits the other leg only at its side; at the other one it goes past the edge.
                var hits = room.Corner != 0 && (room.Corner < 0 ? -at.Min() : at.Max()) > room.Width / 2 + 1e-6;
                if (Math.Abs(at.Min() + at.Max()) < 1e-6) Fits(at.Max() - at.Min(), what);
                else notices.Add(what + " va corrida: llega a " + Wide(hits ? room.Corner < 0 ? -at.Min() : at.Max() : reach) + " del centro y " + (isBetween ? "el patín está a " + Wide(room.Width / 2) + ": no cabe." : "ahí hay " + Wide(room.Width / 2) + (hits ? ": choca con la otra ala." : ": sobresale.")));
            }

            if (arrival.Kind == SteelColumnArrivalKind.BeamPlate && placed.Beam.PlateAt(arrival.AtRightEnd) is { } plate) FitsAt("la placa de la viga", new[] { plate.Box.MinZ, plate.Box.MaxZ });
            if (arrival.Kind == SteelColumnArrivalKind.BeamAngles) FitsAt("la viga con sus ángulos", placed.Beam.AnglesAt(arrival.AtRightEnd).SelectMany(angle => angle.Outline).Select(point => point.Y));
            // A beam between the flanges needs its own cut as far as it goes between them; one that lies down has nothing to cut. Inside of a corner it is the same with the other leg.
            var inside = room.Past - SteelColumnParts.ShortOf(arrival);
            if (isBetween && beam.Width > room.Width - 0.5 + 1e-6 && inside > 1e-6 && new[] { true, false }.Any(isTop => !(placed.Beam.CopeAt(arrival.AtRightEnd, isTop)?.Length >= inside - 1e-6)))
                notices.Add("la viga mide " + Wide(beam.Width) + " de ancho y entre los patines hay " + Wide(room.Width) + (beam.TakesCopes ? ": hay que despatinarla." : ": no cabe."));
            if (room.Corner != 0 && beam.Width > room.Width + 1e-6 && inside > 1e-6) notices.Add("la viga mide " + Wide(beam.Width) + " de ancho y dentro de la esquina hay " + Wide(room.Width) + ": choca con la otra ala.");
            switch (arrival.Kind)
            {
                case SteelColumnArrivalKind.Seat when placed.Legs is { } legs:
                    var seat = arrival.Seat;
                    Fits(seat.Length, "el asiento");
                    if (beam.Width > seat.Length + 1e-6) notices.Add("la viga es más ancha que el asiento.");
                    if (legs.Out - seat.FromColumn < EdgeDiameters * seat.HoleDiameter - 1e-6) notices.Add("los barrenos del asiento quedan a menos de 1 1/2 diámetros de su orilla.");
                    if (seat.FromColumn - legs.Thickness < seat.HoleDiameter / 2 + NutRoom - 1e-6) notices.Add("los barrenos del asiento quedan junto al lomo: no entra la tuerca.");
                    RestNotices(notices, beam, seat.Gage, seat.HoleDiameter, "del asiento");
                    // Under the leg the beam rests on, the first ones that go to the column.
                    if (seat.IsBolted && placed.Bottom - placed.Holes.Max(hole => hole.Y) < legs.Thickness + seat.HoleDiameter / 2 + NutRoom - 1e-6) notices.Add("el ala del asiento contra la columna es muy corta para atornillarla: no entra la tuerca.");
                    if (seat.StiffenerThickness is double under && seat.Gage / 2 - under / 2 < seat.HoleDiameter / 2 + NutRoom - 1e-6) notices.Add("los barrenos del asiento quedan junto a su cartabón: no entra la tuerca.");
                    break;
                case SteelColumnArrivalKind.ShearTab:
                    TabNotices(true);
                    break;
                case SteelColumnArrivalKind.FlangePlates:
                    var plates = arrival.FlangePlates;
                    Fits(plates.Width, "las placas de los patines");
                    if (plates.Reach - plates.FromColumn - (plates.Rows - 1) * plates.Pitch < EdgeDiameters * plates.HoleDiameter - 1e-6) notices.Add("los barrenos quedan a menos de 1 1/2 diámetros de la punta de las placas.");
                    if (plates.Width / 2 - plates.Gage / 2 < EdgeDiameters * plates.HoleDiameter - 1e-6) notices.Add("el gramil es muy ancho para las placas de los patines.");
                    if (plates.Rows > 1 && plates.Pitch < plates.HoleDiameter) notices.Add("los barrenos de los patines se enciman: sepáralos más.");
                    if (plates.FromColumn - SteelColumnParts.ShortOf(arrival) < EdgeDiameters * plates.HoleDiameter - 1e-6) notices.Add("la primera fila queda a menos de 1 1/2 diámetros de la punta de la viga.");
                    RestNotices(notices, beam, plates.Gage, plates.HoleDiameter, "de las placas");
                    TabNotices(false);
                    break;
                case SteelColumnArrivalKind.Bracket:
                    var bracket = arrival.Bracket;
                    Fits(bracket.Width, "la ménsula");
                    if (bracket.Ribs > 1 && (bracket.Ribs - 1) * bracket.RibSpacing + bracket.RibThickness > bracket.Width + 1e-6) notices.Add("los cartabones no caben a lo ancho de la ménsula.");
                    if (bracket.Reach - bracket.FromColumn < EdgeDiameters * bracket.HoleDiameter - 1e-6) notices.Add("los barrenos quedan a menos de 1 1/2 diámetros de la orilla de la ménsula.");
                    if (bracket.Width / 2 - bracket.Gage / 2 < EdgeDiameters * bracket.HoleDiameter - 1e-6) notices.Add("el gramil es muy ancho para la ménsula.");
                    if (SteelColumnParts.RibsOf(bracket).Any(across => Math.Abs(Math.Abs(across) - bracket.Gage / 2) < (bracket.RibThickness + bracket.HoleDiameter) / 2 + NutRoom - 1e-6)) notices.Add("los barrenos quedan junto a un cartabón: no entra la tuerca.");
                    RestNotices(notices, beam, bracket.Gage, bracket.HoleDiameter, "de la ménsula");
                    break;
            }

            // The plate of the web of the beam; the one of a joint that lets the beam turn is thin and close to the column.
            void TabNotices(bool turns)
            {
                var tab = arrival.Tab;
                var last = tab.FirstRow + (tab.Rows - 1) * tab.Pitch;
                // It is welded along its edge: against a wide beam that lies down, or a tube, it may be past the column.
                if (!isBetween && placed.WebSide + tab.Thickness - room.Middle > room.Width / 2 + 1e-6) notices.Add("la placa queda fuera de la columna, que ahí mide " + Wide(room.Width) + " de ancho: no hay a qué soldarla.");
                if (placed.IsBeamLying)
                {
                    if (placed.TabTop > placed.Top + 1e-6 || placed.TabTop - tab.Height < placed.Bottom - 1e-6) notices.Add("la placa es más alta que la viga, que va acostada.");
                }
                else if (placed.TabTop > placed.Top - beam.FlangeThickness - 0.4 || placed.TabTop - tab.Height < placed.Bottom + beam.FlangeThickness + 0.4) notices.Add("la placa no cabe entre los patines de la viga.");
                if (last + tab.HoleDiameter / 2 > tab.Height + 1e-6) notices.Add("las filas de barrenos no caben en la placa.");
                else if (tab.FirstRow < EdgeDiameters * tab.HoleDiameter - 1e-6 || tab.Height - last < EdgeDiameters * tab.HoleDiameter - 1e-6) notices.Add("hay barrenos a menos de 1 1/2 diámetros de la punta de la placa.");
                if (tab.Width - tab.FromColumn < EdgeDiameters * tab.HoleDiameter - 1e-6) notices.Add("los barrenos quedan a menos de 1 1/2 diámetros de la orilla de la placa.");
                if (tab.Rows > 1 && tab.Pitch < tab.HoleDiameter) notices.Add("los barrenos se enciman: sepáralos más.");
                if (isBetween && tab.FromColumn < room.Past + 0.75) notices.Add("los tornillos quedan " + (tab.FromColumn < room.Past ? "entre los patines" : "junto a la orilla de los patines") + " de la columna: revisa que entre la llave, o alarga la placa para que salga de ellos.");
                if (!turns) return;
                if (tab.FromColumn > MostTabReach + 1e-6) notices.Add("los tornillos quedan a más de " + SteelBeamNumbers.Inches(MostTabReach) + " de la columna: ya no es una placa convencional, que la revise quien calcula.");
                var most = BoltOf(tab.HoleDiameter) / 2 + 0.0625;
                if (tab.Thickness > most + 1e-6) notices.Add("con ese tornillo, más de " + Wide(most) + " de espesor no deja girar a la viga: que la revise quien calcula.");
            }

            var others = parts.Arrivals.Where(other => other.Index != index && other.Room.Face == room.Face && Math.Min(Math.Max(other.To, other.Top), Math.Max(placed.To, placed.Top)) - Math.Max(Math.Min(other.From, other.Bottom), Math.Min(placed.From, placed.Bottom)) > 1e-6).Select(other => other.Index + 1).ToArray();
            if (others.Length > 0) notices.Add((others.Length == 1 ? "se encima con la viga " : "se encima con las vigas ") + SteelBeamNumbers.Listed(others) + ".");
            if (room.IsWeb && parts.Stiffeners.Any(one => one.Room.Face == room.Face && one.Y > Math.Min(placed.From, placed.Bottom) && one.Y < Math.Max(placed.To, placed.Top))) notices.Add("un atiesador de la columna queda a la altura de esta viga: estorba.");
            return notices;
        }

        // The holes of the flange of a beam that rests on something.
        private static void RestNotices(List<string> notices, SteelBeamSection beam, double gage, double diameter, string of)
        {
            if (!beam.TakesStiffeners) return; // a tube, or an angle, has no flange with two halves
            if (!beam.IsUpright)
            {
                // Lying down, a W rests on the edges of its flanges, and so does a channel that opens down.
                bool HasSteel(double z) => beam.Boxes.Any(box => box.Part != SteelBeamSectionPart.Bore && box.MinY < -beam.Height + 1e-6 && z - diameter / 2 > box.MinZ - 1e-6 && z + diameter / 2 < box.MaxZ + 1e-6);
                if (!HasSteel(gage / 2) || !HasSteel(-gage / 2)) notices.Add("la viga va acostada: los barrenos " + of + " no caen en su acero.");
                return;
            }

            if (gage / 2 > beam.FlangeWidth / 2 - diameter / 2 + 1e-6) notices.Add("los barrenos " + of + " quedan fuera del patín de la viga.");
            if (beam.Definition.Family != StructuralSectionFamily.Channel && gage / 2 < beam.WebThickness / 2 + diameter / 2 + NutRoom - 1e-6) notices.Add("los barrenos " + of + " quedan bajo el alma de la viga.");
        }

        // A stiffener is at the other side of the web, and of the flanges, where the nut goes.
        private static bool IsByStiffener(SteelColumnParts parts, SteelColumnFaceHole hole) => parts.Stiffeners.Any(one => IsBy(parts, one, hole));

        // Behind a flange, only at its own side of the web.
        private static bool IsBy(SteelColumnParts parts, SteelColumnPlacedStiffener stiffener, SteelColumnFaceHole hole)
        {
            if (hole.Room.Part is not (SteelBeamSectionPart.Web or SteelBeamSectionPart.Flange)) return false;
            if (Math.Abs(stiffener.Y - hole.Y) >= hole.Height / 2 + parts.Column.Content.Stiffeners[stiffener.Group].Thickness / 2 + NutRoom - 1e-6) return false;
            var (at, side) = (hole.Room.At(0, hole.Across), stiffener.Room.At(1, 0));
            return hole.Room.IsWeb || parts.Section.IsChannel || at.X * side.X + at.Z * side.Z > 0;
        }

        private static string OtherOf(SteelColumnSection section) => section.IsAngle ? "a la otra ala" : "al alma";

        // The web of a W, or of a channel, is behind its flanges, where the nut goes, and so is a leg of an angle behind the other; the walls of a tube are said apart.
        private static bool IsByWeb(SteelColumnSection section, SteelColumnFaceHole hole)
        {
            if (hole.Room.Part is not (SteelBeamSectionPart.Flange or SteelBeamSectionPart.Leg)) return false;
            var web = section.Boxes.First(box => section.IsAngle ? !ReferenceEquals(box, hole.Room.Box) : box.Part == SteelBeamSectionPart.Web);
            var (x, z) = hole.Room.At(0, hole.Across);
            var room = hole.Width / 2 + NutRoom - 1e-6;
            return hole.Room.Face is SteelColumnFace.Right or SteelColumnFace.Left ? z > web.MinZ - room && z < web.MaxZ + room : x > web.MinX - room && x < web.MaxX + room;
        }

        /// <summary>The bolt of a standard hole.</summary>
        internal static double BoltOf(double hole) => hole - (hole > 1.1 ? 0.125 : 0.0625);

        /// <summary>What is to say of a group of stiffeners.</summary>
        public static IReadOnlyList<string> StiffenerNoticesOf(SteelColumnParts parts, int group)
        {
            var notices = new List<string>();
            var stiffener = parts.Column.Content.Stiffeners[group];
            var ones = parts.Stiffeners.Where(one => one.Group == group).ToArray();
            var half = stiffener.Thickness / 2;
            var hit = parts.Arrivals.Where(arrival => arrival.Room.IsWeb && ones.Any(one => one.Room.Face == arrival.Room.Face && one.Y > arrival.From && one.Y < arrival.To)).Select(arrival => arrival.Index + 1).ToArray();
            if (hit.Length > 0) notices.Add((hit.Length == 1 ? "chocan con lo que recibe a la viga " : "chocan con lo que recibe a las vigas ") + SteelBeamNumbers.Listed(hit) + ".");
            bool IsByOne(SteelColumnFaceHole hole) => ones.Any(one => IsBy(parts, one, hole));
            if (parts.GroupHoles.Any(hole => hole.Hole.Room.IsWeb && IsByOne(hole.Hole))) notices.Add("hay troqueles del alma junto a ellos: no entra la tuerca.");
            var nuts = parts.Arrivals.Where(arrival => arrival.Holes.Any(IsByOne)).Select(arrival => arrival.Index + 1).ToArray();
            if (nuts.Length > 0) notices.Add("quedan junto a los barrenos de " + (nuts.Length == 1 ? "la viga " : "las vigas ") + SteelBeamNumbers.Listed(nuts) + ": no entra la tuerca.");
            var others = parts.Stiffeners.Where(other => other.Group != group && ones.Any(one => one.Room.Face == other.Room.Face && Math.Abs(one.Y - other.Y) < half + parts.Column.Content.Stiffeners[other.Group].Thickness / 2 - 1e-6)).Select(other => other.Group + 1).Distinct().OrderBy(number => number).ToArray();
            if (others.Length > 0) notices.Add("se enciman con los del grupo " + SteelBeamNumbers.Listed(others) + ".");
            return notices;
        }

        /// <summary>What is to say of a group of holes.</summary>
        public static IReadOnlyList<string> GroupNoticesOf(SteelColumnParts parts, int group)
        {
            var notices = new List<string>();
            var (one, section, content) = (parts.Column.Content.HoleGroups[group], parts.Section, parts.Column.Content);
            var holes = parts.GroupHoles.Where(hole => hole.Group == group).Select(hole => hole.Hole).ToArray();
            void SayOf(Func<SteelColumnFaceHole, bool> isSo, string single, string many)
            {
                var count = holes.Count(isSo);
                if (count > 0) notices.Add(count + (count == 1 ? " troquel " + single : " troqueles " + many));
            }

            if (holes.Length == 0) return notices;
            var (radius, least, isWeb) = (one.Diameter / 2, EdgeDiameters * one.Diameter, holes[0].Room.IsWeb);
            double Edge(SteelColumnFaceHole hole) => hole.Room.Width / 2 - Math.Abs(hole.Across - hole.Room.Middle);
            SayOf(hole => Edge(hole) < radius - 1e-6, isWeb ? "no cabe entre los patines." : "se sale de la orilla.", isWeb ? "no caben entre los patines." : "se salen de la orilla.");
            SayOf(hole => Edge(hole) >= radius - 1e-6 && Edge(hole) < least - 1e-6, isWeb ? "queda junto a un patín: revisa que quepa la tuerca." : "queda a menos de 1 1/2 diámetros de la orilla.", isWeb ? "quedan junto a un patín: revisa que quepa la tuerca." : "quedan a menos de 1 1/2 diámetros de la orilla.");
            SayOf(hole => IsByWeb(section, hole), "queda junto " + OtherOf(section) + ": falta 1/4\" para la tuerca.", "quedan junto " + OtherOf(section) + ": falta 1/4\" para la tuerca.");
            SayOf(hole => hole.Y - hole.Height / 2 < parts.ProfileStart - 1e-6 || hole.Y + hole.Height / 2 > parts.ProfileEnd + 1e-6, "queda fuera del alto del perfil.", "quedan fuera del alto del perfil.");
            // A stiffener is behind a flange too, where the nut goes.
            SayOf(hole => IsByStiffener(parts, hole),
                "queda junto a un atiesador: no entra la tuerca.", "quedan junto a un atiesador: no entra la tuerca.");
            SayOf(hole => parts.Arrivals.Any(arrival => arrival.Room.Face == hole.Room.Face && hole.Y + hole.Height / 2 > arrival.From && hole.Y - hole.Height / 2 < arrival.To), "queda donde llega una viga.", "quedan donde llega una viga.");
            bool IsByGusset(SteelColumnFaceHole hole, bool isAtTop) => parts.Gussets.Any(gusset => content.Gussets[gusset.Group] is var each && each.IsAtTop == isAtTop && gusset.Room.Face == hole.Room.Face && each.Place != SteelColumnPlace.FlangeTips
                && (isAtTop ? hole.Y + hole.Height / 2 > parts.ProfileEnd - each.Tall : hole.Y - hole.Height / 2 < parts.ProfileStart + each.Tall) && Math.Abs(hole.Across - gusset.Across) < hole.Width / 2 + each.Thickness / 2 + NutRoom);
            SayOf(hole => IsByGusset(hole, false), "queda junto a un cartabón de la base.", "quedan junto a un cartabón de la base.");
            SayOf(hole => IsByGusset(hole, true), "queda junto a un cartabón de la tapa.", "quedan junto a un cartabón de la tapa.");
            var clashes = parts.HoleClashes;
            if (clashes.Contains((group, group))) notices.Add("se enciman: sepáralos más.");
            var others = clashes.Where(pair => pair.One != pair.Other && (pair.One == group || pair.Other == group)).Select(pair => (pair.One == group ? pair.Other : pair.One) + 1).ToArray();
            if (others.Length > 0) notices.Add("se enciman con los del grupo " + SteelBeamNumbers.Listed(others) + ".");
            if (section.IsTube) notices.Add("en un tubo solo se aprietan con tornillo ciego, tuerca remachable o varilla de lado a lado.");
            return notices;
        }
    }
}
