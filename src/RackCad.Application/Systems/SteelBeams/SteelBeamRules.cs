using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Geometry;
using RackCad.Application.StructuralSections;
using RackCad.Domain.Systems.SteelBeams;

namespace RackCad.Application.Systems.SteelBeams
{
    /// <summary>
    /// I-88: what is wrong with a beam. An error keeps it from being drawn: a measure with which there is no piece. A notice does not (D-16): it can be made, and it is worth a
    /// look. Both come from the pieces in their place (<see cref="SteelBeamParts"/>).
    /// </summary>
    public static class SteelBeamRules
    {
        public const double LeastLength = 6;

        public const double MostLength = 2400;

        /// <summary>The largest measure of a plate, a stiffener or a gusset.</summary>
        public const double MostMeasure = 240;

        public const double MostThickness = 6;

        public const int MostCount = 50;

        /// <summary>The holes one group may have.</summary>
        public const int MostGroupHoles = 1000;

        /// <summary>The room for a nut between the edge of its hole and the steel of the beam.</summary>
        public const double NutRoom = 0.25;

        /// <summary>The room the curve between the web and a flange takes, more or less: an angle that close to the flange may ride on it.</summary>
        public const double FilletRoom = 0.5;

        /// <summary>From the middle of a hole to the edge of its plate, at least so many times its diameter.</summary>
        public const double EdgeDiameters = 1.5;

        /// <summary>A content that can be read and opened, even with errors: none of its parts is missing.</summary>
        public static bool IsWhole(SteelBeam beam) => beam?.Content is { } content && !string.IsNullOrWhiteSpace(content.SectionId) && IsWhole(content.Left) && IsWhole(content.Right)
            && content.Stiffeners != null && content.Stiffeners.All(one => one != null) && content.Gussets != null && content.Gussets.All(one => one != null)
            && content.HoleGroups != null && content.HoleGroups.All(one => one != null);

        private static bool IsWhole(SteelBeamEnd end) => end != null && end.Kind switch
        {
            SteelBeamEndKind.None => true,
            SteelBeamEndKind.WebAngles => !string.IsNullOrWhiteSpace(end.Angles?.SectionId),
            _ => end.Plate != null,
        };

        public static string EndName(bool isRight) => isRight ? "Extremo derecho" : "Extremo izquierdo";

