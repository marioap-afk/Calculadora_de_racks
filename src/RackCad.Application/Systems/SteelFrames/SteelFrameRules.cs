using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.StructuralSections;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Application.Systems.SteelColumns;
using RackCad.Domain.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelColumns;
using RackCad.Domain.Systems.SteelFrames;

namespace RackCad.Application.Systems.SteelFrames
{
    /// <summary>
    /// I-88 (ADR-0087): what makes a frame impossible to draw, and what is worth a look in one that can. A notice never says the frame is wrong nor that it holds: that is for whoever
    /// calculates it. What the pages of the columns and of the beams already say of a piece is said here with their own words.
    /// </summary>
    public static class SteelFrameRules
    {
        /// <summary>What there has to be between the columns, and under the beam.</summary>
        public const double LeastSpan = 48;

        public const double LeastClear = 24;

        /// <summary>What a person needs to go under standing.</summary>
        private const double Person = 78;

        /// <summary>40 ft: over it a piece may need a splice.</summary>
        private const double Long = 480;

        private static readonly double Edge = SteelBeamRules.EdgeDiameters;

        /// <summary>A frame with every part: the only one there is to compute.</summary>
        public static bool IsWhole(SteelFrame frame) => frame?.Content is { } content && !string.IsNullOrWhiteSpace(content.Beam?.SectionId) && content.Beam.Stiffeners != null && content.Beam.HoleGroups != null
            && IsWhole(content.Left) && IsWhole(content.Right);

        private static bool IsWhole(SteelFrameSide side) => SteelColumnRules.IsWhole(new SteelColumn { Content = side?.Column }) && side.Top != null && (side.Base == null || side.Base.Plate != null) && IsWhole(side.Joint);

        // The parts of its kind, and only them.
        private static bool IsWhole(SteelFrameJoint joint) => joint != null && Enum.IsDefined(joint.Kind)
            && (joint.EndPlate != null) == SteelFrameJoints.IsEndPlate(joint.Kind) && (joint.EndPlate?.Haunch != null) == (joint.Kind == SteelFrameJointKind.HaunchPlate)
            && (joint.FlangePlates != null) == (joint.Kind == SteelFrameJointKind.FlangePlates) && (joint.Tab != null) == joint.Kind is SteelFrameJointKind.FlangePlates or SteelFrameJointKind.ShearTab
            && (joint.Seat != null) == (joint.Kind == SteelFrameJointKind.Seat) && (joint.Bracket != null) == (joint.Kind == SteelFrameJointKind.Bracket)
            && (joint.Angles != null) == (joint.Kind == SteelFrameJointKind.WebAngles) && (joint.Over != null) == SteelFrameJoints.IsOver(joint.Kind)
            && (joint.Over?.Bearing != null) == (joint.Kind == SteelFrameJointKind.OverPlates);

        private static string Inches(double value) => SteelBeamNumbers.Inches(Math.Round(value * 16) / 16);

        private static bool Between(double value, double least, double most) => value >= least && value <= most; // false for NaN

        private static bool Measure(double? value) => value == null || (value > 0 && value <= SteelBeamRules.MostMeasure);

        /// <summary>The families a frame takes for its columns, and for its beam.</summary>
        public static bool TakesColumn(StructuralSectionDefinition section) => section?.Family is StructuralSectionFamily.W or StructuralSectionFamily.S or StructuralSectionFamily.HssRectangular;

        public static bool TakesBeam(StructuralSectionDefinition section) => section?.Family is StructuralSectionFamily.W or StructuralSectionFamily.S;

