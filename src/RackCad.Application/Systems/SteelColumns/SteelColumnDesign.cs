using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using RackCad.Application.Persistence;
using RackCad.Domain.Systems.Shared;
using RackCad.Domain.Systems.SteelColumns;

namespace RackCad.Application.Systems.SteelColumns
{
    /// <summary>
    /// I-88 (ADR-0086): the words that say which view of a column a block is, in the envelope of each view. They are the column's own, as those of a mezzanine: the code shared by the
    /// racks never takes a view of a column for one of a rack. FROZEN from the first persistence.
    /// </summary>
    public static class SteelColumnViewWords
    {
        private static readonly (SteelColumnViewKind Kind, string Word)[] Words =
        {
            (SteelColumnViewKind.Frontal, "columna-frontal"),
            (SteelColumnViewKind.Planta, "columna-planta"),
            (SteelColumnViewKind.LateralRight, "columna-lateral-derecha"),
        };

        public static string Of(SteelColumnViewKind kind) => Words.First(word => word.Kind == kind).Word;

        /// <summary>The inverse of <see cref="Of"/>; null when the word is not of a column.</summary>
        public static SteelColumnViewKind? KindOf(string view)
        {
            foreach (var (kind, word) in Words)
                if (string.Equals(view?.Trim(), word, StringComparison.OrdinalIgnoreCase)) return kind;
            return null;
        }

        /// <summary>The name of a view in a list of the views of a rack; null when the word is not of a column.</summary>
        public static string NameOf(string view) => KindOf(view) is SteelColumnViewKind kind ? SteelColumnViews.LabelOf(kind).ToLowerInvariant() : null;

        /// <summary>How the window names a view by the word of its envelope; null when it is not of a column.</summary>
        public static string LabelOf(string view) => KindOf(view) is SteelColumnViewKind kind ? "Vista " + SteelColumnViews.LabelOf(kind).ToLowerInvariant() : null;
    }

    /// <summary>
    /// I-88 (ADR-0086): the design a column carries in the envelope of each of its views, and how it is read back: the design wrapper (<see cref="RackProjectDocument"/>,
    /// <c>Kind = SteelColumn</c>) with the column in its slot. Every view of a column carries the SAME envelope but for its view.
    /// </summary>
    public static class SteelColumnDesign
    {
        /// <summary>The design wrapper of <paramref name="column"/> as JSON; <paramref name="source"/>, a project read before, keeps its unknown fields.</summary>
        public static string JsonOf(SteelColumn column, RackProject source = null)
        {
            if (column == null) throw new ArgumentNullException(nameof(column));
            return new RackProjectStore().Serialize(RackProject.ForSteelColumn(column).WithSourceMetadataFrom(source));
        }

        /// <summary>
        /// The project of a column read from the design of its envelope. A design that is not a column, a document of a later major and a field missing all throw
        /// <see cref="InvalidOperationException"/>: a column is never read as something else.
        /// </summary>
        public static RackProject Read(string designJson)
        {
            RackProject project;
            try
            {
                project = new RackProjectStore().Deserialize(designJson);
            }
            catch (ArgumentException ex)
            {
                throw new InvalidOperationException(ex.Message, ex);
            }

            if (project == null || project.Kind != RackSystemKind.SteelColumn || project.SteelColumn == null) throw new InvalidOperationException("Los datos del rack no son de una columna.");
            return project;
        }

        /// <summary>
        /// The envelope of one view, as the JSON written in its block. Like the payload builders of the other kinds (D-21, T-GRD-02), it takes the envelope the view had as a
        /// PARAMETER and passes it as it is to the composer, so the custom properties of the rack survive; a new view gives the one of the column it joins, or none.
        /// </summary>
        public static string PayloadOf(string designJson, string rackId, string name, SteelColumnViewKind kind, RackEmbedDocument source = null)
        {
            if (string.IsNullOrWhiteSpace(designJson)) throw new ArgumentException("Falta el diseño de la columna.", nameof(designJson));
            if (string.IsNullOrWhiteSpace(rackId)) throw new ArgumentException("Falta la identidad de la columna.", nameof(rackId));
            var embed = RackEmbedComposer.Compose(source, RackEmbedDocument.KindSteelColumn, rackId, name, SteelColumnViewWords.Of(kind), -1, designJson);
            return new RackEmbedStore().Serialize(embed);
        }

        /// <summary>The design of an independent copy (RACKDUPLICAR): the same column, which follows the same template, with the name of the copy. The unknown fields survive.</summary>
        public static string Renamed(string designJson, string name)
        {
            Read(designJson); // never a copy of what is not a column this version reads

            var wrapper = JsonNode.Parse(designJson, documentOptions: new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true })!.AsObject();
            var column = wrapper[KeyOf(wrapper, nameof(RackProjectDocument.SteelColumn))]!.AsObject();
            column[KeyOf(column, nameof(SteelColumnDocument.Name))] = name;
            return wrapper.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
        }

        private static string KeyOf(JsonObject node, string name) => node.Select(member => member.Key).FirstOrDefault(key => string.Equals(key, name, StringComparison.OrdinalIgnoreCase)) ?? name;
    }

    /// <summary>I-88: the names of the blocks of a column: the prefix, the name of the column (cut so the end always fits) and the view.</summary>
    public static class SteelColumnBlockNames
    {
        public const string Prefix = "RACKCAD_COLUMNA_";

        /// <summary>The longest the prefix and the name get; the end of a view and «_n» always fit in the 255 of AutoCAD.</summary>
        public const int HeadLength = 180;

        /// <summary>The first name free for that view of that column: the suggested one, or with «_n» from 2.</summary>
        public static string Free(string name, SteelColumnViewKind kind, Func<string, bool> taken)
        {
            var suggested = Suggest(name, kind);
            if (!taken(suggested)) return suggested;
            for (var index = 2; ; index++)
                if (suggested + "_" + index.ToString(CultureInfo.InvariantCulture) is var numbered && !taken(numbered)) return numbered;
        }

        public static string Suggest(string name, SteelColumnViewKind kind)
        {
            var head = Sanitize(Prefix + (string.IsNullOrWhiteSpace(name) ? "COLUMNA" : name.Trim()));
            return (head.Length > HeadLength ? head.Substring(0, HeadLength) : head) + kind switch
            {
                SteelColumnViewKind.Frontal => "_FRONTAL",
                SteelColumnViewKind.Planta => "_PLANTA",
                _ => "_LATERAL_DER",
            };
        }

        // Letters (accents folded), digits, «_» and «-»; anything else becomes «_».
        private static string Sanitize(string name)
        {
            var builder = new StringBuilder(name.Length);
            foreach (var ch in name.Normalize(NormalizationForm.FormD))
                if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
                    builder.Append((ch >= 'A' && ch <= 'Z') || (ch >= 'a' && ch <= 'z') || (ch >= '0' && ch <= '9') || ch == '_' || ch == '-' ? ch : '_');
            return builder.ToString();
        }
    }
}