        /// <summary>Why the beam cannot be drawn; none when it can.</summary>
        public static IReadOnlyList<string> ErrorsOf(SteelBeam beam, StructuralSectionCatalog catalog)
        {
            if (!IsWhole(beam)) return new[] { "A la viga le faltan datos: elige su perfil." };
            var content = beam.Content;
            var errors = new List<string>();
            var section = SteelBeamSection.Of(content, catalog);
            if (section == null) errors.Add("El perfil «" + content.SectionId + "» no está en el catálogo, o no trae sus medidas: elige otro.");
            if (content.Rotation is not (0 or 90 or 180 or 270)) errors.Add("La posición del perfil no es una de las cuatro que se dibujan.");
            if (!Between(beam.Length, LeastLength, MostLength)) errors.Add("El largo va de " + SteelBeamNumbers.Plain(LeastLength) + " a " + SteelBeamNumbers.Plain(MostLength) + " in.");

            foreach (var (end, isRight) in new[] { (content.Left, false), (content.Right, true) })
                errors.AddRange((end.Kind == SteelBeamEndKind.None ? Array.Empty<string>() : end.Kind == SteelBeamEndKind.WebAngles ? AngleErrors(end.Angles) : PlateErrors(end.Plate)).Concat(CopeErrors(end))
                    .Select(error => EndName(isRight) + ": " + error));
            if (!Between(content.CopeRadius, 0, 12)) errors.Add("El radio de la esquina del despatinado va de 0 a 12 in.");

            for (var at = 0; at < content.Stiffeners.Count; at++) errors.AddRange(StiffenerErrors(content.Stiffeners[at]).Select(error => "Atiesadores " + (at + 1) + ": " + error));
            for (var at = 0; at < content.Gussets.Count; at++) errors.AddRange(GussetErrors(content.Gussets[at]).Select(error => "Cartabones " + (at + 1) + ": " + error));
            for (var at = 0; at < content.HoleGroups.Count; at++) errors.AddRange(GroupErrors(content.HoleGroups[at]).Select(error => "Troqueles " + (at + 1) + ": " + error));
            if (errors.Count > 0) return errors;

            // With every measure right, what only the pieces in their place say.
            var parts = SteelBeamParts.Of(beam, catalog);
            if (parts.CutLength < 1) errors.Add("Las placas de los extremos no dejan largo para el perfil.");
            foreach (var plate in parts.Plates.Where(plate => plate.Box.MinZ >= section.Width / 2 || plate.Box.MaxZ <= -section.Width / 2 || (plate.Kind == SteelBeamEndKind.EndPlate && (plate.Box.MinY >= 0 || plate.Box.MaxY <= -section.Height))))
                errors.Add(EndName(plate.IsRight) + ": la placa no toca la viga: revisa su altura y cuánto se corre.");
            if (parts.PlateAt(false) is { Kind: SteelBeamEndKind.BearingPlate } first && parts.PlateAt(true) is { Kind: SteelBeamEndKind.BearingPlate } last && first.Box.MaxX > last.Box.MinX)
                errors.Add("Las dos placas de apoyo se enciman: la viga es muy corta para ellas.");
            foreach (var plate in parts.Plates.Where(plate => plate.Kind == SteelBeamEndKind.BearingPlate && plate.Plate.FromEnd + plate.Plate.Height > beam.Length))
                errors.Add(EndName(plate.IsRight) + ": la placa de apoyo no cabe en el largo de la viga.");
            if (content.Stiffeners.Count > 0 && !section.TakesStiffeners)
                errors.Add("Un " + FamilyName(section.Definition.Family) + " no lleva atiesadores: no tiene alma y patines donde ponerlos. Quítalos o elige un IPR (W), un S o un canal.");
            else
                for (var at = 0; at < content.Stiffeners.Count; at++)
                {
                    var stiffener = content.Stiffeners[at];
                    if (parts.PlacesOf(stiffener).Any(x => x - stiffener.Thickness / 2 < parts.ProfileStart - 1e-6 || x + stiffener.Thickness / 2 > parts.ProfileEnd + 1e-6))
                        errors.Add("Atiesadores " + (at + 1) + ": alguno queda fuera del perfil.");
                    if (stiffener.Clip > parts.MostClipOf(stiffener) + 1e-6)
                        errors.Add("Atiesadores " + (at + 1) + ": su chaflán no cabe en la placa: va hasta " + SteelBeamNumbers.Inches(Math.Floor(parts.MostClipOf(stiffener) * 16) / 16) + ".");
                    if (parts.HeightOf(stiffener) > section.Clear + 1e-3)
                        errors.Add("Atiesadores " + (at + 1) + ": no caben entre los patines, que dejan " + SteelBeamNumbers.Inches(section.Clear) + ".");
                }

            for (var at = 0; at < content.Gussets.Count; at++)
                if (content.Gussets[at].Along > parts.CutLength) errors.Add("Cartabones " + (at + 1) + ": son más largos que la viga.");
            foreach (var isRight in new[] { false, true })
            {
                var end = parts.EndAt(isRight);
                if (end.Kind == SteelBeamEndKind.WebAngles)
                {
                    if (!section.TakesCopes) errors.Add(EndName(isRight) + ": los ángulos van en un alma vertical entre dos patines, y este perfil así no la tiene. Usa una placa de extremo.");
                    else if (parts.LegsOf(end.Angles.SectionId) == null) errors.Add(EndName(isRight) + ": el ángulo «" + end.Angles.SectionId + "» no está en el catálogo: elige otro.");
                }

                if ((end.TopCope ?? end.BottomCope) == null) continue;
                if (!section.TakesCopes) errors.Add(EndName(isRight) + ": solo se despatina un perfil con patines y el alma vertical. Quita el despatinado o cambia el perfil.");
                else if (section.Height - (end.TopCope?.Depth ?? 0) - (end.BottomCope?.Depth ?? 0) < 0.5) errors.Add(EndName(isRight) + ": el despatinado no deja alma.");
            }

            if (section.TakesCopes)
                foreach (var isTop in new[] { true, false })
                    if ((parts.CopeAt(false, isTop)?.Length ?? 0) + (parts.CopeAt(true, isTop)?.Length ?? 0) >= beam.Length) errors.Add("El despatinado de " + (isTop ? "arriba" : "abajo") + " de los dos extremos se junta: no queda patín.");
            for (var at = 0; at < content.HoleGroups.Count; at++)
                if (content.HoleGroups[at].Place != SteelBeamHolePlace.Web && section.FlangeBox(true) == null) errors.Add("Troqueles " + (at + 1) + ": un ángulo no tiene patines; ponlos en el alma.");
            return errors;
        }

        /// <summary>
        /// The notices a beam has because of its length: the ones the same beam would not have if it were very long. They are what the page could not say of a beam that follows a
        /// template, or of one whose length comes from two points.
        /// </summary>
        public static IReadOnlyList<string> LengthNoticesOf(SteelBeam beam, StructuralSectionCatalog catalog) => NoticesOf(beam, catalog).Except(NoticesOf(beam with { Length = MostLength }, catalog)).ToArray();

        /// <summary>What is worth a look in a beam that can be drawn.</summary>
        public static IReadOnlyList<string> NoticesOf(SteelBeam beam, StructuralSectionCatalog catalog) => NoticesOf(SteelBeamParts.Of(beam, catalog));