        /// <summary>Why the frame cannot be drawn; none when it can.</summary>
        public static IReadOnlyList<string> ErrorsOf(SteelFrame frame, StructuralSectionCatalog catalog)
        {
            if (!IsWhole(frame)) return new[] { "Al marco le faltan datos: elige sus columnas, su viga y sus uniones." };
            var content = frame.Content;
            var errors = new List<string>();
            foreach (var isRight in new[] { false, true })
            {
                var (side, name) = (content.SideAt(isRight), isRight ? "B" : "A");
                if (SteelColumnSection.Of(side.Column, catalog) is not { } section) errors.Add("Columna " + name + ": el perfil «" + side.Column.SectionId + "» no está en el catálogo, o no trae sus medidas: elige otro.");
                else if (side.Column.Rotation is not (0 or 90 or 180 or 270)) errors.Add("Columna " + name + ": la posición del perfil no es una de las que se dibujan.");
                else if (!TakesColumn(section.Definition)) errors.Add("Columna " + name + ": en un marco va un IPR (W), un S o un HSS, y esta es un " + SteelBeamRules.FamilyName(section.Definition.Family) + ". Elige otra.");
                errors.AddRange(JointErrors(side.Joint, catalog).Select(error => "Unión " + name + ": " + error));
                if (side.Top.Above is double above ? !Between(above, 0, SteelBeamRules.MostMeasure) : !Between(side.Top.CapThickness, 0.01, SteelBeamRules.MostThickness)) errors.Add("Columna " + name + ": arriba de la viga sigue de 0 a " + SteelBeamNumbers.Plain(SteelBeamRules.MostMeasure) + " in, o termina ahí con una tapa de 0.01 a " + SteelBeamNumbers.Plain(SteelBeamRules.MostThickness) + " in.");
            }

            if (SteelFrameParts.BeamSectionOf(content.Beam, catalog) is not { } beam) errors.Add("Viga: el perfil «" + content.Beam.SectionId + "» no está en el catálogo, o no trae sus medidas: elige otro.");
            else if (!TakesBeam(beam.Definition)) errors.Add("Viga: en un marco va un IPR (W) o un S, y esta es un " + SteelBeamRules.FamilyName(beam.Definition.Family) + ". Elige otra.");
            if (!Between(frame.Span, 0, SteelBeamRules.MostLength)) errors.Add("El claro no puede pasar de " + SteelBeamNumbers.Plain(SteelBeamRules.MostLength) + " in.");
            if (!Between(frame.Height, 0, SteelColumnRules.MostHeight)) errors.Add("El alto no puede pasar de " + SteelBeamNumbers.Plain(SteelColumnRules.MostHeight) + " in.");
            if (errors.Count > 0) return errors;

            // With every measure right, what only the pieces in their place say.
            var parts = SteelFrameParts.Of(frame, catalog);
            if (parts.SpanOfFaces < LeastSpan - 1e-6) errors.Add("Entre las columnas quedan " + Inches(Math.Max(0, parts.SpanOfFaces)) + ": el claro es muy corto, hacen falta " + SteelBeamNumbers.Inches(LeastSpan) + ".");
            if (parts.Clear < LeastClear - 1e-6) errors.Add("Bajo la viga y sus uniones quedan " + Inches(Math.Max(0, parts.Clear)) + ": el marco es muy bajo, hacen falta " + SteelBeamNumbers.Inches(LeastClear) + ".");
            if (errors.Count > 0) return errors;
            foreach (var side in parts.Sides)
                if (side.Joint.EndPlate?.Haunch is { } haunch && haunch.Along > parts.SpanOfFaces / 2 - 4) errors.Add("Unión " + side.Letter + ": el cartabón es más largo que media viga.");
            errors.AddRange(BeamErrors(parts, catalog));
            foreach (var side in parts.Sides) errors.AddRange(ColumnErrors(side, catalog));
            return errors;
        }

        // What a beam of its own page could not have, one of a frame can: a bearing plate or holes past its tip, which are drawn and get a notice. The measures of the holes of a joint are
        // looked at in the joint, and its haunches against the span.
        private static IEnumerable<string> BeamErrors(SteelFrameParts parts, StructuralSectionCatalog catalog)
        {
            var (beam, template) = (parts.Beam.Beam, parts.Frame.Content.Beam);
            static SteelBeamEnd Inside(SteelBeamEnd end) => end.Kind == SteelBeamEndKind.BearingPlate ? end with { Plate = end.Plate with { FromEnd = Math.Max(0, end.Plate.FromEnd) } } : end;
            var content = beam.Content with { HoleGroups = template.HoleGroups, Gussets = Array.Empty<SteelBeamGusset>(), Left = Inside(beam.Content.Left), Right = Inside(beam.Content.Right) };
            foreach (var error in SteelBeamRules.ErrorsOf(beam with { Content = content }, catalog))
            {
                var named = error.Replace(SteelBeamRules.EndName(false), "Unión A").Replace(SteelBeamRules.EndName(true), "Unión B");
                if (OwnOf(error, "Atiesadores", template.Stiffeners.Count) is { } own) named = "Unión " + (content.Stiffeners[own.At].From == SteelBeamFrom.RightEnd ? "B" : "A") + ": sus atiesadores en la viga: " + own.What;
                yield return named.StartsWith("Unión ", StringComparison.Ordinal) ? named : "Viga: " + Lower(named);
            }
        }

        // What the joint put on the column has no number the user knows: it is of the joint.
        private static IEnumerable<string> ColumnErrors(SteelFramePlacedSide side, StructuralSectionCatalog catalog)
        {
            foreach (var error in SteelColumnRules.ErrorsOf(side.Parts.Column, catalog))
            {
                var ofJoint = side.Arrival is int arrival && OwnOf(error, "Viga", arrival) is { } beam ? beam.What
                    : OwnOf(error, "Atiesadores", side.FirstStiffener) is { } stiffener ? stiffener.What != "alguno queda fuera del perfil." ? "sus atiesadores en la columna: " + stiffener.What
                        : stiffener.At > side.FirstStiffener ? "la columna sigue muy poco arriba de la viga: no cabe su atiesador de arriba. Haz que siga más, o que termine ahí." : "su atiesador de abajo no cabe en la columna: hazlo más delgado."
                    : OwnOf(error, "Troqueles", side.FirstGroup) is { } holes ? "sus barrenos en la columna: " + holes.What : null;
                yield return ofJoint != null ? "Unión " + side.Letter + ": " + ofJoint : "Columna " + side.Letter + ": " + Lower(error);
            }
        }

