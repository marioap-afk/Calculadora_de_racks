using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using RackCad.Application.CustomProperties;
using RackCad.Application.Persistence;

namespace RackCad.Application.ProjectVariables
{
    /// <summary>A rack with custom properties linked to a text variable (I-74 Lote 19, ADR-0065), and the names of those properties.</summary>
    public sealed record RackPropertyUse(string RackId, string RackName, IReadOnlyList<string> Properties);

    /// <summary>One view whose custom properties a plan writes: its definition, the collection it had when the plan was made and the one it gets.</summary>
    public sealed record RackPropertiesView(string DefinitionId, string Before, JsonElement After);

    /// <summary>
    /// The custom properties of one rack that follow a text variable (I-74 Lote 19, ADR-0065). Only the data of its views changes: nothing is
    /// drawn again.
    /// </summary>
    public sealed record RackPropertiesMutation(string RackId, string RackName, IReadOnlyList<RackPropertiesView> Views);

    /// <summary>
    /// The custom properties of the racks that are linked to text variables (I-74 Lote 19, ADR-0065). PURE: over the sweep of the drawing, of
    /// every system, because every rack carries its properties the same way, in the envelope of each of its views.
    ///
    /// <para>
    /// A view is read only when the text of its collection names the variable, so a drawing without links costs what it did and a collection of
    /// another version that has nothing to do with the variable stops nothing. One that names it and cannot be written by this build ABORTS the
    /// operation: leaving it behind would be a change that looks complete and is not.
    /// </para>
    /// <para>
    /// Each view is written from its OWN collection, changing only the linked properties: views that were different stay different in the rest,
    /// and the tab «Propiedades» of the rack says so as before.
    /// </para>
    /// </summary>
    public static class RackPropertyLinks
    {
        /// <summary>What a rack says instead of the names of its properties when it names the variable and this build cannot read them.</summary>
        internal const string UnreadableName = "(esta versión no la puede leer)";

        /// <summary>
        /// The racks with properties linked to <paramref name="variable"/>, in the order of the sweep. One whose collection names it and cannot
        /// be read counts as one that uses it (<see cref="UnreadableName"/>): showing it stops nothing, and deleting the variable does.
        /// </summary>
        internal static IReadOnlyList<RackPropertyUse> UsesOf(IReadOnlyList<ProjectVariableScanEntry> entries, VariableId variable)
        {
            var uses = new List<(string RackId, string Name, List<string> Properties)>();
            foreach (var (entry, read) in Naming(entries, new[] { variable.Value }))
            {
                var names = !CanWrite(entry, read)
                    ? new List<string> { UnreadableName }
                    : read.Document.Entries.Where(property => CustomPropertiesBatch.SameVariable(property.VariableId, variable.Value)).Select(property => property.Name).ToList();
                if (names.Count == 0) continue;

                var at = uses.FindIndex(use => string.Equals(use.RackId, entry.RackId, StringComparison.OrdinalIgnoreCase));
                if (at < 0)
                {
                    at = uses.Count;
                    uses.Add((entry.RackId, entry.RackName, new List<string>()));
                }

                foreach (var name in names)
                    if (!uses[at].Properties.Contains(name, StringComparer.Ordinal)) uses[at].Properties.Add(name);
            }

            return uses.Select(use => new RackPropertyUse(use.RackId, use.Name, use.Properties)).ToList();
        }

        /// <summary>
        /// What the racks get when <paramref name="followed"/> change their text and <paramref name="released"/> go away: the property of a
        /// followed variable gets the text of <paramref name="texts"/>; the one of a released variable loses the link and keeps the text of
        /// <paramref name="before"/>, the one its variable had. Only the racks that change; null and why when it cannot be decided.
        /// </summary>
        internal static IReadOnlyList<RackPropertiesMutation> Follow(
            IReadOnlyList<ProjectVariableScanEntry> entries, PropertyTexts before, PropertyTexts texts,
            IReadOnlyCollection<string> followed, IReadOnlyCollection<string> released, out string error)
        {
            if (!Linked(entries, followed.Concat(released).ToList(), out var views, out error)) return null;
            var store = new CustomPropertiesStore();
            var racks = new List<(string RackId, string Name, List<RackPropertiesView> Views)>();
            foreach (var (entry, collection) in views)
            {
                if (!Follow(collection, before, texts, released)) continue;
                var at = racks.FindIndex(rack => string.Equals(rack.RackId, entry.RackId, StringComparison.OrdinalIgnoreCase));
                if (at < 0)
                {
                    at = racks.Count;
                    racks.Add((entry.RackId, entry.RackName, new List<RackPropertiesView>()));
                }

                racks[at].Views.Add(new RackPropertiesView(entry.DefinitionId, entry.CustomProperties.Value.GetRawText(), store.ToElement(collection)));
            }

            return racks.Select(rack => new RackPropertiesMutation(rack.RackId, rack.Name, rack.Views)).ToList();
        }

