using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using RackCad.Application.Catalogs;
using RackCad.Application.Drawing;
using RackCad.Application.StructuralSections.Geometry;
using RackCad.Application.Systems.Cantilever;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.Selective;
using RackCad.Application.Systems.Shared;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>
    /// I-92 (V06) — the fingerprint of what a lateral cut DRAWS, so two cuts are called equivalent only when AutoCAD would draw the same
    /// entities for both. It is read from the plan the Plugin inserts (never from a label, a length or a number), and it carries every
    /// field the drawers consume:
    /// <list type="bullet">
    /// <item>a <see cref="HeaderRunPlan"/> (Selectivo, Dinámico, Push Back): every instance with its role, piece, block, view, insertion,
    /// anchor, rotation, mirrors, dynamic parameters, text, text height and dimension offset and style; every nested header with its pieces and
    /// its placements. Nested block NAMES are left out: they are identity (the name of the block definition), not geometry.</item>
    /// <item>a <see cref="CantileverViewPlan"/>: every curve with its role (its layer), kind, points, closure and diameter. The piece id is
    /// left out: it carries the station it belongs to and the materializer never draws it.</item>
    /// </list>
    /// One exception, by order of the Owner (I-92 D-1): the text of a cut's OWN post number, the label Selectivo draws with «Numerar
    /// frentes», is left out (<see cref="Of(HeaderRunPlan, HeaderBlockInstance)"/>). Such cuts draw the same but for that number, and each
    /// one still draws its own; the label still counts by its place and height, and every other text counts whole.
    /// The comparison is EXACT (round-trip doubles): a cut that differs by any amount is a different cut. A false «different» only leaves the
    /// cut on its own, which is the safe side; a false «same» would hide a cut, so there is no tolerance.
    /// </summary>
    public static class RackCutSignature
    {
        /// <summary>The fingerprint of a header plan; null for no plan.</summary>
        public static string Of(HeaderRunPlan plan) => Of(plan, ownNumber: null);

        /// <summary>
        /// I-92 D-1: the fingerprint of a header plan that leaves out the TEXT of one label, <paramref name="ownNumber"/>, the very
        /// instance a builder drew as the cut's own number (Selectivo «Numerar frentes»). That label still counts by everything else
        /// (place, height, view); every other text, number or not, counts whole. The label is found by reference, never by how it
        /// reads; a plan that does not hold it exactly once, loose, proves nothing (null).
        /// </summary>
        public static string Of(HeaderRunPlan plan, HeaderBlockInstance ownNumber)
        {
            if (plan == null) return null;
            var parts = new List<string>();
            foreach (var group in plan.Headers ?? Array.Empty<HeaderGroup>())
            {
                var content = string.Join("\u001e", (group.Instances ?? Array.Empty<HeaderBlockInstance>()).Select(Of).OrderBy(s => s, StringComparer.Ordinal));
                foreach (var placement in group.Placements ?? Array.Empty<HeaderPlacement>())
                    parts.Add("H[" + D(placement.InsertionX) + ";" + D(placement.InsertionY) + ";" + (placement.Mirrored ? "M" : "-") + "]{" + content + "}");
            }

            var found = 0;
            foreach (var instance in plan.LooseInstances ?? Array.Empty<HeaderBlockInstance>())
            {
                var own = ownNumber != null && ReferenceEquals(instance, ownNumber);
                if (own) found++;
                parts.Add("L" + Of(instance, own));
            }

            if (ownNumber != null && found != 1) return null;
            parts.Sort(StringComparer.Ordinal);
            return "HRP\u001d" + string.Join("\u001d", parts);
        }

        /// <summary>The fingerprint of a Cantilever plan; null for no plan or a plan that draws nothing (an empty plan proves nothing).</summary>
        public static string Of(CantileverViewPlan plan)
        {
            if (plan == null || plan.IsEmpty) return null;
            var parts = plan.Curves.Select(curve =>
            {
                var text = new StringBuilder();
                text.Append(curve.Role).Append('|').Append(curve.Kind).Append('|').Append(curve.IsClosed ? 'C' : 'O').Append('|')
                    .Append(curve.CircleDiameter.HasValue ? D(curve.CircleDiameter.Value) : "-");
                foreach (var point in curve.Points ?? Array.Empty<Geometry.Point2D>()) text.Append('|').Append(D(point.X)).Append(',').Append(D(point.Y));
                return text.ToString();
            }).ToList();
            parts.Sort(StringComparer.Ordinal);
            return "CVP" + plan.View + "\u001d" + string.Join("\u001d", parts);
        }

        private static string Of(HeaderBlockInstance instance) => Of(instance, ownNumber: false);

        private static string Of(HeaderBlockInstance instance, bool ownNumber)
        {
            if (instance == null) return "null";
            var text = new StringBuilder();
            text.Append(instance.Role).Append('|').Append(T(instance.PieceId)).Append('|').Append(T(instance.BlockName)).Append('|').Append(T(instance.View))
                .Append('|').Append(D(instance.Insertion.X)).Append(',').Append(D(instance.Insertion.Y))
                .Append('|').Append(D(instance.ConnectionAnchor.X)).Append(',').Append(D(instance.ConnectionAnchor.Y))
                .Append('|').Append(D(instance.RotationRadians)).Append('|').Append(instance.MirroredX ? 'X' : '-').Append(instance.MirroredY ? 'Y' : '-')
                .Append('|').Append(ownNumber ? OwnNumber : T(instance.Text)).Append('|').Append(D(instance.TextHeight)).Append('|').Append(D(instance.DimensionOffset))
                .Append('|').Append(T(instance.DimensionStyleName));
            // The drawer sets the parameters by name, case-insensitively: two spellings of one name are one parameter.
            foreach (var pair in instance.DynamicParameters.OrderBy(p => p.Key.ToUpperInvariant(), StringComparer.Ordinal))
                text.Append('|').Append(T(pair.Key.ToUpperInvariant())).Append('=').Append(D(pair.Value));
            return text.ToString();
        }

        // Stands for the text of the cut's own number: T never writes «#» (it writes «~» or a length), so no real text reads the same.
        private const string OwnNumber = "#";

        // Free text goes with its length first, so no text can make two different instances read the same ("a|b" + "c" vs "a" + "b|c").
        private static string T(string value) => value == null ? "~" : value.Length.ToString(CultureInfo.InvariantCulture) + ":" + value;

        // Round-trip, culture-free; −0 is 0 (the same number).
        private static string D(double value) => (value == 0.0 ? 0.0 : value).ToString("R", CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// I-92 (V06) — the fingerprints of the lateral cuts of each system, by address, from the SAME plans the Plugin inserts
    /// (<c>RackViewBatchProducts</c>): a cut whose plan cannot be built gets none, and stays on its own in the panel.
    /// </summary>
    public static class RackCutSignatures
    {
        /// <summary>
        /// Selectivo: one per post with a corte, from <see cref="SelectiveLateralBuilder.CortePlan"/>. I-92 D-1 (Owner, 2026-12-22): the
        /// post number each corte draws with «Numerar frentes» (<see cref="SelectiveCorte.FrontNumber"/>) does not tell two cortes apart;
        /// everything else of the corte does.
        /// </summary>
        public static IReadOnlyDictionary<RackViewAddress, string> Selective(SelectiveRackSystem system, RackCatalog catalog)
            => Safely(() => new SelectiveLateralBuilder().Cortes(system, catalog)
                .ToDictionary(cut => RackViewAddress.Post(cut.PostIndex), cut => RackCutSignature.Of(SelectiveLateralBuilder.CortePlan(cut, catalog, null), cut.FrontNumber)));

        /// <summary>Dinámico: one per post with a corte, from the plan of the corte.</summary>
        public static IReadOnlyDictionary<RackViewAddress, string> Dynamic(DynamicRackSystem system, RackCatalog catalog)
            => Safely(() => OfCortes(system == null ? null : new DynamicSystemLateralBuilder().Cortes(system, catalog)));

        /// <summary>The cortes a system already built (Push Back: <c>PushBackSystemLateralBuilder.Cortes</c>, whose plan is the one drawn).</summary>
        public static IReadOnlyDictionary<RackViewAddress, string> OfCortes(IEnumerable<DynamicLateralCorte> cortes)
            => Safely(() => (cortes ?? Enumerable.Empty<DynamicLateralCorte>())
                .Where(cut => cut != null)
                .GroupBy(cut => cut.PostIndex)
                .ToDictionary(g => RackViewAddress.Post(g.Key), g => g.Count() == 1 ? RackCutSignature.Of(g.First().Plan) : null));

        /// <summary>Cantilever: one per station of a resolved line, from the lateral plan of that station.</summary>
        public static IReadOnlyDictionary<RackViewAddress, string> Cantilever(CantileverLineAssembly line, StructuralSectionGeometryFactory geometry)
            => Safely(() =>
            {
                var result = new Dictionary<RackViewAddress, string>();
                if (line == null || geometry == null || line.IsBlocked) return result;
                for (var i = 0; i < line.Stations.Count; i++)
                    result[RackViewAddress.Station(i)] = RackCutSignature.Of(CantileverViewPlanBuilder.Build(line, CantileverViewKind.Lateral, geometry, i));
                return result;
            });

        /// <summary>The options with the fingerprint of each lateral cut that has one; the other views are left as they are.</summary>
        public static IReadOnlyList<RackViewInsertOption> Attach(IEnumerable<RackViewInsertOption> options, IReadOnlyDictionary<RackViewAddress, string> signatures)
            => (options ?? Enumerable.Empty<RackViewInsertOption>())
                .Select(option => option != null && signatures != null && RackViewInsertChoice.IsIndexedCut(option.Address)
                                  && signatures.TryGetValue(option.Address, out var signature)
                    ? option with { DrawnSignature = signature }
                    : option)
                .ToList();

        // A plan that cannot be built proves nothing: no fingerprint, so every cut stays on its own.
        private static IReadOnlyDictionary<RackViewAddress, string> Safely(Func<IReadOnlyDictionary<RackViewAddress, string>> build)
        {
            try
            {
                return build() ?? new Dictionary<RackViewAddress, string>();
            }
            catch (Exception ex)
            {
                Diagnostics.RackLog.Exception("I-92 firmas de los cortes", ex); // safe, but not silent
                return new Dictionary<RackViewAddress, string>();
            }
        }
    }

    /// <summary>I-92 (V06): lateral cuts the panel offers that draw exactly the same, in their natural order, under a letter («A»).</summary>
    public sealed record RackCutEquivalenceGroup(string Letter, IReadOnlyList<RackViewAddress> Members);

    /// <summary>
    /// I-92 (V06): how the panel words the equivalent cuts. A post is a «poste» and a station an «estación», always by the number the panel
    /// shows (index + 1); a cut is never called by a frente.
    /// </summary>
    public static class RackCutEquivalenceText
    {
        /// <summary>«igual que el poste 1», «igual que los postes 1 y 4»; empty for a cut in no group.</summary>
        public static string SameAs(RackViewInsertChoice choice, RackViewAddress address)
        {
            var group = choice?.CutGroupOf(address);
            if (group == null) return string.Empty;
            var others = group.Members.Where(m => !m.Equals(address)).ToList();
            var station = address.Variant.Kind == RackViewVariantKind.Station;
            var article = others.Count == 1 ? (station ? "la " : "el ") : (station ? "las " : "los ");
            return "igual que " + article + Numbers(others);
        }

        /// <summary>
        /// The line under the lateral cuts: which cuts draw the same, by group letter, and which ones could not be compared. Empty when the
        /// panel offers fewer than two cuts.
        /// </summary>
        public static string Describe(RackViewInsertChoice choice)
        {
            if (choice == null) return string.Empty;
            var cuts = choice.OfferedCuts;
            if (cuts.Count < 2) return string.Empty;
            var unproved = choice.UnprovedCuts;
            if (unproved.Count == cuts.Count) return "No se pudo comprobar si los cortes se dibujan iguales: elígelos uno a uno.";

            string text;
            if (choice.HasEquivalentCuts)
            {
                text = "Se dibujan iguales: " + string.Join("; ", choice.CutGroups.Select(g => g.Letter + ", " + Numbers(g.Members))) + ".";
                var alone = cuts.Count(c => choice.CutGroupOf(c) == null && !unproved.Contains(c));
                if (alone > 0) text += alone == 1 ? " El otro corte es distinto." : " Los otros " + alone.ToString(CultureInfo.InvariantCulture) + " cortes son distintos.";
            }
            else
            {
                text = "Cada corte se dibuja distinto.";
            }

            if (unproved.Count > 0)
            {
                var station = unproved[0].Variant.Kind == RackViewVariantKind.Station;
                var of = unproved.Count == 1 ? (station ? "de la " : "del ") : (station ? "de las " : "de los ");
                text += " No se pudo comprobar el dibujo " + of + Numbers(unproved) + ": " + (unproved.Count == 1 ? "queda aparte." : "quedan aparte.");
            }
            return text;
        }

        /// <summary>«poste 3», «postes 1, 4 a 7 y 9», «estaciones 2 y 3»: runs of three or more consecutive numbers as «4 a 7».</summary>
        public static string Numbers(IEnumerable<RackViewAddress> addresses)
        {
            var list = (addresses ?? Enumerable.Empty<RackViewAddress>()).ToList();
            if (list.Count == 0) return string.Empty;
            var station = list[0].Variant.Kind == RackViewVariantKind.Station;
            var noun = list.Count == 1 ? (station ? "estación" : "poste") : (station ? "estaciones" : "postes");
            var numbers = list.Select(a => a.Variant.Index + 1).Distinct().OrderBy(n => n).ToList();
            var runs = new List<string>();
            for (var i = 0; i < numbers.Count;)
            {
                var j = i;
                while (j + 1 < numbers.Count && numbers[j + 1] == numbers[j] + 1) j++;
                if (j - i >= 2) runs.Add(numbers[i].ToString(CultureInfo.InvariantCulture) + " a " + numbers[j].ToString(CultureInfo.InvariantCulture));
                else for (var k = i; k <= j; k++) runs.Add(numbers[k].ToString(CultureInfo.InvariantCulture));
                i = j + 1;
            }

            var joined = runs.Count == 1 ? runs[0] : string.Join(", ", runs.Take(runs.Count - 1)) + " y " + runs[runs.Count - 1];
            return noun + " " + joined;
        }
    }
}