        // «Troqueles 3: …», of one that is not of the template: which one, from 0, and what is wrong with it.
        private static (int At, string What)? OwnOf(string error, string what, int first)
        {
            var colon = error.IndexOf(": ", StringComparison.Ordinal);
            return colon > what.Length && error.StartsWith(what + " ", StringComparison.Ordinal) && int.TryParse(error.AsSpan(what.Length + 1, colon - what.Length - 1), out var number) && number > first ? (number - 1, error.Substring(colon + 2)) : null;
        }

        private static string Lower(string text) => text.Length > 1 && char.IsUpper(text[0]) && char.IsLower(text[1]) ? char.ToLowerInvariant(text[0]) + text.Substring(1) : text;

        // The measures of a joint that nothing else looks at, and the ones the others are worked out from.
        private static IEnumerable<string> JointErrors(SteelFrameJoint joint, StructuralSectionCatalog catalog)
        {
            const string NoPlace = "el lugar de los barrenos no se puede dibujar.";
            var (measures, thickness) = ("sus medidas van de más de 0 a " + SteelBeamNumbers.Plain(SteelBeamRules.MostMeasure) + " in.", "los espesores van de 0.01 a " + SteelBeamNumbers.Plain(SteelBeamRules.MostThickness) + " in.");
            var thicknesses = new[]
            {
                joint.StiffenerThickness, joint.EndPlate?.Thickness, joint.EndPlate?.Haunch?.Thickness, joint.EndPlate?.Haunch?.PlateThickness, joint.FlangePlates?.Thickness, joint.Tab?.Thickness, joint.Seat?.StiffenerThickness,
                joint.Bracket?.Thickness, joint.Bracket?.RibThickness, joint.Over?.CapThickness, joint.Over?.Bearing?.Thickness, joint.Over?.CapGusset?.Thickness,
            };
            if (thicknesses.Any(value => value is double one && !Between(one, 0.01, SteelBeamRules.MostThickness))) yield return thickness;
            var diameters = new[] { joint.EndPlate?.HoleDiameter, joint.FlangePlates?.HoleDiameter, joint.Tab?.HoleDiameter, joint.Seat?.HoleDiameter, joint.Bracket?.HoleDiameter, joint.Angles?.HoleDiameter, joint.Over?.HoleDiameter };
            if (diameters.Any(value => value is double one && !Between(one, 0.05, 12))) yield return "el diámetro de los barrenos va de 0.05 a 12 in.";
            if (!Between(joint.Gap, 0, 12)) yield return "la holgura va de 0 a 12 in.";
            if (new[] { joint.Tab?.Rows, joint.FlangePlates?.Rows, joint.Angles?.Rows, joint.Bracket?.Ribs }.Any(count => count is int one && !Between(one, 1, SteelBeamRules.MostCount))) yield return "las filas y los cartabones van de 1 a " + SteelBeamRules.MostCount + ".";
            if (joint.EndPlate is { } plate)
            {
                if (!Between(plate.Above, 0, SteelBeamRules.MostMeasure) || !Between(plate.Below, 0, SteelBeamRules.MostMeasure)) yield return "lo que la placa sobresale va de 0 a " + SteelBeamNumbers.Plain(SteelBeamRules.MostMeasure) + " in.";
                if (!Measure(plate.Gage) || !Measure(plate.Pitch)) yield return NoPlace;
                if (plate.Haunch is { } haunch && (!Measure(haunch.Along) || !Measure(haunch.Tall))) yield return "el cartabón: " + measures;
            }

            if (joint.FlangePlates is { } plates)
            {
                if (!Measure(plates.Width)) yield return measures;
                if (!Between(plates.Shim, 0, 12)) yield return "lo que se deja sobre la viga va de 0 a 12 in.";
                if (!Measure(plates.FromColumn) || !Measure(plates.Pitch) || !Measure(plates.Gage)) yield return NoPlace;
                if (SteelFrameJoints.LengthOf(plates) > SteelBeamRules.MostMeasure) yield return "sus placas pasan de " + SteelBeamNumbers.Plain(SteelBeamRules.MostMeasure) + " in de largo.";
            }

            if (joint.Tab is { } tab && (!Measure(tab.Width) || !Measure(tab.Height) || !Measure(tab.FromColumn) || !Measure(tab.Pitch) || !Between(tab.FirstRow, 0, SteelBeamRules.MostMeasure) || !Between(tab.Top ?? 0, 0, SteelBeamRules.MostMeasure))) yield return "la placa del alma: " + measures;
            if (joint.Seat is { } seat)
            {
                if (SteelFrameParts.LegsOf(seat.SectionId, catalog) == null) yield return "el ángulo «" + seat.SectionId + "» no está en el catálogo: elige otro.";
                if (!Measure(seat.Length) || !Measure(seat.Gage) || !Measure(seat.FromColumn)) yield return measures;
            }

            if (joint.Bracket is { } bracket && (!Measure(bracket.Width) || !Measure(bracket.Reach) || !Measure(bracket.RibHeight) || !Measure(bracket.Gage) || !Measure(bracket.FromColumn) || !Between(bracket.RibSpacing ?? 0, 0, SteelBeamRules.MostMeasure))) yield return measures;
            if (joint.Angles is { } angles)
            {
                if (SteelFrameParts.LegsOf(angles.SectionId, catalog) == null) yield return "el ángulo «" + angles.SectionId + "» no está en el catálogo: elige otro.";
                if (!Measure(angles.Height) || !Measure(angles.Pitch) || !Measure(angles.WebGage) || !Measure(angles.OtherGage) || !Between(angles.FirstRow, 0, SteelBeamRules.MostMeasure)) yield return measures;
            }

            if (joint.Over is not { } over) yield break;
            if (over.Bolts is { } bolts && !Enum.IsDefined(bolts)) yield return NoPlace;
            if (!Between(over.Overhang, 0, SteelBeamRules.MostMeasure)) yield return "el vuelo va de 0 a " + SteelBeamNumbers.Plain(SteelBeamRules.MostMeasure) + " in.";
            if (!Measure(over.CapAlong) || !Measure(over.CapAcross) || !Measure(over.Bearing?.Along) || !Measure(over.Bearing?.Across) || (over.CapGusset is { } gusset && !Measure(gusset.Tall))) yield return measures;
            if (!Measure(over.InnerSpacing) || !Measure(over.OuterSpacing) || !Measure(over.Gage)) yield return NoPlace;
        }