        public static IReadOnlyList<string> NoticesOf(SteelBeamParts parts)
        {
            if (parts == null) return Array.Empty<string>();
            var notices = new List<string>();
            foreach (var isRight in new[] { false, true })
            {
                var end = HoleNoticesOf(parts, parts.PlateAt(isRight)).Select(notice => notice.Text).Concat(AngleNoticesOf(parts, isRight)).Concat(CopeNoticesOf(parts, isRight));
                notices.AddRange(end.Select(notice => EndName(isRight) + ": " + notice));
            }

            for (var at = 0; at < parts.Beam.Content.Stiffeners.Count; at++) notices.AddRange(StiffenerNoticesOf(parts, at).Select(notice => "Atiesadores " + (at + 1) + ": " + notice));
            for (var at = 0; at < parts.Beam.Content.Gussets.Count; at++) notices.AddRange(GussetNoticesOf(parts, at).Select(notice => "Cartabones " + (at + 1) + ": " + notice));
            for (var at = 0; at < parts.Beam.Content.HoleGroups.Count; at++) notices.AddRange(GroupNoticesOf(parts, at).Select(notice => "Troqueles " + (at + 1) + ": " + notice));
            return notices;
        }

        /// <summary>What is to say of the holes of a plate, each with the numbers of the holes it is about.</summary>
        public static IReadOnlyList<(string Text, IReadOnlyList<int> Holes)> HoleNoticesOf(SteelBeamParts parts, SteelBeamPlacedPlate plate)
        {
            var notices = new List<(string, IReadOnlyList<int>)>();
            if (plate?.Plate.Holes is not { } grid) return notices;
            void Say(IEnumerable<SteelBeamPlacedHole> holes, string one, string many, string rest)
            {
                var numbers = holes.Select(hole => hole.Number).ToArray();
                if (numbers.Length > 0) notices.Add(((numbers.Length == 1 ? "el barreno " : "los barrenos ") + SteelBeamNumbers.Listed(numbers) + " " + (numbers.Length == 1 ? one : many) + " " + rest, numbers));
            }

            var radius = grid.Diameter / 2;
            var box = plate.Box;
            var isEnd = plate.Kind == SteelBeamEndKind.EndPlate;
            double Edge(SteelBeamPlacedHole hole) => Math.Min(Math.Min(hole.Z - box.MinZ, box.MaxZ - hole.Z), isEnd ? Math.Min(hole.Y - box.MinY, box.MaxY - hole.Y) : Math.Min(hole.X - box.MinX, box.MaxX - hole.X));
            var least = EdgeDiameters * grid.Diameter;
            Say(plate.Holes.Where(hole => Edge(hole) < radius - 1e-6), "queda", "quedan", "fuera de la placa.");
            Say(plate.Holes.Where(hole => Edge(hole) >= radius - 1e-6 && Edge(hole) < least - 1e-6), "queda", "quedan",
                "a menos de " + SteelBeamNumbers.Plain(EdgeDiameters) + " diámetros de la orilla de la placa (" + SteelBeamNumbers.Inches(least) + ").");

            // A nut on the inner face of an end plate hits what of the section is there; one over a bearing plate, only what stands on it: the web, or a wall.
            var room = radius + NutRoom;
            var section = parts.BoxesAt(plate.IsRight ? parts.ProfileEnd - 1e-4 : parts.ProfileStart + 1e-4);
            string Hits(SteelBeamPlacedHole hole) => section.Where(one => hole.Z > one.MinZ - room && hole.Z < one.MaxZ + room
                    && (isEnd ? hole.Y > one.MinY - room && hole.Y < one.MaxY + room : one.Part != SteelBeamSectionPart.Bore && one.MaxY - one.MinY > one.MaxZ - one.MinZ))
                .Select(one => NameOf(one.Part)).FirstOrDefault();
            foreach (var group in plate.Holes.Where(hole => Edge(hole) >= radius - 1e-6).GroupBy(Hits).Where(group => group.Key != null))
                Say(group, isEnd ? "choca" : "queda", isEnd ? "chocan" : "quedan", (isEnd ? "con " : "bajo ") + group.Key + " de la viga: falta 1/4\" para la tuerca.");

            // The rows as they are, with the one that is apart; the columns of all of them are the same.
            var over = new List<SteelBeamPlacedHole>();
            foreach (var line in new[] { plate.Holes.GroupBy(hole => Math.Round(hole.Z, 6)), plate.Holes.GroupBy(hole => Math.Round(isEnd ? hole.Y : hole.X, 6)) })
                foreach (var ones in line)
                {
                    var row = ones.OrderBy(hole => isEnd ? hole.Y : hole.X).ThenBy(hole => hole.Z).ToArray();
                    for (var at = 1; at < row.Length; at++)
                    {
                        var (dy, dz) = (isEnd ? row[at].Y - row[at - 1].Y : row[at].X - row[at - 1].X, row[at].Z - row[at - 1].Z);
                        if (Math.Sqrt(dy * dy + dz * dz) < grid.Diameter - 1e-6) over.AddRange(new[] { row[at - 1], row[at] });
                    }
                }

            if (over.Count > 0) notices.Add(("hay barrenos que se enciman: sepáralos más.", over.Select(hole => hole.Number).Distinct().OrderBy(number => number).ToArray()));
            return notices;
        }

