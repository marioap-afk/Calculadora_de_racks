using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Persistence;

namespace RackCad.Application.CustomProperties
{
    /// <summary>
    /// One property of a draft of custom properties (I-64 A-14, cuarta tanda, va): of the collection when <see cref="Id"/> is its id,
    /// new when it is empty. The order of the draft is the order of the collection that results.
    /// </summary>
    public sealed record CustomPropertyDraftEntry(string Id, string Name, string Value)
    {
        public bool IsNew => string.IsNullOrWhiteSpace(Id);

        /// <summary>
        /// The text variable the property is linked to (I-74 Lote 19, ADR-0065); null when its value is written by hand. With it,
        /// <see cref="Value"/> is only what is shown: what is written is the text the variable has when it is written.
        /// </summary>
        public string VariableId { get; init; }

        public bool IsLinked => !string.IsNullOrWhiteSpace(VariableId);
    }

    /// <summary>The field of a property a problem of the draft belongs to.</summary>
    public enum CustomPropertyDraftField
    {
        Name = 1,
        Value = 2,
        Collection = 3,
    }

    /// <summary>One problem of a draft of custom properties: the index of its property (-1 for the collection), the field and the text.</summary>
    public sealed record CustomPropertyDraftProblem(int Index, CustomPropertyDraftField Field, string Text);

    /// <summary>
    /// A whole draft of custom properties as ONE change (cuarta tanda, va; VA-02, VA-06 and VA-07 of the Owner): the page «Variables» and
    /// the tab «Propiedades» of a rack edit the collection freely, and their «Actualizar» writes it at once. PURE.
    ///
    /// <para>
    /// It reuses the single mutations (<see cref="CustomPropertiesMutations.Apply"/>), with their rules, in an order that never judges a
    /// state the user did not ask for: deletes, then every rename through a unique temporary name (so two properties can swap names),
    /// then the values, then the creates in the order of the draft. A property the draft does not touch keeps its exact name, value and
    /// extension data, and only what the draft introduces is validated (D-05.6).
    /// </para>
    /// </summary>
    public static class CustomPropertiesBatch
    {
        /// <summary>Why a draft is not written over a collection that changed since it was read.</summary>
        public const string ChangedSinceReadText = "las propiedades del proyecto cambiaron en el dibujo desde que se leyeron.";

        /// <summary>What a page read of a collection, to compare with what the write reads again: its outcome and its persisted shape.</summary>
        public static string Fingerprint(CustomPropertiesReadResult read)
            => read == null
                ? "none"
                : read.Outcome + ":" + (read.Document == null ? string.Empty : new CustomPropertiesStore().Serialize(read.Document));

        /// <summary>Why a property is not linked: its variable is not one of text of the drawing (I-74 Lote 19, ADR-0065).</summary>
        public const string VariableMissingText = "su variable de texto ya no está en el dibujo: elige otra en la lista «Variable», o quita el vínculo.";

        /// <summary>The collection the draft leaves over <paramref name="current"/>, or the first refusal of its mutations.</summary>
        public static CustomPropertiesMutationResult Apply(CustomPropertiesReadResult current, IReadOnlyList<CustomPropertyDraftEntry> desired)
            => Apply(current, desired, PropertyTexts.Unknown);