        // ------------------------------------------------------------------ the notices

        /// <summary>
        /// The notices a frame has because of its span: the ones it would not have both with half of it and with twice as much. They are what the page could not say of a frame between
        /// two points.
        /// </summary>
        public static IReadOnlyList<string> SpanNoticesOf(SteelFrame frame, StructuralSectionCatalog catalog)
        {
            IReadOnlyList<string> With(double by) => NoticesOf(frame with { Span = frame.Span * by }, catalog);
            return NoticesOf(frame, catalog).Except(With(0.5).Intersect(With(2))).ToArray();
        }

        /// <summary>What is worth a look in a frame that can be drawn, each with where it is of.</summary>
        public static IReadOnlyList<string> NoticesOf(SteelFrame frame, StructuralSectionCatalog catalog) => NoticesOf(SteelFrameParts.Of(frame, catalog));

        public static IReadOnlyList<string> NoticesOf(SteelFrameParts parts)
        {
            if (parts == null) return Array.Empty<string>();
            return FrameNoticesOf(parts).Concat(BothOf(parts, "Unión", side => JointNoticesOf(parts, side))).Concat(BothOf(parts, "Columna", ColumnNoticesOf)).Concat(BeamNoticesOf(parts).Select(notice => "Viga: " + Lower(notice)))
                .Concat(BothOf(parts, "Base", BaseNoticesOf)).ToArray();
        }

        /// <summary>The notices of the two sides, each with its letter; the ones that are of both, once.</summary>
        public static IReadOnlyList<string> BothOf(SteelFrameParts parts, string what, Func<SteelFramePlacedSide, IReadOnlyList<string>> of)
        {
            var (left, right) = (of(parts.Left), of(parts.Right));
            return left.Select(notice => (right.Contains(notice) ? (what == "Unión" ? "Uniones" : what + "s") + " A y B: " : what + " A: ") + Lower(notice)).Concat(right.Except(left).Select(notice => what + " B: " + Lower(notice))).ToArray();
        }

        /// <summary>The joint lets the beam turn on the column.</summary>
        public static bool Turns(SteelFrameJoint joint) => !SteelFrameJoints.IsRigid(joint.Kind) && !(joint.Over is { Bolts: SteelFrameBolts.Outside or SteelFrameBolts.Both });

        /// <summary>What is to say of the frame whole.</summary>
        public static IReadOnlyList<string> FrameNoticesOf(SteelFrameParts parts)
        {
            var notices = new List<string>();
            var turns = parts.Sides.Where(side => Turns(side.Joint)).ToArray();
            if (turns.Length == 2) notices.Add("Las dos uniones dejan girar a la viga: el marco no se sostiene solo de lado. Necesita contraviento, una unión rígida o bases que resistan volteo; que lo diga quien calcula.");
            else if (turns.Length == 1) notices.Add("La unión " + (turns[0].IsRight ? "derecha" : "izquierda") + " deja girar a la viga: de lado, el marco depende de la otra unión y de las bases. Que lo revise quien calcula.");
            if (parts.Sides.Any(side => IsMaybe(side.Joint))) notices.Add("Sobre la columna y con tornillos afuera de ella, la unión puede ser rígida o no: eso lo dice quien calcula.");
            if (parts.SpanOfFaces < 2 * parts.Sides.Max(side => side.Joint.EndPlate?.Haunch?.Along ?? 0) / 0.6) notices.Add("Los cartabones se comen más de la mitad del claro.");
            if (parts.Clear < Person - 1e-6) notices.Add("Abajo quedan " + Inches(parts.Clear) + " libres: una persona no pasa de pie.");
            var tallest = parts.Sides.Max(side => side.Height);
            if (tallest > Long + 1e-6) notices.Add("Las columnas miden " + Inches(tallest) + ": más de 40 ft, quizá haga falta empalmarlas.");
            return notices;
        }