        /// <summary>What is to say of the connection angles of an end.</summary>
        public static IReadOnlyList<string> AngleNoticesOf(SteelBeamParts parts, bool isRight)
        {
            var notices = new List<string>();
            if (parts.AnglesAt(isRight).FirstOrDefault() is not { } angle) return notices;
            var (angles, section) = (parts.EndAt(isRight).Angles, parts.Section);
            var (top, bottom) = (parts.CopeAt(isRight, true), parts.CopeAt(isRight, false));
            var (from, to) = (-(top?.Depth ?? section.FlangeThickness), -section.Height + (bottom?.Depth ?? section.FlangeThickness));
            if (angle.MaxY > from + 1e-6 || angle.MinY < to - 1e-6) notices.Add("los ángulos no caben en el alma: ahí quedan " + SteelBeamNumbers.Inches(from - to) + " y miden " + SteelBeamNumbers.Inches(angles.Height) + ".");
            else if ((top == null && angle.MaxY > from - FilletRoom) || (bottom == null && angle.MinY < to + FilletRoom)) notices.Add("los ángulos quedan pegados al patín: ahí va la curva del perfil.");

            var (radius, least, last) = (angles.HoleDiameter / 2, EdgeDiameters * angles.HoleDiameter, angle.Rows.Count > 0 ? angle.Rows[^1] : angle.MinY);
            if (last - radius < angle.MinY - 1e-6) notices.Add("las filas de barrenos no caben en el alto del ángulo.");
            else if (angles.FirstRow < least - 1e-6 || last - angle.MinY < least - 1e-6) notices.Add("hay barrenos a menos de " + SteelBeamNumbers.Plain(EdgeDiameters) + " diámetros de la punta del ángulo.");
            if (angles.Rows > 1 && angles.Pitch < angles.HoleDiameter) notices.Add("los barrenos del ángulo se enciman: sepáralos más.");
            foreach (var (gage, leg, where) in new[] { (angles.OtherGage, angle.OtherLeg, "en la otra pieza"), (angles.WebGage, angle.WebLeg, "en el alma") })
            {
                if (where == "en el alma" && !angles.IsBolted) continue;
                if (leg - gage < least - 1e-6) notices.Add("en el ala que va " + where + ", los barrenos quedan a menos de " + SteelBeamNumbers.Plain(EdgeDiameters) + " diámetros de la orilla.");
                if (gage - angle.Thickness < radius + NutRoom - 1e-6) notices.Add("en el ala que va " + where + ", los barrenos quedan junto al lomo: no entra la tuerca.");
            }

            if (angles.IsBolted && angles.WebGage - angles.Setback < least - 1e-6) notices.Add("los barrenos del alma quedan muy cerca de la punta de la viga.");
            if (parts.GroupHoles.Any(hole => hole.IsInWeb && parts.FromFace(isRight, hole.X) - hole.Length / 2 < angle.WebLeg && hole.Middle + hole.Height / 2 > angle.MinY && hole.Middle - hole.Height / 2 < angle.MaxY)) notices.Add("hay troqueles del alma debajo de los ángulos.");
            if (parts.Stiffeners.Any(one => parts.FromFace(isRight, one.X) - one.Thickness / 2 < angle.WebLeg && parts.AnglesAt(isRight).Any(each => Meet(RangeOf(one.Outline, point => point.X), RangeOf(each.Outline, point => point.Y))
                && Meet(RangeOf(one.Outline, point => point.Y), (each.MinY, each.MaxY))))) notices.Add("hay un atiesador encima de los ángulos.");
            return notices;
        }

