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
    /// calculates it. What the pages of the columns and of the beams say of a piece is said here with their own words, and the frame only adds what is of the three together.
    /// </summary>
    public static class SteelFrameRules
    {
        /// <summary>What there has to be between the columns, and under the beam.</summary>
        public const double LeastSpan = 48;

        public const double LeastClear = 24;

        /// <summary>What a person needs to go under standing.</summary>
        private const double Person = 78;

        /// <summary>A frame with its three pieces: the only one there is to compute.</summary>
        public static bool IsWhole(SteelFrame frame) => frame?.Content is { } content && SteelBeamRules.IsWhole(new SteelBeam { Content = content.Beam }) && IsWhole(content.Left) && IsWhole(content.Right);

        private static bool IsWhole(SteelFrameSide side) => SteelColumnRules.IsWhole(new SteelColumn { Content = side?.Column });

        private static string Inches(double value) => SteelBeamNumbers.Inches(Math.Round(value * 16) / 16);

        private static bool Between(double value, double least, double most) => value >= least && value <= most; // false for NaN

        // «El perfil…», or «A la viga…», after «Viga: »; a word written in capitals stays.
        private static string Lower(string text) => text.Length > 1 && char.IsUpper(text[0]) && (char.IsLower(text[1]) || text[1] == ' ') ? char.ToLowerInvariant(text[0]) + text.Substring(1) : text;

        // ------------------------------------------------------------------ the errors

        /// <summary>Why the frame cannot be drawn; none when it can. That its joints do not agree is not one of them (D-86).</summary>
        public static IReadOnlyList<string> ErrorsOf(SteelFrame frame, StructuralSectionCatalog catalog)
        {
            if (!IsWhole(frame)) return new[] { "Al marco le faltan datos: elige sus columnas y su viga." };
            var content = frame.Content;
            var errors = new List<string>();
            foreach (var isRight in new[] { false, true })
            {
                var (side, name) = (content.SideAt(isRight), "Columna " + (isRight ? "B" : "A") + ": ");
                // As long as it can be: what is wrong with it whatever its height is.
                errors.AddRange(SteelColumnRules.ErrorsOf(new SteelColumn { Height = SteelColumnRules.MostHeight, Content = side.Column }, catalog).Where(error => !IsOfPlace(error)).Select(error => name + Lower(error)));
                if (!Between(side.Above, 0, SteelBeamRules.MostMeasure)) errors.Add(name + "arriba de la viga sigue de 0 a " + SteelBeamNumbers.Plain(SteelBeamRules.MostMeasure) + " in.");
            }

            errors.AddRange(SteelBeamRules.ErrorsOf(new SteelBeam { Length = SteelBeamRules.MostLength, Content = content.Beam }, catalog).Select(error => "Viga: " + Lower(error)));
            if (!Between(frame.Span, 0, SteelBeamRules.MostLength)) errors.Add("El claro no puede pasar de " + SteelBeamNumbers.Plain(SteelBeamRules.MostLength) + " in.");
            if (!Between(frame.Height, 0, SteelColumnRules.MostHeight)) errors.Add("El alto no puede pasar de " + SteelBeamNumbers.Plain(SteelColumnRules.MostHeight) + " in.");
            if (errors.Count > 0) return errors.Distinct().ToArray();

            // With every measure right, what only the pieces in their place say.
            if (SteelFrameParts.Of(frame, catalog) is not { } parts) return new[] { "Un perfil del marco no está en el catálogo: elige otro." };
            if (parts.SpanOfFaces < LeastSpan - 1e-6) errors.Add("Entre las columnas quedan " + Inches(Math.Max(0, parts.SpanOfFaces)) + ": el claro es muy corto, hacen falta " + SteelBeamNumbers.Inches(LeastSpan) + ".");
            if (parts.Clear < LeastClear - 1e-6) errors.Add("Bajo la viga y sus uniones quedan " + Inches(Math.Max(0, parts.Clear)) + ": el marco es muy bajo, hacen falta " + SteelBeamNumbers.Inches(LeastClear) + ".");
            if (errors.Count > 0) return errors;
            foreach (var side in parts.Sides) errors.AddRange(SteelColumnRules.ErrorsOf(side.Own, catalog).Select(error => "Columna " + side.Letter + ": " + Lower(error)));
            errors.AddRange(SteelBeamRules.ErrorsOf(parts.Beam.Beam, catalog).Select(error => "Viga: " + Lower(error)));
            return errors;
        }

        /// <summary>Why a column cannot be drawn whatever its height is; null when it can.</summary>
        internal static string ErrorOf(SteelColumnContent column, StructuralSectionCatalog catalog) => SteelColumnRules.ErrorsOf(new SteelColumn { Height = SteelColumnRules.MostHeight, Content = column }, catalog).FirstOrDefault(error => !IsOfPlace(error));

        /// <summary>The same of a beam, whatever its length is.</summary>
        internal static string ErrorOf(SteelBeamContent beam, StructuralSectionCatalog catalog) => SteelBeamRules.ErrorsOf(new SteelBeam { Length = SteelBeamRules.MostLength, Content = beam }, catalog).FirstOrDefault();

        // The height of a column is of the frame: what depends on it is looked at with the one it has.
        private static bool IsOfPlace(string error) => error.Contains("queda fuera de la columna", StringComparison.Ordinal) || error.Contains("queda fuera del perfil", StringComparison.Ordinal);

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
        public static IReadOnlyList<string> NoticesOf(SteelFrame frame, StructuralSectionCatalog catalog) => SteelFrameParts.Of(frame, catalog) is { } parts ? NoticesOf(new SteelFrameCheck(parts)) : Array.Empty<string>();

        public static IReadOnlyList<string> NoticesOf(SteelFrameCheck check) => OpenNoticesOf(check).Concat(FrameNoticesOf(check)).Concat(BothOf("Unión", "Uniones", isRight => JointNoticesOf(check.At(isRight))))
            .Concat(BothOf("Columna", "Columnas", isRight => ColumnNoticesOf(check.Parts, check.Parts.SideAt(isRight)))).Concat(BeamNoticesOf(check.Parts).Select(notice => "Viga: " + Lower(notice))).ToArray();

        /// <summary>The joints that do not agree: the frame can be inserted all the same, and it says so (D-86).</summary>
        public static IReadOnlyList<string> OpenNoticesOf(SteelFrameCheck check) => BothOf("Unión", "Uniones", isRight => check.At(isRight) is { Fits: false } joint ? new[] { joint.Title + "." } : Array.Empty<string>());

        /// <summary>The notices of the two sides, each with its letter; the ones that are of both, once.</summary>
        public static IReadOnlyList<string> BothOf(string one, string many, Func<bool, IReadOnlyList<string>> of)
        {
            var (left, right) = (of(false), of(true));
            return left.Select(notice => (right.Contains(notice) ? many + " A y B: " : one + " A: ") + Lower(notice)).Concat(right.Except(left).Select(notice => one + " B: " + Lower(notice))).ToArray();
        }

        /// <summary>The joint lets the beam turn on the column.</summary>
        public static bool Turns(SteelFrameJoint joint) => joint.Beam switch
        {
            SteelFrameUnion.Rest or SteelFrameUnion.Web => true,
            SteelFrameUnion.Face => joint.Frame.Beam.EndAt(joint.Side.IsRight).Kind == SteelBeamEndKind.WebAngles,
            // Bolts out of the column hold it more than the ones between its flanges.
            SteelFrameUnion.Over => !joint.Side.IsOver || !joint.Pairs.SelectMany(pair => pair.Beam).Any(hole => Math.Abs(hole.Along) > joint.Side.Half),
            _ => false,
        };

        /// <summary>What is to say of the frame whole.</summary>
        public static IReadOnlyList<string> FrameNoticesOf(SteelFrameCheck check)
        {
            var (parts, notices) = (check.Parts, new List<string>());
            if (check.Fits && Turns(check.Left) && Turns(check.Right)) notices.Add("Las dos uniones dejan girar a la viga: el marco no se sostiene solo de lado. Que lo revise quien calcula.");
            if (parts.Clear < Person - 1e-6) notices.Add("Abajo quedan " + Inches(parts.Clear) + " libres: una persona no pasa de pie.");
            if (parts.SpanOfFaces / 24 > parts.Beam.Section.Height + 1e-6)
                notices.Add("La viga tiene " + Inches(parts.Beam.Section.Height) + " de peralte; para este claro, la regla de claro entre 24 da " + Inches(parts.SpanOfFaces / 24) + ". Que lo revise quien calcula.");
            return notices;
        }

        private const string NoStiffeners = "La columna va sin atiesadores: solo si quien calcula dice que su patín y su alma alcanzan.";

        /// <summary>What is to say of a joint that agrees, besides what the column and the beam say of theirs.</summary>
        public static IReadOnlyList<string> JointNoticesOf(SteelFrameJoint joint)
        {
            var notices = new List<string>();
            if (!joint.Fits) return notices;
            var (side, beam) = (joint.Side, joint.Frame.Beam.Section);
            if (joint.IsWelded) notices.Add("Va soldada en obra: sus placas no traen barrenos.");
            if (joint.Arrival == null && joint.Beam == SteelFrameUnion.Face && side.Section.IsTube && !joint.IsWelded) notices.Add("La columna es un tubo: no hay por dónde apretar la tuerca. Usa una columna IPR (W) u otra unión.");
            if (SteelFrameJoints.KindOf(joint) is { } kind && SteelFrameJoints.IsRigid(kind) && side.Section.TakesStiffeners && !side.Section.Room(side.Face).IsWeb
                && !side.Parts.Stiffeners.Any(one => one.Y > joint.Frame.Bottom - joint.Frame.Under - 1 && one.Y < joint.Frame.Top + 1)) notices.Add(NoStiffeners);
            if (joint.Arrival is { Seat.HasTopAngle: false } or { Bracket.HasTopAngle: false } && joint.Beam == SteelFrameUnion.Rest) notices.Add("Sin el ángulo de arriba, algo más tiene que evitar que la viga se voltee.");
            if (SpareOf(joint) is var spare && spare > 0) notices.Add("La viga trae " + spare + (spare == 1 ? " barreno" : " barrenos") + " más en esa punta, que esta unión no usa.");
            if (joint.Beam == SteelFrameUnion.Over)
            {
                var holes = joint.Pairs[0].Beam;
                var hasPlate = joint.Frame.Beam.PlateAt(side.IsRight) != null;
                // With its plate, the bolts go at the sides of the flange and not through it (D-65).
                if (hasPlate && holes.Any(hole => Math.Abs(hole.Across) < beam.Width / 2 + hole.Diameter / 2 + SteelBeamRules.NutRoom - 1e-6)) notices.Add("Los barrenos de la placa de apoyo quedan bajo el patín de la viga: no entra el tornillo.");
                if (side.Overhang < -1e-6) notices.Add("La viga no llega a cubrir la columna: le faltan " + Inches(-side.Overhang) + ".");
            }

            return notices;
        }

        // The holes near the tip of the beam that the column does not use.
        private static int SpareOf(SteelFrameJoint joint)
        {
            if (joint.Beam is SteelFrameUnion.Face or SteelFrameUnion.Over) return 0;
            var all = new[] { SteelFramePlane.Bottom, SteelFramePlane.Top, SteelFramePlane.Web }.Sum(plane => SteelFrameEnds.JointOf(joint.Frame.Beam, joint.Side.IsRight, plane, SteelFrameEnds.MostAtSide).Count);
            return Math.Max(0, all - joint.HolesOfBeam);
        }

        /// <summary>What the page of the column says of it; not of the holes of its cap out of the beam over it when that one has its plate there, which the page of the column does not know.</summary>
        public static IReadOnlyList<string> ColumnNoticesOf(SteelFrameParts parts, SteelFramePlacedSide side)
        {
            var own = side.Own;
            return side.IsOver && own.Content.Cap?.BeamSectionId != null && parts.Beam.PlateAt(side.IsRight) != null
                ? SteelColumnRules.NoticesOf(side.PartsOf(own with { Content = own.Content with { Cap = own.Content.Cap with { BeamSectionId = null } } })) : SteelColumnRules.NoticesOf(side.OwnParts);
        }

        /// <summary>What the page of the beam says of it.</summary>
        public static IReadOnlyList<string> BeamNoticesOf(SteelFrameParts parts) => SteelBeamRules.NoticesOf(parts.Beam);
    }
}