        private static bool IsMaybe(SteelFrameJoint joint) => SteelFrameJoints.IsOver(joint.Kind) && !Turns(joint);

        /// <summary>What is to say of the beam, but for its ends.</summary>
        public static IReadOnlyList<string> BeamNoticesOf(SteelFrameParts parts)
        {
            var notices = new List<string>();
            var (beam, template) = (parts.Beam, parts.Frame.Content.Beam);
            if (parts.SpanOfFaces / 24 > beam.Section.Height + 1e-6)
                notices.Add(Inches(beam.Section.Height) + " de peralte es poco para " + Inches(parts.SpanOfFaces) + " de claro: la regla de claro entre 24 da " + Inches(parts.SpanOfFaces / 24) + ". Que la revise quien calcula.");
            if (beam.Beam.Length > Long + 1e-6) notices.Add("Pasa de 40 ft: quizá haga falta empalmarla.");
            if (template.Rotation % 180 != 0) notices.Add("La plantilla la trae acostada: en el marco va de pie.");
            for (var at = 0; at < template.Stiffeners.Count; at++)
                notices.AddRange(Apart(SteelBeamRules.StiffenerNoticesOf(beam, at), beam.StiffenerClashes, at, template.Stiffeners.Count).Select(notice => "Atiesadores " + (at + 1) + ": " + notice));
            for (var at = 0; at < template.HoleGroups.Count; at++)
                notices.AddRange(Apart(SteelBeamRules.GroupNoticesOf(beam, at), beam.GroupClashes, at, template.HoleGroups.Count).Select(notice => "Troqueles " + (at + 1) + ": " + notice));
            return notices;
        }

        // The groups of the joints have no number the user knows.
        private static IEnumerable<string> Apart(IEnumerable<string> notices, IEnumerable<(int One, int Other)> clashes, int group, int own)
        {
            var others = clashes.Where(pair => pair.One != pair.Other && (pair.One == group || pair.Other == group)).Select(pair => pair.One == group ? pair.Other : pair.One).ToArray();
            foreach (var notice in notices.Where(notice => !notice.StartsWith(Others, StringComparison.Ordinal))) yield return notice;
            if (others.Any(other => other < own)) yield return Others + SteelBeamNumbers.Listed(others.Where(other => other < own).Select(other => other + 1).ToArray()) + ".";
            if (others.Any(other => other >= own)) yield return "se enciman con los de una unión.";
        }

        private const string Others = "se enciman con los del grupo ";

        /// <summary>What is to say of a column, but for its base and its joint.</summary>
        public static IReadOnlyList<string> ColumnNoticesOf(SteelFramePlacedSide side)
        {
            var (parts, notices) = (side.Parts, new List<string>());
            if (side.Replaced > 0) notices.Add(side.Replaced == 1 ? "La plantilla trae una viga en la cara donde llega la del marco: aquí no va." : "La plantilla trae " + side.Replaced + " vigas en la cara donde llega la del marco: aquí no van.");
            if (!side.IsCapOfFrame) notices.AddRange(SteelColumnRules.CapNoticesOf(parts).Select(notice => "Tapa: " + notice.Text));
            var content = parts.Column.Content;
            foreach (var arrival in parts.Arrivals.Where(arrival => arrival.Index != side.Arrival)) notices.AddRange(Named(side, SteelColumnRules.ArrivalNoticesOf(parts, arrival.Index)).Select(notice => "Viga " + (arrival.Index + 1) + ": " + notice));
            for (var at = 0; at < side.FirstStiffener; at++) notices.AddRange(Named(side, SteelColumnRules.StiffenerNoticesOf(parts, at)).Select(notice => "Atiesadores " + (at + 1) + ": " + notice));
            for (var at = 0; at < side.FirstGroup; at++) notices.AddRange(Named(side, SteelColumnRules.GroupNoticesOf(parts, at)).Select(notice => "Troqueles " + (at + 1) + ": " + notice));
            return notices;
        }

        // The beam of the frame, and the stiffeners and the holes of its joint, by what they are and not by their number.
        private static IEnumerable<string> Named(SteelFramePlacedSide side, IEnumerable<string> notices)
        {
            foreach (var notice in notices)
            {
                var named = side.Arrival is int own ? notice.Replace("la viga " + (own + 1) + ".", "la viga del marco.").Replace("la viga " + (own + 1) + ":", "la viga del marco:") : notice;
                var content = side.Parts.Column.Content;
                if (named.StartsWith(Others, StringComparison.Ordinal) && Enumerable.Range(side.FirstGroup, content.HoleGroups.Count - side.FirstGroup).Concat(Enumerable.Range(side.FirstStiffener, content.Stiffeners.Count - side.FirstStiffener))
                    .Any(at => named == Others + (at + 1) + ".")) named = "se enciman con los de la unión.";
                yield return named;
            }
        }