        /// <summary>What is to say of what was cut of an end, and of what clashes with the beam that receives it when nothing was.</summary>
        public static IReadOnlyList<string> CopeNoticesOf(SteelBeamParts parts, bool isRight)
        {
            var notices = new List<string>();
            var section = parts.Section;
            var (top, bottom, end) = (parts.CopeAt(isRight, true), parts.CopeAt(isRight, false), parts.EndAt(isRight));
            if (parts.ReceiverAt(isRight) is { } receiver)
            {
                var (reach, low) = ((receiver.FlangeWidth - receiver.WebThickness) / 2, section.Height - (receiver.Depth - receiver.FlangeThickness));
                if (top == null || top.Length < reach - 1e-6 || top.Depth < receiver.FlangeThickness - 1e-6) notices.Add("el patín de arriba choca con el de la viga que la recibe: calcula el recorte.");
                if (low > 1e-6 && (bottom == null || bottom.Length < reach - 1e-6 || bottom.Depth < low - 1e-6)) notices.Add("el patín de abajo choca con el de la viga que la recibe: también hay que recortarlo.");
            }

            if (top == null && bottom == null) return notices;
            if (parts.PlateAt(isRight) is { } plate)
            {
                if (plate.Kind == SteelBeamEndKind.EndPlate && top != null && plate.Box.MaxY > -top.Depth + 1e-6) notices.Add("la placa de extremo sube más que el recorte: choca con el patín de la otra viga.");
                if (plate.Kind == SteelBeamEndKind.EndPlate && bottom != null && plate.Box.MinY < -section.Height + bottom.Depth - 1e-6) notices.Add("la placa de extremo baja más que el recorte de abajo.");
                if (plate.Kind == SteelBeamEndKind.BearingPlate && bottom != null) notices.Add("la viga se apoya donde se quitó el patín de abajo.");
            }

            foreach (var (cope, where) in new[] { (top, "arriba"), (bottom, "abajo") })
            {
                if (cope == null) continue;
                if (cope.Depth < section.FlangeThickness - 1e-6) notices.Add("el recorte de " + where + " es más chico que el patín, que mide " + SteelBeamNumbers.Inches(section.FlangeThickness) + ".");
                if (cope.Length > 2 * section.Height || cope.Depth > section.Height / 2) notices.Add("el recorte de " + where + " es muy grande para este perfil: que lo revise quien calcula.");
            }

            if (top != null && bottom != null && Math.Max(top.Depth, bottom.Depth) > 0.2 * section.Height) notices.Add("recortada arriba y abajo en más de 20% del peralte: que la revise quien calcula.");
            if (parts.Gussets.Any(one => one.IsRight == isRight && (one.IsAbove ? top : bottom) != null)) notices.Add("hay un cartabón donde se quitó el patín.");
            if (parts.Stiffeners.Any(one => parts.FromFace(isRight, one.X) < Math.Max(top?.Length ?? 0, bottom?.Length ?? 0))) notices.Add("hay atiesadores en el tramo sin patín.");
            return notices;
        }

        /// <summary>What is to say of a group of stiffeners.</summary>
        public static IReadOnlyList<string> StiffenerNoticesOf(SteelBeamParts parts, int group)
        {
            var notices = new List<string>();
            if (!parts.Section.TakesStiffeners) return notices;
            if (parts.WidthOf(parts.Beam.Content.Stiffeners[group]) > parts.Section.Outstand + 1e-3) notices.Add("salen del patín, que deja " + SteelBeamNumbers.Inches(parts.Section.Outstand) + " desde el alma.");
            AddOthers(notices, parts.StiffenerClashes, group);
            return notices;
        }

        private static (double Min, double Max) RangeOf(IReadOnlyList<Point2D> outline, Func<Point2D, double> of) => (outline.Min(of), outline.Max(of));

        // Two ranges that share something more than an edge.
        private static bool Meet((double Min, double Max) one, (double Min, double Max) other) => one.Min < other.Max - 1e-6 && other.Min < one.Max - 1e-6;

        /// <summary>What is to say of a group of gussets.</summary>
        public static IReadOnlyList<string> GussetNoticesOf(SteelBeamParts parts, int group)
        {
            var notices = new List<string>();
            var gusset = parts.Beam.Content.Gussets[group];
            var tall = parts.TallOf(gusset);
            if (parts.Gussets.Any(one => one.Group == group && (one.MaxZ > parts.Section.Width / 2 + 1e-6 || one.MinZ < -parts.Section.Width / 2 - 1e-6)))
                notices.Add("los de las orillas se salen de la viga, que mide " + SteelBeamNumbers.Inches(parts.Section.Width) + " de ancho.");
            foreach (var isRight in parts.Gussets.Where(one => one.Group == group).Select(one => one.IsRight).Distinct())
            {
                var plate = parts.PlateAt(isRight);
                var end = isRight ? "derecho" : "izquierdo";
                foreach (var isAbove in parts.Gussets.Where(one => one.Group == group && one.IsRight == isRight).Select(one => one.IsAbove).Distinct())
                {
                    if (plate?.Kind == SteelBeamEndKind.BearingPlate && !isAbove) notices.Add("en el extremo " + end + " la placa de apoyo ocupa el lugar de los de abajo.");
                    else if (plate?.Kind != SteelBeamEndKind.EndPlate) notices.Add("el extremo " + end + " no lleva placa de extremo: los de " + (isAbove ? "arriba" : "abajo") + " se sueldan a la pieza donde llega la viga.");
                    else if (parts.PastBeam(plate, isAbove) is var past && past < tall - 1e-6)
                        notices.Add("en el extremo " + end + " la placa " + (past <= 1e-6 ? "no sobresale" : "sobresale " + SteelBeamNumbers.Inches(past)) + " por " + (isAbove ? "arriba" : "abajo")
                            + " y el cartabón" + (gusset.Plate == null ? string.Empty : " con su placa") + " mide " + SteelBeamNumbers.Inches(Math.Round(tall, 2)) + " de alto.");
                }
            }

            return notices;
        }

