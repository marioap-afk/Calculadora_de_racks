using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.Shared;

namespace RackCad.Application.Renaming
{
    /// <summary>One text drawn directly in the definition of a view; <see cref="LockedLayer"/> is the layer it is in when nobody can write there.</summary>
    public sealed record RackRenameText(string Key, string Text, double Height, string LockedLayer);

    /// <summary>
    /// One block definition with RackCad data, as the drawing holds it. <see cref="Embed"/> is null when the data is there and this version cannot
    /// read it. <see cref="LockedLayer"/> is the locked layer of one of its references, or null. The references and the texts are looked at only for
    /// the racks that are renamed.
    /// </summary>
    public sealed record RackRenameDefinition(
        string Key, string BlockName, RackEmbedDocument Embed, int ReferenceCount, string LockedLayer, IReadOnlyList<RackRenameText> Texts);

    /// <summary>One reference the user picked, and the definition it draws now; null when it is not in the drawing any more.</summary>
    public sealed record RackRenameSelected(string ReferenceKey, string DefinitionKey);

    /// <summary>
    /// What a renaming needs of the drawing, read once and in one go (I-81 §1): which drawing it is, its own definitions with data in the order they
    /// were made, every block name, the variables, and the references picked. What belongs to an external reference is not here.
    /// </summary>
    public sealed record RackRenameSnapshot(
        string Drawing, IReadOnlyList<RackRenameDefinition> Definitions, IReadOnlyCollection<string> BlockNames, ProjectVariablesReadResult Variables,
        IReadOnlyList<RackRenameSelected> Selected);

    /// <summary>How the data of a definition is read to rename it: strictly, because what is not understood may be a view of any rack (I-81 §2.4).</summary>
    public static class RackRenameEnvelope
    {
        /// <summary>The envelope, or null when it is empty, it is not one, or it says one of its members twice: then nobody can tell which one counts.</summary>
        public static RackEmbedDocument Read(string payload)
        {
            if (string.IsNullOrWhiteSpace(payload)) return null;
            try
            {
                return RepeatsAMember(payload) ? null : new RackEmbedStore().Deserialize(payload);
            }
            catch (Exception ex) when (ex is JsonException || ex is NotSupportedException || ex is InvalidOperationException || ex is ArgumentException)
            {
                return null; // the stores say by throwing that they cannot read it; here it is an answer, and it stops the whole batch
            }
        }

        /// <summary>That envelope with another name, also in the copy of it that the design holds (I-81 §2.7). What the plan writes and what is tried before offering a rack.</summary>
        public static RackEmbedDocument Renamed(RackEmbedDocument source, string name)
            => RackEmbedComposer.Compose(source, source.Kind, source.Id, name, source.View, source.Section, RackDesignName.Write(source.Kind, source.Design, name));

        /// <summary>The kind of view it draws, to order by it. One that is not recognized counts as a front: its rack is refused anyway.</summary>
        public static DimensionViewKind ViewOf(RackEmbedDocument embed)
        {
            var view = RackViewCodec.Decode(embed.Kind, embed.View, embed.Section);
            return view.HasAddress ? view.Address.Kind : DimensionViewKind.Frontal;
        }

        private static bool RepeatsAMember(string payload)
        {
            var reader = new Utf8JsonReader(Encoding.UTF8.GetBytes(payload), new JsonReaderOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
            if (!reader.Read() || reader.TokenType != JsonTokenType.StartObject) return true;
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
            {
                if (!seen.Add(reader.GetString())) return true;
                reader.Read();
                reader.Skip();
            }

            return false;
        }
    }
}