        /// <summary>What is to say of the base of a column.</summary>
        public static IReadOnlyList<string> BaseNoticesOf(SteelFramePlacedSide side)
        {
            var content = side.Parts.Column.Content;
            if (content.Base == null) return new[] { "La columna no lleva placa base." };
            return SteelColumnRules.BaseNoticesOf(side.Parts).Select(notice => SteelColumnSection.Capital(notice.Text))
                .Concat(Enumerable.Range(0, content.Gussets.Count).SelectMany(at => Named(side, SteelColumnRules.GussetNoticesOf(side.Parts, at)).Select(notice => "Cartabones" + (content.Gussets.Count > 1 ? " " + (at + 1) : string.Empty) + ": " + notice))).ToArray();
        }

        // ------------------------------------------------------------------ the joints

        private const string NoStiffeners = "Sin atiesadores en la columna: solo si quien calcula dice que su patín y su alma alcanzan.";

        /// <summary>What is to say of the joint of a side.</summary>
        public static IReadOnlyList<string> JointNoticesOf(SteelFrameParts parts, SteelFramePlacedSide side)
        {
            var (joint, column, beam) = (side.Joint, side.Section, parts.Beam.Section);
            var notices = new List<string>();
            if (Turns(joint))
                notices.Add(joint.Over == null ? "Esta unión deja girar a la viga: con ella el marco no se sostiene solo de lado y necesita contraviento o que la otra unión sea rígida; que lo diga quien calcula."
                    : "Con los tornillos " + (column.IsTube ? "a los lados del tubo" : "entre los patines") + ", esta unión se suele tomar como una que deja girar a la viga: el marco necesita contraviento o que la otra unión sea rígida, y eso lo dice quien calcula.");
            if (IsMaybe(joint)) notices.Add("Con tornillos afuera " + (column.IsTube ? "del tubo" : "de los patines") + " puede ser rígida, según la tapa, los tornillos y los atiesadores. Eso lo dice quien calcula.");
            if (side.Arrival is int arrival)
                notices.AddRange(SteelColumnRules.ArrivalNoticesOf(side.Parts, arrival)
                    // The holes of the beam are looked at with the ones of its groups.
                    .Where(notice => !notice.EndsWith("quedan fuera del patín de la viga.", StringComparison.Ordinal) && !notice.EndsWith("quedan bajo el alma de la viga.", StringComparison.Ordinal))
                    // Of a plate that goes up more than the column, and of the angle over the beam, there is more to say here.
                    .Where(notice => !(joint.EndPlate != null && notice.StartsWith("lo que la recibe pasa", StringComparison.OrdinalIgnoreCase)) && !notice.StartsWith("el ángulo de arriba no cabe", StringComparison.OrdinalIgnoreCase)));
            if ((joint.Seat?.HasTopAngle ?? joint.Bracket?.HasTopAngle) == true && parts.Top + SteelColumnParts.TopAngleLeg > side.Parts.ProfileEnd + 1e-6)
                notices.Add("El ángulo de arriba no cabe: ahí termina la columna. Quítalo, o haz que la columna siga más arriba.");
            if (joint.Angles != null) notices.AddRange(SteelBeamRules.AngleNoticesOf(parts.Beam, side.IsRight));
            if (joint.EndPlate is { } plate) EndPlateNotices(notices, parts, side, plate);
            if (joint.FlangePlates is { } plates) FlangePlateNotices(notices, parts, side, plates);
            if (joint.Over is { } over) OverNotices(notices, parts, side, over);
            if (joint.Seat is { HasTopAngle: false } || joint.Bracket is { HasTopAngle: false }) notices.Add("Sin el ángulo de arriba, algo más tiene que evitar que la viga se voltee.");
            if (SteelFrameJoints.IsRigid(joint.Kind) && column.TakesStiffeners)
            {
                if (joint.StiffenerThickness == null) notices.Add(NoStiffeners);
                else if (side.StiffenerHeights.Count > 1 && side.StiffenerHeights[1] - side.StiffenerHeights[0] < 3) notices.Add("Los atiesadores quedan muy juntos: no cabe la soldadura.");
                foreach (var notice in Enumerable.Range(side.FirstStiffener, side.StiffenerHeights.Count).SelectMany(at => SteelColumnRules.StiffenerNoticesOf(side.Parts, at)).Where(notice => notice.StartsWith(Others, StringComparison.Ordinal) && !IsOfJoint(side, notice)))
                    notices.Add("Sus atiesadores " + notice);
            }

            BeamHoleNotices(notices, parts, side);
            return notices.Select(SteelColumnSection.Capital).Distinct().ToArray();
        }

        private static bool IsOfJoint(SteelFramePlacedSide side, string notice) => Enumerable.Range(side.FirstStiffener, side.StiffenerHeights.Count).Any(at => notice == Others + (at + 1) + ".");

