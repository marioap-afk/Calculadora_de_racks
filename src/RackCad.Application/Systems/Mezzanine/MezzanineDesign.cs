using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using RackCad.Application.Persistence;
using RackCad.Domain.Systems.Mezzanine;
using RackCad.Domain.Systems.Shared;

namespace RackCad.Application.Systems.Mezzanine
{
    /// <summary>
    /// I-78 (Lote 5, ADR-0077): the words that say which view of a mezzanine a block is, in the envelope of each view. They are the mezzanine's own:
    /// no other rack uses them, so the code shared by the racks never takes a view of the mezzanine for one of a rack («Llevar al almacén» looks for
    /// the «planta» of a rack by that word). FROZEN from the first persistence. The section is the number of the view: the floor, the cell, or the
    /// id of the line.
    /// </summary>
    public static class MezzanineViewWords
    {
        private static readonly (MezzanineViewKind Kind, string Word)[] Words =
        {
            (MezzanineViewKind.Plan, "planta-mezzanine"),
            (MezzanineViewKind.Section, "corte-mezzanine"),
            (MezzanineViewKind.FrontUp, "linea-frontal-arriba"),
            (MezzanineViewKind.FrontDown, "linea-frontal-abajo"),
            (MezzanineViewKind.Lateral, "linea-lateral"),
            (MezzanineViewKind.LinePlan, "linea-planta"),
        };

        /// <summary>The view and the section that the envelope of a view of the mezzanine says.</summary>
        public static (string View, int Section) Of(MezzanineViewKey key) => (Words.First(word => word.Kind == key.Kind).Word, key.Number);

        /// <summary>The inverse of <see cref="Of"/>; null when the words are not of a mezzanine or say a section that no view has.</summary>
        public static MezzanineViewKey? KeyOf(string view, int section)
        {
            foreach (var (kind, word) in Words)
                if (string.Equals(view, word, StringComparison.OrdinalIgnoreCase))
                    return section >= (kind == MezzanineViewKind.Plan ? 0 : 1) ? new MezzanineViewKey(kind, section) : null;
            return null;
        }

        /// <summary>The name of a kind of view in a list of the views of a rack, by the words of its envelope; null when the words are not of a mezzanine.</summary>
        public static string KindOf(string view, int section) => KeyOf(view, section)?.Kind switch
        {
            null => null,
            MezzanineViewKind.Plan => "planta del mezzanine",
            MezzanineViewKind.Section => "corte del mezzanine",
            MezzanineViewKind.Lateral => "lateral de línea",
            MezzanineViewKind.LinePlan => "planta de línea",
            _ => "frontal de línea",
        };

        /// <summary>How the window names a view by the words of its envelope, with no mezzanine at hand; null when the words are not of one.</summary>
        public static string LabelOf(string view, int section)
        {
            if (KeyOf(view, section) is not MezzanineViewKey key) return null;
            return key.Kind switch
            {
                MezzanineViewKind.FrontUp => "Frontal de una línea, cara de arriba",
                MezzanineViewKind.FrontDown => "Frontal de una línea, cara de abajo",
                MezzanineViewKind.Lateral => "Lateral de una línea",
                MezzanineViewKind.LinePlan => "Planta de una línea",
                _ => MezzanineViews.CaptionOf(null, key),
            };
        }
    }

    /// <summary>
    /// I-78 (Lote 5, ADR-0077): the design a mezzanine carries in the envelope of each of its views, and how it is read back. It is the design
    /// wrapper (<see cref="RackProjectDocument"/>, <c>Kind = Mezzanine</c>) with the mezzanine in its slot, written by <see cref="RackProjectStore"/>.
    /// Every view of a mezzanine carries the SAME envelope but for its view and section.
    /// </summary>
    public static class MezzanineDesign
    {
        /// <summary>The design wrapper of <paramref name="rack"/> as JSON; <paramref name="source"/>, a project read before, keeps its unknown fields.</summary>
        public static string JsonOf(MezzanineRack rack, RackProject source = null)
        {
            if (rack == null) throw new ArgumentNullException(nameof(rack));
            return new RackProjectStore().Serialize(RackProject.ForMezzanine(rack).WithSourceMetadataFrom(source));
        }