        /// <summary>
        /// The same with the text variables of the drawing (I-74 Lote 19, ADR-0065): a linked property gets the text its variable has in
        /// <paramref name="texts"/>. A property that was already linked to a variable the drawing does not have any more keeps its link and its
        /// text; a new link to one is refused.
        /// </summary>
        public static CustomPropertiesMutationResult Apply(
            CustomPropertiesReadResult current, IReadOnlyList<CustomPropertyDraftEntry> desired, PropertyTexts texts)
        {
            if (current == null || !current.CanWrite)
            {
                return CustomPropertiesMutationResult.Rejected(CustomPropertiesRejection.NotWritable,
                    current?.Error ?? "Las propiedades personalizadas no se pueden escribir.");
            }

            desired ??= Array.Empty<CustomPropertyDraftEntry>();
            var document = current.Document;
            var byId = new Dictionary<CustomPropertyId, CustomPropertyEntryDocument>();
            foreach (var entry in document.Entries)
                if (CustomPropertyId.TryParse(entry.Id, out var id)) byId[id] = entry;

            var kept = new HashSet<CustomPropertyId>();
            foreach (var draft in desired.Where(d => !d.IsNew))
            {
                if (!CustomPropertyId.TryParse(draft.Id, out var id) || !byId.ContainsKey(id))
                    return CustomPropertiesMutationResult.Rejected(CustomPropertiesRejection.EntryNotFound,
                        "Una propiedad del borrador ya no está en el dibujo: vuelve a leer.");
                kept.Add(id);
            }

            var result = CustomPropertiesMutationResult.Success(document);
            CustomPropertiesMutationResult Step(CustomPropertiesIntent intent)
            {
                result = CustomPropertiesMutations.Apply(Read(result.Document), intent);
                return result;
            }

            foreach (var id in byId.Keys.Where(id => !kept.Contains(id)).ToList())
                if (!Step(CustomPropertiesIntent.Delete(id)).Succeeded) return result;

            var renames = desired.Where(d => !d.IsNew).Select(d => (Id: Parse(d.Id), d.Name))
                .Where(r => !string.Equals(byId[r.Id].Name, r.Name, StringComparison.Ordinal)
                            && !string.Equals(byId[r.Id].Name, (r.Name ?? string.Empty).Trim(), StringComparison.Ordinal))
                .ToList();
            foreach (var rename in renames)
                if (!Step(CustomPropertiesIntent.Rename(rename.Id, "~" + Guid.NewGuid().ToString("N"))).Succeeded) return result;
            foreach (var rename in renames)
                if (!Step(CustomPropertiesIntent.Rename(rename.Id, rename.Name)).Succeeded) return result;

            CustomPropertiesMutationResult LinkTo(CustomPropertyId id, CustomPropertyDraftEntry draft, CustomPropertyEntryDocument before)
            {
                var text = (texts ?? PropertyTexts.Unknown).TextOf(draft.VariableId);
                var same = SameVariable(before?.VariableId, draft.VariableId);
                if (text == null)
                    return same ? result : CustomPropertiesMutationResult.Rejected(CustomPropertiesRejection.VariableMissing,
                        "«" + (draft.Name ?? string.Empty).Trim() + "»: " + VariableMissingText);
                return same && string.Equals(before.Value, text, StringComparison.Ordinal) ? result : Step(CustomPropertiesIntent.Link(id, draft.VariableId, text));
            }

            foreach (var draft in desired.Where(d => !d.IsNew))
            {
                var id = Parse(draft.Id);
                if (draft.IsLinked)
                {
                    if (LinkTo(id, draft, byId[id]) is { Succeeded: false } refused) return refused;
                    continue;
                }

                if (byId[id].IsLinked && !Step(CustomPropertiesIntent.Unlink(id)).Succeeded) return result;
                if (!string.Equals(byId[id].Value, draft.Value ?? string.Empty, StringComparison.Ordinal))
                    if (!Step(CustomPropertiesIntent.ChangeValue(id, draft.Value ?? string.Empty)).Succeeded) return result;
            }

            foreach (var draft in desired.Where(d => d.IsNew))
            {
                if (!Step(CustomPropertiesIntent.Create(draft.Name, draft.IsLinked ? string.Empty : draft.Value ?? string.Empty)).Succeeded) return result;
                if (draft.IsLinked && LinkTo(result.CreatedId, draft, null) is { Succeeded: false } refused) return refused;
            }

            return result;
        }

        /// <summary>
        /// Every problem of the draft at once, for the page to show by its fields: what each property introduces (a new or renamed name,
        /// a new or changed value) is validated with the rules of its mutation, names are compared as the collection compares them, and
        /// a draft that would create past the limit says so.
        /// </summary>
        public static IReadOnlyList<CustomPropertyDraftProblem> Check(CustomPropertiesReadResult current, IReadOnlyList<CustomPropertyDraftEntry> desired)
            => Check(current, desired, PropertyTexts.Unknown);

        /// <summary>The same with the text variables of the drawing (I-74 Lote 19, ADR-0065).</summary>
        public static IReadOnlyList<CustomPropertyDraftProblem> Check(
            CustomPropertiesReadResult current, IReadOnlyList<CustomPropertyDraftEntry> desired, PropertyTexts texts)
        {
            var problems = new List<CustomPropertyDraftProblem>();
            desired ??= Array.Empty<CustomPropertyDraftEntry>();
            var byId = new Dictionary<CustomPropertyId, CustomPropertyEntryDocument>();
            foreach (var entry in current?.Document?.Entries ?? new List<CustomPropertyEntryDocument>())
                if (CustomPropertyId.TryParse(entry.Id, out var id)) byId[id] = entry;

            var empty = CustomPropertiesReadResult.Absent();
            var names = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < desired.Count; i++)
            {
                var draft = desired[i];
                byId.TryGetValue(draft.IsNew ? default : Parse(draft.Id), out var before);
                var nameChanged = before == null || !string.Equals(before.Name, (draft.Name ?? string.Empty).Trim(), StringComparison.Ordinal);
                var valueChanged = before == null || !string.Equals(before.Value, draft.Value ?? string.Empty, StringComparison.Ordinal);

                // A create over an empty collection judges a name and a value exactly as the mutation does, without the collisions.
                if (nameChanged)
                {
                    var probe = CustomPropertiesMutations.Apply(empty, CustomPropertiesIntent.Create(draft.Name, string.Empty));
                    if (!probe.Succeeded) problems.Add(new CustomPropertyDraftProblem(i, CustomPropertyDraftField.Name, probe.Error));
                }

                if (draft.IsLinked)
                {
                    // The text is the one of the variable, judged where the variable is written; here only that there is one to take.
                    if (!SameVariable(before?.VariableId, draft.VariableId) && (texts ?? PropertyTexts.Unknown).TextOf(draft.VariableId) == null)
                        problems.Add(new CustomPropertyDraftProblem(i, CustomPropertyDraftField.Value, char.ToUpperInvariant(VariableMissingText[0]) + VariableMissingText.Substring(1)));
                }
                else if (valueChanged)
                {
                    var probe = CustomPropertiesMutations.Apply(empty, CustomPropertiesIntent.Create("v", draft.Value ?? string.Empty));
                    if (!probe.Succeeded) problems.Add(new CustomPropertyDraftProblem(i, CustomPropertyDraftField.Value, probe.Error));
                }

                var comparable = Comparable(draft.Name);
                if (comparable.Length == 0) continue;
                if (names.TryGetValue(comparable, out var other))
                {
                    if (problems.All(p => !(p.Index == i && p.Field == CustomPropertyDraftField.Name)))
                        problems.Add(new CustomPropertyDraftProblem(i, CustomPropertyDraftField.Name,
                            "Ya existe otra propiedad llamada «" + (draft.Name ?? string.Empty).Trim() + "»."));
                }
                else
                {
                    names[comparable] = i;
                }
            }