        // The holes the joint asks for in the beam, as any other of it; and how far they are from its end.
        private static void BeamHoleNotices(List<string> notices, SteelFrameParts parts, SteelFramePlacedSide side)
        {
            var (template, content, joint) = (parts.Frame.Content.Beam.HoleGroups.Count, parts.Beam.Beam.Content, side.Joint);
            var from = side.IsRight ? SteelBeamFrom.RightEnd : SteelBeamFrom.LeftEnd;
            foreach (var at in Enumerable.Range(template, content.HoleGroups.Count - template).Where(at => content.HoleGroups[at].From == from))
            {
                var group = content.HoleGroups[at];
                notices.AddRange(Apart(SteelBeamRules.GroupNoticesOf(parts.Beam, at), parts.Beam.GroupClashes, at, template).Where(notice => notice != "se enciman con los de una unión.")
                    // One on the bearing plate of its own joint is where it has to be.
                    .Where(notice => joint.Over == null || !notice.Contains("sobre la placa de apoyo", StringComparison.Ordinal) && !notice.EndsWith("del largo del perfil.", StringComparison.Ordinal)) // the overhang says the second
                    .Select(notice => "en " + (group.Place == SteelBeamHolePlace.Web ? "el alma" : "el patín") + " de la viga, " + (notice.StartsWith("se enciman", StringComparison.Ordinal) ? "los barrenos " + notice.Replace(Others, "se enciman con los troqueles del grupo ") : notice.Replace("troqueles", "barrenos").Replace("troquel", "barreno"))));
                if (joint.Over == null && group.At < Edge * group.Diameter - 1e-6) notices.Add(group.Place == SteelBeamHolePlace.Web ? "En el alma, los barrenos quedan muy cerca de la punta de la viga." : "Los primeros barrenos quedan muy cerca de la punta de la viga.");
            }
        }

        private static void EndPlateNotices(List<string> notices, SteelFrameParts parts, SteelFramePlacedSide side, SteelFrameEndPlate plate)
        {
            var (column, beam, shape) = (side.Section, parts.Beam.Section, side.EndPlate);
            var (least, nut) = (Edge * plate.HoleDiameter - 1e-6, plate.HoleDiameter / 2 + SteelBeamRules.NutRoom - 1e-6);
            if (column.IsTube) notices.Add("La columna es un tubo: no hay por dónde apretar la tuerca. Usa una columna IPR (W), o una unión soldada a la columna.");
            else if (plate.Gage / 2 < column.WebThickness / 2 + nut) notices.Add("Los barrenos quedan junto al alma de la columna: no entra la tuerca.");
            if ((column.FlangeWidth - plate.Gage) / 2 < least) notices.Add("Los barrenos quedan a menos de 1 1/2 diámetros de la orilla del patín de la columna.");
            if (plate.Gage / 2 < beam.WebThickness / 2 + nut) notices.Add("Los barrenos quedan junto al alma de la viga: no entra la tuerca.");
            if (plate.Gage / 2 < beam.Width / 2 + nut && shape.Rows.Any(down => new[] { plate.Above, plate.Above + beam.Height - beam.FlangeThickness }.Any(top => down > top - nut && down < top + beam.FlangeThickness + nut))) notices.Add("Hay barrenos pegados a un patín de la viga: no entra la tuerca.");
            if (shape.Rows.Zip(shape.Rows.Skip(1), (one, next) => next - one).Any(apart => apart < 2 * plate.HoleDiameter)) notices.Add("Los barrenos van muy juntos: sepáralos más.");
            if (parts.Top + plate.Above > side.Parts.ProfileEnd + 1e-6) notices.Add(side.Side.Top.GoesOn ? "La placa sube más que la columna: deja más columna arriba de la viga." : "La placa sube más que la columna: haz que la columna siga arriba de la viga, o baja la placa.");
            if (plate.Haunch is { } haunch && haunch.Tall > haunch.Along + 1e-6) notices.Add("El cartabón es más alto que largo: revisa sus medidas.");
            if (plate.Haunch is { } flat && flat.Tall < flat.Along / 4 - 1e-6) notices.Add("El cartabón queda casi plano y su placa sale muy larga: revisa sus medidas.");
            var groups = Enumerable.Range(side.FirstGroup, side.Parts.Column.Content.HoleGroups.Count - side.FirstGroup).ToArray();
            var ofColumn = groups.SelectMany(at => SteelColumnRules.GroupNoticesOf(side.Parts, at)).ToArray();
            if (ofColumn.Any(notice => notice.Contains("junto a un atiesador", StringComparison.Ordinal))) notices.Add("Hay barrenos junto a un atiesador de la columna: no entra la tuerca.");
            if (ofColumn.Any(notice => notice.Contains("cartabón de la base", StringComparison.Ordinal))) notices.Add("Hay barrenos junto a un cartabón de la base.");
            var others = side.Parts.HoleClashes.Where(pair => pair.One < side.FirstGroup && pair.Other >= side.FirstGroup).Select(pair => pair.One + 1).Distinct().ToArray();
            if (others.Length > 0) notices.Add("Sus barrenos se enciman con los troqueles del grupo " + SteelBeamNumbers.Listed(others) + " de la columna.");
        }