        /// <summary>What is to say of a group of holes of the web or of the flanges.</summary>
        public static IReadOnlyList<string> GroupNoticesOf(SteelBeamParts parts, int group)
        {
            var notices = new List<string>();
            var (one, section) = (parts.Beam.Content.HoleGroups[group], parts.Section);
            // Each hole once: through the two walls of a tube, or the two flanges, it is said once.
            var holes = parts.GroupHoles.Where(hole => hole.Group == group).GroupBy(hole => (hole.X, hole.Across)).Select(same => same.ToArray()).ToArray();
            void Say(Func<SteelBeamPlacedGroupHole, bool> isSo, string single, string many)
            {
                var count = holes.Count(hole => hole.Any(isSo));
                if (count > 0) notices.Add(count + (count == 1 ? " troquel " + single : " troqueles " + many));
            }

            var radius = one.Diameter / 2;
            var least = EdgeDiameters * one.Diameter;
            if (one.Place == SteelBeamHolePlace.Web)
            {
                var (from, to) = section.WebRoom;
                bool IsOut(SteelBeamPlacedGroupHole hole) => hole.Across - radius < from - 1e-6 || hole.Across + radius > to + 1e-6;
                Say(IsOut, "no cabe en el alma.", "no caben en el alma.");
                Say(hole => !IsOut(hole) && (hole.Across - from < least - 1e-6 || to - hole.Across < least - 1e-6), "queda junto al patín: revisa que quepa la tuerca.", "quedan junto al patín: revisa que quepa la tuerca.");
            }
            else
            {
                double Edge(SteelBeamPlacedGroupHole hole) => section.FlangeWidth / 2 - Math.Abs(hole.Across);
                double Web(SteelBeamPlacedGroupHole hole) => section.Definition.Family switch
                {
                    StructuralSectionFamily.HssRectangular => section.FlangeWidth / 2 - section.WebThickness - Math.Abs(hole.Across),
                    StructuralSectionFamily.Channel => section.AcrossSide * hole.Across + section.FlangeWidth / 2 - section.WebThickness, // its web is at one edge
                    _ => Math.Abs(hole.Across) - section.WebThickness / 2,
                };
                Say(hole => Edge(hole) < radius - 1e-6, "se sale del patín, que mide " + SteelBeamNumbers.Inches(section.FlangeWidth) + " de ancho.", "se salen del patín, que mide " + SteelBeamNumbers.Inches(section.FlangeWidth) + " de ancho.");
                Say(hole => Edge(hole) >= radius - 1e-6 && Edge(hole) < least - 1e-6, "queda a menos de 1 1/2 diámetros de la orilla del patín.", "quedan a menos de 1 1/2 diámetros de la orilla del patín.");
                Say(hole => Web(hole) < radius + NutRoom - 1e-6, "queda junto al alma: falta 1/4\" para la tuerca.", "quedan junto al alma: falta 1/4\" para la tuerca.");
            }

            // Whatever part of the section is on the plate: its bottom flange, or the web of a channel that lies on it.
            Say(hole => hole.IsVertical && hole.Through.MinY <= -section.Height + 1e-6 && parts.Plates.Any(plate => plate.Kind == SteelBeamEndKind.BearingPlate && hole.X > plate.Box.MinX && hole.X < plate.Box.MaxX), "cae sobre la placa de apoyo.", "caen sobre la placa de apoyo.");

            bool IsOff(SteelBeamPlacedGroupHole hole) => hole.MinX < parts.ProfileStart - 1e-6 || hole.MaxX > parts.ProfileEnd + 1e-6;
            Say(IsOff, "queda fuera del largo del perfil.", "quedan fuera del largo del perfil.");
            bool IsCut(SteelBeamPlacedGroupHole hole) => new[] { false, true }.Any(isRight => new[] { false, true }.Any(isTop => parts.CopeAt(isRight, isTop) is { } cope
                && Math.Min(parts.FromFace(isRight, hole.MinX), parts.FromFace(isRight, hole.MaxX)) < cope.Length
                && (hole.IsInWeb ? (isTop ? hole.Across - radius < cope.Depth : hole.Across + radius > section.Depth - cope.Depth) : hole.IsTop == isTop)));
            Say(hole => !IsOff(hole) && IsCut(hole), "cae donde se despatinó.", "caen donde se despatinó.");
            // One that does not reach both flanges is only by some of the holes. Up and down, or across a section that lies down.
            bool IsByStiffener(SteelBeamPlacedGroupHole hole, SteelBeamPlacedStiffener stiffener)
            {
                var room = hole.IsInWeb ? 0 : NutRoom;
                if (Math.Abs(stiffener.X - hole.X) >= hole.Length / 2 + stiffener.Thickness / 2 + room) return false;
                var (alongDepth, across) = section.IsUpright ? (RangeOf(stiffener.Outline, point => point.Y), RangeOf(stiffener.Outline, point => point.X)) : (RangeOf(stiffener.Outline, point => point.X), RangeOf(stiffener.Outline, point => point.Y));
                var own = (hole.Middle - radius - room, hole.Middle + radius + room);
                if (hole.IsInWeb) return Meet(alongDepth, own);
                var flange = section.IsUpright ? (hole.Through.MinY - 1, hole.Through.MaxY + 1) : (hole.Through.MinZ - 1, hole.Through.MaxZ + 1); // the nut is on its inner face
                return Meet(across, own) && Meet(alongDepth, flange);
            }

            Say(hole => parts.Stiffeners.Any(stiffener => IsByStiffener(hole, stiffener)), one.Place == SteelBeamHolePlace.Web ? "cae sobre un atiesador." : "queda junto a un atiesador: no entra la tuerca.", one.Place == SteelBeamHolePlace.Web ? "caen sobre un atiesador." : "quedan junto a un atiesador: no entra la tuerca.");
            if (parts.GroupClashes.Contains((group, group))) notices.Add("se enciman: sepáralos más.");
            AddOthers(notices, parts.GroupClashes, group);
            return notices;
        }