        /// <summary>Why the plan cannot be written any more: a view it writes is not there, or its properties are others; null when it can.</summary>
        internal static string Refusal(IReadOnlyList<RackPropertiesMutation> planned, IReadOnlyList<ProjectVariableScanEntry> current)
        {
            foreach (var rack in planned)
            {
                foreach (var view in rack.Views)
                {
                    var now = (current ?? Array.Empty<ProjectVariableScanEntry>())
                        .FirstOrDefault(entry => string.Equals(entry?.DefinitionId, view.DefinitionId, StringComparison.Ordinal));
                    if (now?.CustomProperties == null || !string.Equals(now.CustomProperties.Value.GetRawText(), view.Before, StringComparison.Ordinal))
                        return ChangedText(rack.RackName);
                }
            }

            return null;
        }

        internal static string ChangedText(string rackName)
            => "Las propiedades de " + (string.IsNullOrWhiteSpace(rackName) ? "un rack sin nombre" : rackName.Trim())
               + " cambiaron en el dibujo desde que se planeó el cambio: no se escribió nada.";

        /// <summary>
        /// The envelope of a view with the properties of the plan, from the envelope the drawing holds when it is written (the redraw of the same
        /// plan may have written another design in it, and that design stays).
        /// </summary>
        public static string Payload(RackEmbedDocument current, RackPropertiesView view)
            => new RackEmbedStore().Serialize(RackEmbedComposer.WithCustomProperties(current, view.After));

        /// <summary>Puts in a collection the texts of its variables; false when nothing of it changes.</summary>
        internal static bool Follow(CustomPropertiesDocument collection, PropertyTexts before, PropertyTexts texts, IReadOnlyCollection<string> released)
        {
            var changes = false;
            foreach (var property in collection.Entries.Where(property => property.IsLinked))
            {
                var isReleased = released.Contains(property.VariableId.Trim(), StringComparer.OrdinalIgnoreCase);
                var text = isReleased ? before.TextOf(property.VariableId) : texts.TextOf(property.VariableId);
                if (text != null && !string.Equals(property.Value, text, StringComparison.Ordinal))
                {
                    property.Value = text;
                    changes = true;
                }

                if (!isReleased) continue;
                property.VariableId = null;
                changes = true;
            }

            return changes;
        }

        // The views with a property linked to one of the variables, each with its collection; false and why when one that names it cannot be written.
        private static bool Linked(
            IReadOnlyList<ProjectVariableScanEntry> entries, IReadOnlyCollection<string> variables,
            out List<(ProjectVariableScanEntry Entry, CustomPropertiesDocument Collection)> views, out string error)
        {
            views = new List<(ProjectVariableScanEntry, CustomPropertiesDocument)>();
            error = null;
            foreach (var (entry, read) in Naming(entries, variables))
            {
                if (!CanWrite(entry, read))
                {
                    error = "Las propiedades de " + (string.IsNullOrWhiteSpace(entry.RackName) ? "un rack sin nombre" : entry.RackName.Trim())
                            + " usan esta variable de texto y esta versión no las puede escribir: "
                            + (read.CanWrite ? "el rack es de un tipo que no conoce («" + entry.Kind + "»)." : read.Error);
                    return false;
                }

                if (read.Document.Entries.Any(property => variables.Any(variable => CustomPropertiesBatch.SameVariable(property.VariableId, variable))))
                    views.Add((entry, read.Document));
            }

            return true;
        }

        // A rack of a kind this version does not know is not written either, as its tab «Propiedades» (ADR-0039 §7).
        private static bool CanWrite(ProjectVariableScanEntry entry, CustomPropertiesReadResult read) => read.CanWrite && RackEmbedDocument.IsKnownKind(entry.Kind);

        // The views whose collection names one of the variables in its text, read.
        private static IEnumerable<(ProjectVariableScanEntry Entry, CustomPropertiesReadResult Read)> Naming(
            IReadOnlyList<ProjectVariableScanEntry> entries, IReadOnlyCollection<string> variables)
        {
            if (variables.Count == 0) yield break;
            var store = new CustomPropertiesStore();
            foreach (var entry in entries ?? Array.Empty<ProjectVariableScanEntry>())
            {
                if (entry?.CustomProperties == null || string.IsNullOrWhiteSpace(entry.RackId)) continue;
                var raw = entry.CustomProperties.Value.GetRawText();
                if (variables.Any(variable => raw.Contains(variable, StringComparison.OrdinalIgnoreCase)))
                    yield return (entry, store.ReadElement(entry.CustomProperties));
            }
        }
    }
}
