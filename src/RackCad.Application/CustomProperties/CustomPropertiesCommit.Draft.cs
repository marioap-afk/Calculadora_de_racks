using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using RackCad.Application.Persistence;

namespace RackCad.Application.CustomProperties
{
    /// <summary>
    /// The whole draft of the custom properties of a rack as ONE commit (I-64 A-14, cuarta tanda, va; VA-07 and VA-08): the tab «Propiedades»
    /// of an editor of the RackCad window edits the collection freely, and its «Actualizar» writes it in every view of the rack.
    /// </summary>
    public static partial class CustomPropertiesCommit
    {
        public const string DraftChangedText =
            "Las propiedades de este rack cambiaron en el dibujo desde que se abrió el editor: no se escribieron. Cierra el editor y vuelve a abrirlo con «Editar aquí».";

        /// <summary>
        /// What the editor read of the properties: the rack and the distinct collections of its views (not their handles, so a view that the
        /// redraw of the same «Actualizar» removes does not count as a change). The text of a linked property is not part of it (I-74 Lote 19,
        /// ADR-0065): it is the one of its variable, and it is written with the text the variable has then.
        /// </summary>
        public static string DraftFingerprint(RackCustomPropertiesAuthorityResult authority)
            => authority == null ? null
                : (authority.RackId ?? string.Empty) + "|" + string.Join("|", authority.Members.Select(m => m.DraftForm ?? string.Empty)
                    .Distinct(StringComparer.Ordinal).OrderBy(f => f, StringComparer.Ordinal));

        /// <summary>
        /// The payloads of a whole draft on a FRESH projection: the authority is evaluated again, its properties must be the ones the editor
        /// read (<paramref name="fingerprint"/>), the draft is applied with the rules of each mutation (<see cref="CustomPropertiesBatch"/>)
        /// over the one collection of the rack or, for a unify, over the chosen view while it is still a safe source; every member gets it.
        /// </summary>
        public static CustomPropertiesCommitResult ForRackDraft(
            IEnumerable<RackCustomPropertiesDefinition> fresh,
            RackCustomPropertiesSelection selection,
            Func<string, bool> isKnownKind,
            string fingerprint,
            IReadOnlyList<CustomPropertyDraftEntry> entries,
            string unifiedFrom,
            PropertyTexts texts = null)
        {
            var now = FreshAuthority(fresh, selection, isKnownKind, out var missing);
            if (missing != null) return missing;
            return PlanDraft(now, fingerprint, entries, unifiedFrom, texts);
        }

        /// <summary>The plan of a draft over an authority already evaluated (the pure half of <see cref="ForRackDraft"/>).</summary>
        public static CustomPropertiesCommitResult PlanDraft(
            RackCustomPropertiesAuthorityResult now, string fingerprint, IReadOnlyList<CustomPropertyDraftEntry> entries, string unifiedFrom,
            PropertyTexts texts = null)
        {
            if (now == null)
                return CustomPropertiesCommitResult.Refused(CustomPropertiesCommitRefusal.SelectionMissing, "No hay propiedades que escribir.", null);
            if (!IsTheOneRead(fingerprint, DraftFingerprint(now), texts))
                return CustomPropertiesCommitResult.Refused(CustomPropertiesCommitRefusal.DisplayedStateChanged, DraftChangedText, now.Outcome);

            CustomPropertiesReadResult over;
            if (unifiedFrom == null)
            {
                if (now.Outcome != RackCustomPropertiesAuthorityOutcome.Single) return NotWritable(now);
                over = now.Collection;
            }
            else
            {
                var option = now.UnifyOptions.FirstOrDefault(o => string.Equals(o.SourceHandle, unifiedFrom, StringComparison.Ordinal));
                var source = now.Members.FirstOrDefault(m => string.Equals(m.Handle, unifiedFrom, StringComparison.Ordinal));
                if (now.Outcome != RackCustomPropertiesAuthorityOutcome.Divergent || option == null || !option.IsAvailable || source == null)
                    return CustomPropertiesCommitResult.Refused(CustomPropertiesCommitRefusal.UnifyUnavailable,
                        "Ya no se puede unificar desde esa vista: no se escribieron las propiedades.", now.Outcome);
                over = source.Collection;
            }

            var applied = CustomPropertiesBatch.Apply(over, WithoutReleased(over, entries, texts), texts ?? PropertyTexts.Unknown);
            if (!applied.Succeeded)
                return CustomPropertiesCommitResult.Refused(CustomPropertiesCommitRefusal.MutationRejected, applied.Error, now.Outcome, applied.Rejection);

            var document = applied.Document;
            document.SchemaVersion = SchemaVersionPolicy.ResolveWriteVersion(document.SchemaVersion, CustomPropertiesDocument.CurrentSchemaVersion);
            return CustomPropertiesCommitResult.Planned(PlanFor(now.Members, document), document, default, now.Outcome);
        }

        // ------------------------------------------------------------------ the links the page «Variables» took away (I-74 Lote 19, ADR-0065)

        // A linked entry of the canonical form (CustomPropertiesCanonicalForm.OfDraft): its id, its name and its variable, without its text.
        private static readonly Regex LinkedEntry = new Regex(
            "\"id\":\"(?<id>[^\"]+)\",\"name\":(?<name>\"(?:[^\"\\\\]|\\\\.)*\"),\"value\":\"\",\"variable\":\"(?<variable>[^\"]+)\"", RegexOptions.CultureInvariant);

        /// <summary>
        /// The properties of now are the ones the editor read, save the links that «Desvincular todos y eliminar» took away since: the variable
        /// is not in the drawing any more and the property has its text by itself. The user asked for it in this same window, so it does not make
        /// the draft of another rack collection; any other difference does.
        /// </summary>
        private static bool IsTheOneRead(string read, string now, PropertyTexts texts)
        {
            if (string.Equals(read, now, StringComparison.Ordinal)) return true;
            if (read == null || now == null || texts == null || !texts.IsKnown) return false;
            var without = now;
            var expected = LinkedEntry.Replace(read, linked =>
            {
                if (texts.TextOf(linked.Groups["variable"].Value) != null || now.Contains(linked.Value, StringComparison.Ordinal)) return linked.Value;
                var entry = "\"id\":\"" + linked.Groups["id"].Value + "\",\"name\":" + linked.Groups["name"].Value + ",\"value\":";
                without = Regex.Replace(without, Regex.Escape(entry) + "\"(?:[^\"\\\\]|\\\\.)*\"(?!,\"variable\")", _ => entry + "null");
                return entry + "null";
            });
            return string.Equals(expected, without, StringComparison.Ordinal);
        }

        // The row of the editor that still follows a variable the drawing does not have, when the property in the drawing already lost the link.
        private static IReadOnlyList<CustomPropertyDraftEntry> WithoutReleased(
            CustomPropertiesReadResult over, IReadOnlyList<CustomPropertyDraftEntry> entries, PropertyTexts texts)
        {
            if (texts == null || !texts.IsKnown || entries == null || over?.Document == null) return entries;
            return entries.Select(entry =>
            {
                if (entry == null || !entry.IsLinked || texts.TextOf(entry.VariableId) != null) return entry;
                var now = over.Document.Entries.FirstOrDefault(property => string.Equals(property.Id, entry.Id, StringComparison.OrdinalIgnoreCase));
                return now == null || now.IsLinked ? entry : entry with { VariableId = null, Value = now.Value };
            }).ToList();
        }
    }
}