        // The other groups that are over this one.
        private static void AddOthers(List<string> notices, IEnumerable<(int One, int Other)> clashes, int group)
        {
            var others = clashes.Where(pair => pair.One != pair.Other && (pair.One == group || pair.Other == group)).Select(pair => (pair.One == group ? pair.Other : pair.One) + 1).ToArray();
            if (others.Length > 0) notices.Add("se enciman con los del grupo " + SteelBeamNumbers.Listed(others) + ".");
        }

        public static string FamilyName(StructuralSectionFamily family) => family switch
        {
            StructuralSectionFamily.W => "IPR (W)",
            StructuralSectionFamily.S => "S",
            StructuralSectionFamily.Channel => "canal (C)",
            StructuralSectionFamily.Angle => "ángulo (L)",
            _ => "HSS",
        };

        private static string NameOf(SteelBeamSectionPart part) => part switch
        {
            SteelBeamSectionPart.Web => "el alma",
            SteelBeamSectionPart.Flange => "un patín",
            SteelBeamSectionPart.Leg => "un ala",
            SteelBeamSectionPart.Wall => "una pared",
            _ => "el interior del tubo",
        };

        private static IEnumerable<string> PlateErrors(SteelBeamPlate plate)
        {
            if (!Measure(plate.Width) || !Measure(plate.Height)) yield return "la placa necesita sus dos medidas, de más de 0 a " + SteelBeamNumbers.Plain(MostMeasure) + " in.";
            if (!Between(plate.Thickness, 0.01, MostThickness)) yield return ThicknessError;
            if (!Between(plate.HeightOffset, 0, MostMeasure) || !Between(plate.ShiftOffset, 0, MostMeasure) || !Between(plate.FromEnd, 0, MostLength)) yield return "el lugar de la placa no se puede dibujar.";
            if (plate.Holes is not { } holes) yield break;
            if (!Between(holes.Diameter, 0.05, 12)) yield return DiameterError;
            if (!Between(holes.Rows, 1, MostCount) || !Between(holes.Columns, 1, MostCount)) yield return "los barrenos van de 1 a " + MostCount + " filas y columnas.";
            if (!Between(holes.Pitch, 0, MostMeasure) || !Between(holes.Gage, 0, MostMeasure) || (holes.FirstRow is double first && !Between(first, 0, MostMeasure)) || (holes.LowerRow is double lower && !Between(lower, 0, MostMeasure)))
                yield return "la separación de los barrenos no se puede dibujar.";
            else if ((holes.Rows > 1 && holes.Pitch <= 0) || (holes.Columns > 1 && holes.Gage <= 0)) yield return NoSpacingError;
        }

        private static IEnumerable<string> AngleErrors(SteelBeamWebAngles angles)
        {
            if (!Measure(angles.Height)) yield return "el alto de los ángulos va de más de 0 a " + SteelBeamNumbers.Plain(MostMeasure) + " in.";
            if ((angles.Top is double top && !Between(top, -MostMeasure, MostMeasure)) || !Between(angles.Setback, 0, 12)) yield return "el lugar de los ángulos no se puede dibujar.";
            if (!Between(angles.HoleDiameter, 0.05, 12)) yield return DiameterError;
            if (!Between(angles.Rows, 1, MostCount)) yield return "los barrenos de los ángulos van de 1 a " + MostCount + " filas.";
            if (!Between(angles.Pitch, 0, MostMeasure) || !Between(angles.FirstRow, 0, MostMeasure) || !Measure(angles.OtherGage) || !Measure(angles.WebGage)) yield return "la separación de los barrenos no se puede dibujar.";
            else if (angles.Rows > 1 && angles.Pitch <= 0) yield return NoSpacingError;
        }

