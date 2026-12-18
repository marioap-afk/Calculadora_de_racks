using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>
    /// The counts of the structure a variable gives (I-74 Lote 08, ADR-0060 §§4-5), put in a design as typing each number in its field puts
    /// it: with the draft of the window, so a new fondo copies the first one and a new front or level copies the last, and what is left out
    /// leaves. First the type of the cabeceras (Lote 18), then the fondos, then the fronts of each fondo that stays, then the levels of each front that stays; a count of an element
    /// that a count before took away is not put. Nothing here decides a value: the counts come resolved and in their domain.
    /// </summary>
    internal static class SelectiveStructureCounts
    {
        /// <summary>
        /// <paramref name="design"/> with <paramref name="counts"/> (rows of <see cref="SelectiveCountProperties"/> with their value): itself
        /// when every count is the one it has. Null, with the reason in <paramref name="problem"/>, when they cannot be put.
        /// </summary>
        internal static SelectivePalletDesign Apply(
            SelectivePalletDesign design, IReadOnlyList<(SelectiveLinkedPropertyDescriptor Row, double Value)> counts, SelectiveLinkedContext context,
            string name, out string problem)
        {
            problem = null;
            if (counts.All(count => SelectiveLinkedValues.Value(count.Row, design, context) is not double now || Same(now, count.Value))) return design;
            if (context.Products == null)
            {
                problem = "sin el catálogo no se puede cambiar la estructura que da una variable";
                return null;
            }

            var draft = new SelectiveDraftEditor(context) { KeepsIdleSafety = true }; // it has no link that says why a family draws nothing
            if (!draft.LoadFrom(design, new Dictionary<PropertyId, LinkedPropertyEditState>(), name))
            {
                problem = draft.LastError ?? "no se pudo leer el rack para cambiar su estructura";
                return null;
            }

            var refusal = Put(draft, counts);
            if (refusal == null && !draft.Recompose()) refusal = draft.LastError;
            if (refusal == null) return draft.Design;
            problem = refusal;
            return null;
        }

        /// <summary>The counts in their order, in <paramref name="draft"/>; why one cannot be put, or null. The caller recomposes.</summary>
        internal static string Put(SelectiveDraftEditor draft, IReadOnlyList<(SelectiveLinkedPropertyDescriptor Row, double Value)> counts)
        {
            foreach (var type in counts.Where(count => count.Row.PropertyId == SelectiveChoiceProperties.HeaderType))
            {
                if (draft.PutHeaderType(type.Value) is { } error) return error;
            }

            foreach (var count in counts.Where(count => count.Row.PropertyId == SelectiveCountProperties.Fondos))
            {
                if (Whole(count.Value) != draft.FondoCount && draft.SetFondoCount(Whole(count.Value)).Error is { } error) return error;
            }

            foreach (var count in Of(counts, SelectiveCountProperties.FondoFronts))
            {
                var fondo = count.Place.A;
                if (fondo >= draft.FondoCount || Whole(count.Value) == draft.FrontCount(fondo)) continue;
                if (draft.WithinScope(fondo, () => draft.SetFrontCount(Whole(count.Value))).Error is { } error) return error;
            }

            foreach (var count in Of(counts, SelectiveCountProperties.FrontLevels))
            {
                var (fondo, front) = (count.Place.A, count.Place.B);
                if (fondo >= draft.FondoCount || front >= draft.FrontCount(fondo) || Whole(count.Value) == draft.LevelCount(fondo, front)) continue;
                if (draft.WithinScope(fondo, () => draft.SetLevelCount(new[] { front }, Whole(count.Value))).Error is { } error) return error;
            }

            return null;
        }

        // The counts of the elements of one measure, in the order of their places.
        private static IEnumerable<(SelectivePlace Place, double Value)> Of(
            IReadOnlyList<(SelectiveLinkedPropertyDescriptor Row, double Value)> counts, PropertyId measure)
            => counts.Where(count => SelectivePlace.BaseOf(count.Row.PropertyId) == measure && count.Row.Place.HasValue)
                .Select(count => (count.Row.Place.Value, count.Value)).OrderBy(count => count.Item1, SelectivePlace.ByPosition);

        private static int Whole(double value) => (int)Math.Round(value);

        private static bool Same(double a, double b) => Math.Abs(a - b) < 1e-9;

        /// <summary>
        /// Whether <paramref name="a"/> and <paramref name="b"/> have the same structure: the same type of cabecera, the same fondos, the same
        /// fronts in each one and the same levels in each front.
        /// </summary>
        internal static bool SameStructure(SelectivePalletDesign a, SelectivePalletDesign b)
            => a != null && b != null && Shape(a).SequenceEqual(Shape(b));

        private static IEnumerable<int> Shape(SelectivePalletDesign design)
        {
            yield return (int)design.HeaderConstruction;
            var fondos = Math.Max(1, design.DepthCount);
            yield return fondos;
            for (var fondo = 0; fondo < fondos; fondo++)
            {
                var fronts = SelectivePlaces.FrontCount(design, fondo);
                yield return fronts;
                for (var front = 0; front < fronts; front++) yield return SelectivePlaces.Bay(design, SelectivePlace.Front(fondo, front))?.Levels.Count ?? 0;
            }
        }

        /// <summary>
        /// The document a change of variables writes for a rack whose structure a count changed (ADR-0060 §4): <paramref name="authored"/> with
        /// the structure of <paramref name="effective"/>, the numbers behind its links as they were, and with no link of an element it no
        /// longer has. Itself when the structure is the same.
        /// </summary>
        internal static SelectivePalletDesignDocument Follow(
            SelectivePalletDesignDocument authored, SelectivePalletDesign effective, SelectiveLinkedContext context)
        {
            if (authored == null || effective == null) return authored;
            if (SameStructure(authored.ToDomain(), effective))
            {
                // I-74 Lote 09 (ADR-0062 §5): a box of the grid of the safety also goes with the larguero a piso a variable takes away, with the
                // same structure. Only its link leaves: the rest is the document as it was.
                var gone = GoneBoxes(authored, effective, context);
                if (gone.Count == 0) return authored;
                var store = new SelectivePalletDesignStore();
                var copy = store.Deserialize(store.Serialize(authored));
                foreach (var token in gone) copy.PropertyValues.Remove(token);
                return copy;
            }

            var next = authored.WithDesign(effective, null, null, context);
            // The views of the dimensions are the rack's, not the structure's: as they were, also «never chosen» (Lote 09, ADR-0062 §6).
            next.DimensionViews = authored.DimensionViews;
            if (next.PropertyValues == null) return next;
            var boxes = GoneBoxes(next, effective, context);
            boxes.AddRange(GoneLevels(next, effective, context));
            foreach (var token in next.PropertyValues.Keys.ToList())
            {
                if (boxes.Contains(token) || (PropertyId.TryParse(token, out var property) && context.Properties.TryGetDescriptor(property, out var row)
                    && row.Place is { } place && !SelectivePlaces.Exists(next, place)))
                {
                    next.PropertyValues.Remove(token);
                }
            }

            return next;
        }

        // The links of boxes of the grid of the safety that the effective design does not have (its larguero went with its larguero a piso).
        private static List<string> GoneBoxes(SelectivePalletDesignDocument document, SelectivePalletDesign effective, SelectiveLinkedContext context)
            => document.PropertyValues == null ? new List<string>()
                : document.PropertyValues.Keys.Where(token => PropertyId.TryParse(token, out var property)
                        && context.Properties.TryGetDescriptor(property, out var row)
                        && row.Place is { Kind: SelectivePlaceKind.SafetyCell or SelectivePlaceKind.PostLevel } box && !SelectivePlaces.Exists(effective, box))
                    .ToList();

        // The links of the levels of the desviador a post no longer has (revisión independiente del Lote 18, hallazgo 8): they are counted over the
        // rack resolved, as the window counts them, because two fronts with a larguero at the same height give one level.
        private static IEnumerable<string> GoneLevels(SelectivePalletDesignDocument document, SelectivePalletDesign effective, SelectiveLinkedContext context)
        {
            var levels = context.Properties.RowsFor(document.PropertyValues.Keys).Where(row => row.ElementKind == SelectivePlaceKind.PostLevel && row.Place.HasValue).ToList();
            return levels.Count == 0 || SelectiveDesviadorColumns.Of(effective, context.Products) is not { } columns
                ? Enumerable.Empty<string>()
                : levels.Where(row => row.Place.Value.B >= columns.LevelsAt(row.Place.Value.A)).Select(row => row.PropertyId.Value);
        }

        /// <summary>
        /// What a change of the counts does to a rack, for its notice (ADR-0060 §4): «pasa de 2 a 3 fondos», «el fondo 1 pasa de 5 a 3 frentes»,
        /// «F2 del fondo 1 pasa de 4 a 5 niveles». Empty when the structure is the same.
        /// </summary>
        internal static IReadOnlyList<string> Changes(SelectivePalletDesign before, SelectivePalletDesign after)
        {
            var changes = new List<string>();
            if (before == null || after == null) return changes;
            if (HeaderTypes.Change(before.HeaderConstruction, after.HeaderConstruction) is { } type) changes.Add(type);
            var fondosBefore = Math.Max(1, before.DepthCount);
            var fondosAfter = Math.Max(1, after.DepthCount);
            if (fondosBefore != fondosAfter) changes.Add("pasa de " + Count(fondosBefore, "fondo", "fondos") + " a " + Count(fondosAfter, "fondo", "fondos"));
            var many = Math.Max(fondosBefore, fondosAfter) > 1;
            for (var fondo = 0; fondo < Math.Min(fondosBefore, fondosAfter); fondo++)
            {
                var frontsBefore = SelectivePlaces.FrontCount(before, fondo);
                var frontsAfter = SelectivePlaces.FrontCount(after, fondo);
                if (frontsBefore != frontsAfter)
                {
                    changes.Add((many ? "el fondo " + N(fondo) + " pasa" : "pasa") + " de " + Count(frontsBefore, "frente", "frentes") + " a "
                                + Count(frontsAfter, "frente", "frentes"));
                }

                for (var front = 0; front < Math.Min(frontsBefore, frontsAfter); front++)
                {
                    var at = SelectivePlace.Front(fondo, front);
                    var levelsBefore = SelectivePlaces.Bay(before, at)?.Levels.Count ?? 0;
                    var levelsAfter = SelectivePlaces.Bay(after, at)?.Levels.Count ?? 0;
                    if (levelsBefore != levelsAfter)
                    {
                        changes.Add("F" + N(front) + (many ? " del fondo " + N(fondo) : string.Empty) + " pasa de " + Count(levelsBefore, "nivel", "niveles")
                                    + " a " + Count(levelsAfter, "nivel", "niveles"));
                    }
                }
            }

            return changes;
        }

        /// <summary>
        /// The notice of a change of the structure (ADR-0060 §4): «Cambia su estructura: pasa de 5 a 3 frentes. Lo que se quita se va con sus
        /// vínculos y con sus vistas colocadas.» (the view of a fondo or of a post that leaves is erased, as «Actualizar» does). Null when the
        /// structure is the same.
        /// </summary>
        internal static string Notice(SelectivePalletDesign before, SelectivePalletDesign after)
        {
            var changes = Changes(before, after);
            return changes.Count == 0 ? null : Notice(changes, shrinks: Grows(after, before), grows: Grows(before, after)); // what shrinks is what grows the other way
        }

        /// <summary>The same words for the racks of every system (I-74 Lote 15).</summary>
        internal static string Notice(IReadOnlyList<string> changes, bool shrinks, bool grows)
            => "Cambia su estructura: " + string.Join("; ", changes) + "."
               + (shrinks ? " Lo que se quita se va con sus vínculos y con sus vistas colocadas." : string.Empty)
               + (grows ? " Lo nuevo es copia de lo que ya había, sin vínculos." : string.Empty);

        // Whether a count of the structure grows from before to after.
        private static bool Grows(SelectivePalletDesign before, SelectivePalletDesign after)
        {
            if (Math.Max(1, after.DepthCount) > Math.Max(1, before.DepthCount)) return true;
            for (var fondo = 0; fondo < Math.Min(Math.Max(1, before.DepthCount), Math.Max(1, after.DepthCount)); fondo++)
            {
                var fronts = SelectivePlaces.FrontCount(after, fondo);
                if (fronts > SelectivePlaces.FrontCount(before, fondo)) return true;
                for (var front = 0; front < Math.Min(fronts, SelectivePlaces.FrontCount(before, fondo)); front++)
                {
                    var at = SelectivePlace.Front(fondo, front);
                    if ((SelectivePlaces.Bay(after, at)?.Levels.Count ?? 0) > (SelectivePlaces.Bay(before, at)?.Levels.Count ?? 0)) return true;
                }
            }

            return false;
        }

        private static string N(int index) => (index + 1).ToString(CultureInfo.InvariantCulture);

        internal static string Count(int count, string one, string many) => count.ToString(CultureInfo.InvariantCulture) + " " + (count == 1 ? one : many);
    }
}
