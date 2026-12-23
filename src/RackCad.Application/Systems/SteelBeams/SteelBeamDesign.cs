using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using RackCad.Application.Persistence;
using RackCad.Domain.Systems.Shared;
using RackCad.Domain.Systems.SteelBeams;

namespace RackCad.Application.Systems.SteelBeams
{
    /// <summary>
    /// I-88 (ADR-0085): the words that say which view of a beam a block is, in the envelope of each view. They are the beam's own, as those of a mezzanine: the code shared by the
    /// racks never takes a view of a beam for one of a rack. FROZEN from the first persistence.
    /// </summary>
    public static class SteelBeamViewWords
    {
        private static readonly (SteelBeamViewKind Kind, string Word)[] Words =
        {
            (SteelBeamViewKind.Frontal, "viga-frontal"),
            (SteelBeamViewKind.Planta, "viga-planta"),
            (SteelBeamViewKind.LateralLeft, "viga-lateral-izquierda"),
            (SteelBeamViewKind.LateralRight, "viga-lateral-derecha"),
        };

        public static string Of(SteelBeamViewKind kind) => Words.First(word => word.Kind == kind).Word;

        /// <summary>The inverse of <see cref="Of"/>; null when the word is not of a beam.</summary>
        public static SteelBeamViewKind? KindOf(string view)
        {
            foreach (var (kind, word) in Words)
                if (string.Equals(view?.Trim(), word, StringComparison.OrdinalIgnoreCase)) return kind;
            return null;
        }

        /// <summary>The name of a view in a list of the views of a rack; null when the word is not of a beam.</summary>
        public static string NameOf(string view) => KindOf(view) is SteelBeamViewKind kind ? SteelBeamViews.LabelOf(kind).ToLowerInvariant() : null;

        /// <summary>How the window names a view by the word of its envelope; null when it is not of a beam.</summary>
        public static string LabelOf(string view) => KindOf(view) is SteelBeamViewKind kind ? "Vista " + SteelBeamViews.LabelOf(kind).ToLowerInvariant() : null;
    }

    /// <summary>
    /// I-88 (ADR-0085): the design a beam carries in the envelope of each of its views, and how it is read back: the design wrapper (<see cref="RackProjectDocument"/>,
    /// <c>Kind = SteelBeam</c>) with the beam in its slot. Every view of a beam carries the SAME envelope but for its view.
    /// </summary>
    public static class SteelBeamDesign
    {
        /// <summary>The design wrapper of <paramref name="beam"/> as JSON; <paramref name="source"/>, a project read before, keeps its unknown fields.</summary>
        public static string JsonOf(SteelBeam beam, RackProject source = null)
        {
            if (beam == null) throw new ArgumentNullException(nameof(beam));
            return new RackProjectStore().Serialize(RackProject.ForSteelBeam(beam).WithSourceMetadataFrom(source));
        }

        /// <summary>
        /// The project of a beam read from the design of its envelope. A design that is not a beam, a document of a later major and a field missing all throw
        /// <see cref="InvalidOperationException"/>: a beam is never read as something else.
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

            if (project == null || project.Kind != RackSystemKind.SteelBeam || project.SteelBeam == null) throw new InvalidOperationException("Los datos del rack no son de una viga.");
            return project;
        }

        /// <summary>
        /// The envelope of one view, as the JSON written in its block. Like the payload builders of the other kinds (D-21, T-GRD-02), it takes the envelope the view had as a
        /// PARAMETER and passes it as it is to the composer, so the custom properties of the rack survive; a new view gives the one of the beam it joins, or none.
        /// </summary>
        public static string PayloadOf(string designJson, string rackId, string name, SteelBeamViewKind kind, RackEmbedDocument source = null)
        {
            if (string.IsNullOrWhiteSpace(designJson)) throw new ArgumentException("Falta el diseño de la viga.", nameof(designJson));
            if (string.IsNullOrWhiteSpace(rackId)) throw new ArgumentException("Falta la identidad de la viga.", nameof(rackId));
            var embed = RackEmbedComposer.Compose(source, RackEmbedDocument.KindSteelBeam, rackId, name, SteelBeamViewWords.Of(kind), -1, designJson);
            return new RackEmbedStore().Serialize(embed);
        }

        /// <summary>The design of an independent copy (RACKDUPLICAR): the same beam, which follows the same template, with the name of the copy. The unknown fields survive.</summary>
        public static string Renamed(string designJson, string name)
        {
            Read(designJson); // never a copy of what is not a beam this version reads

            var wrapper = JsonNode.Parse(designJson, documentOptions: new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true })!.AsObject();
            var beam = wrapper[KeyOf(wrapper, nameof(RackProjectDocument.SteelBeam))]!.AsObject();
            beam[KeyOf(beam, nameof(SteelBeamDocument.Name))] = name;
            return wrapper.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
        }

        private static string KeyOf(JsonObject node, string name) => node.Select(member => member.Key).FirstOrDefault(key => string.Equals(key, name, StringComparison.OrdinalIgnoreCase)) ?? name;
    }

    /// <summary>I-88: the names of the blocks of a beam: the prefix, the name of the beam (cut so the end always fits) and the view.</summary>
    public static class SteelBeamBlockNames
    {
        public const string Prefix = "RACKCAD_VIGA_";

        /// <summary>The longest the prefix and the name get; the end of a view and «_n» always fit in the 255 of AutoCAD.</summary>
        public const int HeadLength = 180;

        /// <summary>The first name free for that view of that beam: the suggested one, or with «_n» from 2.</summary>
        public static string Free(string name, SteelBeamViewKind kind, Func<string, bool> taken)
        {
            var suggested = Suggest(name, kind);
            if (!taken(suggested)) return suggested;
            for (var index = 2; ; index++)
                if (suggested + "_" + index.ToString(CultureInfo.InvariantCulture) is var numbered && !taken(numbered)) return numbered;
        }

        public static string Suggest(string name, SteelBeamViewKind kind)
        {
            var head = Sanitize(Prefix + (string.IsNullOrWhiteSpace(name) ? "VIGA" : name.Trim()));
            return (head.Length > HeadLength ? head.Substring(0, HeadLength) : head) + kind switch
            {
                SteelBeamViewKind.Frontal => "_FRONTAL",
                SteelBeamViewKind.Planta => "_PLANTA",
                SteelBeamViewKind.LateralLeft => "_LATERAL_IZQ",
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