        private static IEnumerable<string> CopeErrors(SteelBeamEnd end)
        {
            foreach (var (cope, where) in new[] { (end.TopCope, "arriba"), (end.BottomCope, "abajo") })
                if (cope != null && (!Measure(cope.Length) || !Measure(cope.Depth))) yield return "el recorte de " + where + " necesita su largo y su alto, de más de 0 a " + SteelBeamNumbers.Plain(MostMeasure) + " in.";
        }

        private static IEnumerable<string> GroupErrors(SteelBeamHoleGroup group)
        {
            if (!Between(group.Diameter, 0.05, 48)) yield return "su diámetro va de 0.05 a 48 in.";
            if (group.SlotLength is double slot && !(slot >= group.Diameter && slot <= MostMeasure)) yield return "el largo de un troquel ovalado no puede ser menor que su alto.";
            if (!Between(group.Rows, 1, MostCount) || !Between(group.Columns, 1, MostCount) || !Between(group.Count, 1, MostGroupHoles)) yield return "sus filas, sus columnas y sus veces empiezan en 1, y las filas y columnas llegan a " + MostCount + ".";
            else if (group.Rows * group.Columns * group.Count > MostGroupHoles) yield return "son más de " + MostGroupHoles + " troqueles: divídelos en varios grupos.";
            if (!Between(group.RowSpacing, 0, MostMeasure) || !Between(group.ColumnSpacing, 0, MostLength) || !Between(group.Every, 0, MostLength)) yield return "su separación no se puede dibujar.";
            else if ((group.Rows > 1 && group.RowSpacing <= 0) || (group.Columns > 1 && group.ColumnSpacing <= 0) || (group.Count > 1 && group.Every <= 0)) yield return "hay troqueles en el mismo lugar: escribe cada cuánto van.";
            if (!Between(group.At, group.From == SteelBeamFrom.Center ? -MostLength : 0, MostLength) || (group.Top is double top && !Between(top, 0, MostMeasure))) yield return "su lugar no se puede dibujar.";
        }

        private static IEnumerable<string> StiffenerErrors(SteelBeamStiffener stiffener)
        {
            if (!Between(stiffener.Thickness, 0.01, MostThickness)) yield return ThicknessError;
            if (!Between(stiffener.Count, 1, MostCount)) yield return "van de 1 a " + MostCount + " lugares.";
            if (!Between(stiffener.Spacing, 0, MostLength) || !Between(stiffener.At, stiffener.From == SteelBeamFrom.Center ? -MostLength : 0, MostLength)) yield return "su lugar no se puede dibujar.";
            else if (stiffener.Count > 1 && stiffener.Spacing <= stiffener.Thickness) yield return "se enciman: la separación tiene que ser mayor que su espesor.";
            if ((stiffener.Width is double width && !Measure(width)) || (stiffener.Height is double height && !Measure(height))) yield return "su ancho y su alto van de más de 0 a " + SteelBeamNumbers.Plain(MostMeasure) + " in.";
            if (!Between(stiffener.Clip, 0, MostMeasure)) yield return "su chaflán no se puede dibujar.";
        }

        private static IEnumerable<string> GussetErrors(SteelBeamGusset gusset)
        {
            if (!Between(gusset.Thickness, 0.01, MostThickness)) yield return ThicknessError;
            if (!Between(gusset.Count, 1, MostCount)) yield return "van de 1 a " + MostCount + " a lo ancho.";
            if (!Measure(gusset.Along) || !Measure(gusset.Tall)) yield return "sus dos lados van de más de 0 a " + SteelBeamNumbers.Plain(MostMeasure) + " in.";
            if (!Between(gusset.Spacing, 0, MostMeasure) || (gusset.Count > 1 && gusset.Spacing <= gusset.Thickness)) yield return "se enciman: la separación tiene que ser mayor que su espesor.";
            if (gusset.Plate is { } plate && (!Between(plate.Thickness, 0.01, MostThickness) || (plate.Width is double width && !Measure(width)))) yield return "la placa que los cierra necesita un espesor de 0.01 a " + SteelBeamNumbers.Plain(MostThickness) + " in y un ancho de más de 0.";
        }

        private const string NoSpacingError = "hay barrenos en el mismo lugar: escribe cada cuánto van.";

        private const string DiameterError = "el diámetro de los barrenos va de 0.05 a 12 in.";

        private static readonly string ThicknessError = "el espesor va de 0.01 a " + SteelBeamNumbers.Plain(MostThickness) + " in.";

        private static bool Measure(double value) => value > 0 && Between(value, 0, MostMeasure);

        private static bool Between(double value, double least, double most) => value >= least && value <= most; // false for NaN
    }
}