            var creates = desired.Count(d => d.IsNew);
            if (creates > 0 && desired.Count > CustomPropertiesMutations.MaxEntriesOnCreate)
                problems.Add(new CustomPropertyDraftProblem(-1, CustomPropertyDraftField.Collection,
                    "Una colección admite como máximo " + CustomPropertiesMutations.MaxEntriesOnCreate + " propiedades al crear."));
            return problems;
        }

        /// <summary>The draft of a collection as it is: its properties, in order, with their ids.</summary>
        public static IReadOnlyList<CustomPropertyDraftEntry> DraftOf(CustomPropertiesDocument document)
            => (document?.Entries ?? new List<CustomPropertyEntryDocument>())
                .Select(entry => new CustomPropertyDraftEntry(entry.Id, entry.Name, entry.Value ?? string.Empty) { VariableId = entry.VariableId }).ToList();

        /// <summary>A collection with the properties of a draft (I-74 Lote 19): what a table was read with, to judge what the user changed over it.</summary>
        public static CustomPropertiesDocument DocumentOf(IReadOnlyList<CustomPropertyDraftEntry> entries)
        {
            var document = CustomPropertiesDocument.CreateNew();
            foreach (var entry in entries ?? Array.Empty<CustomPropertyDraftEntry>())
                document.Entries.Add(new CustomPropertyEntryDocument { Id = entry.Id, Name = entry.Name, Value = entry.Value, VariableId = entry.IsLinked ? entry.VariableId : null });
            return document;
        }

        /// <summary>Whether two properties are linked to the same variable; two with no link are not.</summary>
        public static bool SameVariable(string left, string right)
            => !string.IsNullOrWhiteSpace(left) && !string.IsNullOrWhiteSpace(right) && string.Equals(left.Trim(), right.Trim(), StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// Whether a property of a draft says the same as before (I-74 Lote 19): the same link, whatever text it shows, or no link and the same
        /// value. The name is judged apart.
        /// </summary>
        public static bool SameValue(CustomPropertyDraftEntry before, CustomPropertyDraftEntry after)
            => before.IsLinked || after.IsLinked
                ? SameVariable(before.VariableId, after.VariableId)
                : string.Equals(before.Value ?? string.Empty, after.Value ?? string.Empty, StringComparison.Ordinal);

        /// <summary>Whether a draft writes nothing over a collection: same properties, same order, same names and values.</summary>
        public static bool IsUnchanged(CustomPropertiesDocument document, IReadOnlyList<CustomPropertyDraftEntry> desired)
        {
            var before = DraftOf(document);
            desired ??= Array.Empty<CustomPropertyDraftEntry>();
            if (before.Count != desired.Count) return false;
            for (var i = 0; i < before.Count; i++)
            {
                if (desired[i].IsNew || !string.Equals(before[i].Id, desired[i].Id, StringComparison.OrdinalIgnoreCase)
                    || !string.Equals(before[i].Name, (desired[i].Name ?? string.Empty).Trim(), StringComparison.Ordinal)
                    || !SameValue(before[i], desired[i]))
                    return false;
            }

            return true;
        }

        private static CustomPropertiesReadResult Read(CustomPropertiesDocument document)
            => CustomPropertiesReadResult.Readable(document, Array.Empty<CustomPropertyId>());

        private static CustomPropertyId Parse(string text) => CustomPropertyId.TryParse(text, out var id) ? id : default;

        private static string Comparable(string name)
        {
            var trimmed = (name ?? string.Empty).Trim();
            if (trimmed.Length == 0) return string.Empty;
            return CustomPropertyText.TryNormalizeAccredited(trimmed, out var normalized) ? normalized.Trim() : trimmed;
        }
    }
}