        private static void FlangePlateNotices(List<string> notices, SteelFrameParts parts, SteelFramePlacedSide side, SteelFrameFlangePlates plates)
        {
            var column = side.Section;
            if (plates.Width > column.Deep + 1e-6) notices.Add("Las placas miden " + Inches(plates.Width.Value) + " de ancho y el patín de la columna " + Inches(column.Deep) + ".");
            if ((plates.Width - plates.Gage) / 2 < Edge * plates.HoleDiameter - 1e-6) notices.Add("Los barrenos quedan a menos de 1 1/2 diámetros de la orilla de las placas.");
            if (plates.Rows > 1 && plates.Pitch < 2 * plates.HoleDiameter) notices.Add("Los barrenos de los patines van muy juntos: sepáralos más.");
            if (side.Side.Top.GoesOn && parts.Top + plates.Shim + plates.Thickness > side.Parts.ProfileEnd + 1e-6) notices.Add("La placa de arriba queda más alta que la columna: deja más columna arriba de la viga.");
            if (column.IsTube) notices.Add("La columna es un tubo: su pared recibe todo lo que jalan las placas. Que lo revise quien calcula, o usa una columna IPR (W).");
        }

        private static void OverNotices(List<string> notices, SteelFrameParts parts, SteelFramePlacedSide side, SteelFrameOver over)
        {
            var (column, beam, joint) = (side.Section, parts.Beam.Section, side.Joint);
            var (least, nut) = (Edge * over.HoleDiameter - 1e-6, over.HoleDiameter / 2 + SteelBeamRules.NutRoom - 1e-6);
            var gage = over.Gage.Value;
            if (over.CapAlong < column.Width - 1e-6 || over.CapAcross < column.Deep - 1e-6) notices.Add("La columna se sale de la tapa.");
            bool IsByEdge(double along, double across) => side.CapHoles.Any(hole => Math.Min(along / 2 - Math.Abs(hole.X), across / 2 - Math.Abs(hole.Z)) < least);
            if (IsByEdge(over.CapAlong.Value, over.CapAcross.Value)) notices.Add("Los barrenos quedan a menos de 1 1/2 diámetros de la orilla de la tapa.");
            if (over.Bearing is { } bearing)
            {
                if (IsByEdge(bearing.Along.Value, bearing.Across.Value)) notices.Add("Los barrenos quedan a menos de 1 1/2 diámetros de la orilla de la placa de apoyo.");
                if (bearing.Along < Math.Min(over.CapAlong.Value, column.Width) - 1e-6) notices.Add("La placa de apoyo es más corta que el peralte de la columna: la viga no apoya sobre sus dos patines.");
                if (bearing.Along / 2 > side.Half + over.Overhang + 1e-6) notices.Add("La placa de apoyo pasa de la punta de la viga: dale más vuelo, o hazla más corta.");
            }

            if (column.IsTube && side.CapHoles.Any(hole => Math.Abs(hole.X) - nut < column.Width / 2 && Math.Abs(hole.Z) - nut < column.Deep / 2)) notices.Add("La columna es un tubo: adentro no hay cómo apretar la tuerca. Ponlos afuera.");
            else if (side.CapHoles.Any(hole => column.Boxes.Any(box => box.Part != SteelBeamSectionPart.Bore && hole.X + nut > box.MinX && hole.X - nut < box.MaxX && hole.Z + nut > box.MinZ && hole.Z - nut < box.MaxZ))) notices.Add("Los barrenos chocan con la columna: no entra la tuerca.");
            var isBySides = over.Bearing != null && gage >= beam.Width;
            // By the sides of the flange the nut has to miss its weld too; through it, its edge is looked at with its other holes.
            if (isBySides && gage / 2 < beam.Width / 2 + nut + 0.3125) notices.Add("Los barrenos quedan pegados al patín de la viga: la tuerca choca con él o con su soldadura. Sepáralos más, o mételos al patín.");
            if (!isBySides && gage >= beam.Width) notices.Add("Los barrenos quedan fuera del patín de la viga.");
            if (!isBySides && side.CapHoles.Any(hole => side.Half + over.Overhang + side.Towards * hole.X < least)) notices.Add("Los barrenos de afuera quedan en la punta de la viga, o más allá: dale más vuelo.");
            if (joint.StiffenerThickness == null) notices.Add("Sin atiesadores en el alma de la viga: ahí se apoya en la columna. Solo si quien calcula dice que su alma alcanza.");
            if (over.CapGusset is { } gusset)
            {
                if ((over.CapAlong.Value - column.Width) / 2 < 1.5) notices.Add("La tapa casi no sobresale de la columna: no hay dónde poner los cartabones. Hazla más ancha.");
                else if (over.Bolts != SteelFrameBolts.Inside && gage / 2 < gusset.Thickness / 2 + nut) notices.Add("Los barrenos quedan junto a un cartabón de la tapa: no entra la tuerca.");
            }
        }
    }
}