        /// <summary>
        /// The project of a mezzanine read from the design of its envelope. A design that is not a mezzanine, a document of a later major, a field missing
        /// and parts that do not match all throw <see cref="InvalidOperationException"/>: a mezzanine is never read as something else.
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

            if (project == null || project.Kind != RackSystemKind.Mezzanine || project.Mezzanine == null)
                throw new InvalidOperationException("Los datos del rack no son de un mezzanine.");
            return project;
        }

        /// <summary>
        /// The envelope of one view, as the JSON written in its block: the kind <c>mezzanine</c>, the identity and the name of the rack, the view and
        /// its section and the design. Like the payload builders of the other kinds (D-21, T-GRD-02), it takes the envelope the view had as a
        /// PARAMETER and passes it as it is to the composer: a new view gives the one of the mezzanine it joins, or none (<c>null</c>), and an update
        /// gives the real one, so the custom properties of the rack survive.
        /// </summary>
        public static string PayloadOf(string designJson, string rackId, string name, MezzanineViewKey key, RackEmbedDocument source = null)
        {
            if (string.IsNullOrWhiteSpace(designJson)) throw new ArgumentException("Falta el diseño del mezzanine.", nameof(designJson));
            if (string.IsNullOrWhiteSpace(rackId)) throw new ArgumentException("Falta la identidad del mezzanine.", nameof(rackId));
            var (view, section) = MezzanineViewWords.Of(key);
            var embed = RackEmbedComposer.Compose(source, RackEmbedDocument.KindMezzanine, rackId, name, view, section, designJson);
            return new RackEmbedStore().Serialize(embed);
        }

        /// <summary>The design of an independent copy (RACKDUPLICAR): the same mezzanine with the name of the copy. The unknown fields of the source survive.</summary>
        public static string Renamed(string designJson, string name)
        {
            Read(designJson); // never a copy of what is not a mezzanine this version reads

            // The name and nothing else: the fields a later version added deeper inside survive too. The names are matched as the store reads them, ignoring case.
            var wrapper = JsonNode.Parse(designJson, documentOptions: new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true })!.AsObject();
            var mezzanine = wrapper[KeyOf(wrapper, nameof(RackProjectDocument.Mezzanine))]!.AsObject();
            mezzanine[KeyOf(mezzanine, nameof(MezzanineDocument.Name))] = name;
            return wrapper.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
        }

        private static string KeyOf(JsonObject node, string name) =>
            node.Select(member => member.Key).FirstOrDefault(key => string.Equals(key, name, StringComparison.OrdinalIgnoreCase)) ?? name;
    }

    /// <summary>
    /// I-78 (Lote 5): the names of the blocks of one insertion: the prefix, the name of the mezzanine (cut so the end always fits) and the view. The
    /// views of one insertion share ONE number: when a name is taken, all of them take the first «_n» free for every one.
    /// </summary>
    public static class MezzanineBlockNames
    {
        public const string Prefix = "RACKCAD_MEZZANINE_";

        /// <summary>The longest the prefix and the name get; the end of a view and «_n» always fit in the 255 of AutoCAD.</summary>
        public const int HeadLength = 180;

        /// <summary>The name the block of a view would take when it is free.</summary>
        public static string Suggest(string name, MezzanineView view)
        {
            if (view == null) throw new ArgumentNullException(nameof(view));
            var head = Sanitize(Prefix + (string.IsNullOrWhiteSpace(name) ? "MEZZANINE" : name.Trim()));
            return (head.Length > HeadLength ? head.Substring(0, HeadLength) : head) + view.BlockSuffix;
        }

        /// <summary>
        /// The names of the views of one insertion, in their order: the suggested ones when none is taken, else every one with the first «_n» (from 2) that is
        /// free for all. <paramref name="taken"/> answers whether the drawing already has a block of that name.
        /// </summary>
        public static IReadOnlyList<string> Reserve(IReadOnlyList<string> names, Func<string, bool> taken)
        {
            if (names.Distinct(StringComparer.OrdinalIgnoreCase).Count() != names.Count)
                throw new ArgumentException("Dos vistas de la misma inserción tienen el mismo nombre de bloque.", nameof(names));
            if (!names.Any(taken)) return names;
            for (var index = 2; ; index++)
            {
                var numbered = names.Select(name => name + "_" + index.ToString(CultureInfo.InvariantCulture)).ToArray();
                if (!numbered.Any(taken)) return numbered;
            }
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
