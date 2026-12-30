using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using RackCad.Application.Persistence;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Mezzanine;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Application.Systems.SteelColumns;
using RackCad.Application.Systems.SteelFrames;

namespace RackCad.Application.Renaming
{
    /// <summary>
    /// The copy of the logical name that some designs keep inside (I-81 §2.7): the Selectivo in its root, the cabecera in its frame, the
    /// Cantiléver in its line, and the mezzanine, the beam, the column and the frame in their own part (I-78 Lote 5, I-88). Dinámico, Push Back and the cama keep none.
    ///
    /// <para>It changes the text of that name and nothing else: the rest of the JSON stays character by character, so data of a newer version nested
    /// in the design — which a typed read and write loses, because <c>JsonExtensionData</c> is not recursive — is still there afterwards.</para>
    /// </summary>
    public static class RackDesignName
    {
        private const string NameMember = "Name";

        private static readonly JsonReaderOptions ReaderOptions = new JsonReaderOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };

        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

        /// <summary>Whether a rack of that kind has decided where its name is; a kind that is not here cannot be renamed yet.</summary>
        public static bool Knows(string kind) => PathsOf(kind) != null;

        /// <summary>Whether the designs of that kind keep a copy of the name inside, also when this one lacks it.</summary>
        internal static bool KeepsACopy(string kind) => PathsOf(kind)?.Count > 0;

        /// <summary>The name the design keeps inside, or null when its kind keeps none or it has none. Throws what its store throws when it cannot be read.</summary>
        public static string Read(string kind, string designJson)
        {
            if (Is(kind, RackEmbedDocument.KindSelective)) return new SelectivePalletDesignStore().Deserialize(designJson).Name;
            if (Is(kind, RackEmbedDocument.KindCabecera)) return LooseCabecera.Read(designJson)?.Header?.Name;
            if (Is(kind, RackEmbedDocument.KindCantilever)) return new RackProjectStore().Deserialize(designJson)?.CantileverLineDesign?.Name;
            if (Is(kind, RackEmbedDocument.KindMezzanine)) return MezzanineDesign.Read(designJson).Mezzanine.Name;
            if (Is(kind, RackEmbedDocument.KindSteelBeam)) return SteelBeamDesign.Read(designJson).SteelBeam.Name;
            if (Is(kind, RackEmbedDocument.KindSteelColumn)) return SteelColumnDesign.Read(designJson).SteelColumn.Name;
            if (Is(kind, RackEmbedDocument.KindSteelFrame)) return SteelFrameDesign.Read(designJson).SteelFrame.Name;
            return null;
        }

        /// <summary>
        /// The same design with that name inside; the same text when its kind keeps none. Throws when it cannot be done without touching something
        /// else: there is nowhere to write it, or it is said twice and nobody can tell which one its store reads.
        /// </summary>
        public static string Write(string kind, string designJson, string name)
        {
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Un rack no se puede quedar sin nombre.", nameof(name));
            var paths = PathsOf(kind) ?? throw new InvalidOperationException("Esta versión no sabe dónde guarda su nombre un rack de tipo «" + kind + "».");
            if (paths.Count == 0) return designJson;

            var written = Replace(designJson, paths, name);
            if (written == null) throw new InvalidOperationException("El diseño no tiene el lugar donde guarda su nombre.");

            // Read back by its own store: what is going to be written has to be read as that name.
            if (!string.Equals(Read(kind, written)?.Trim(), name.Trim(), StringComparison.Ordinal))
                throw new InvalidOperationException("El nombre nuevo no se puede leer de vuelta en el diseño.");
            return written;
        }

        /// <summary>
        /// The same design with that text in the member of <paramref name="path"/>, and every other character as it was; null when there is nowhere to
        /// put it. Throws when the member is said twice or is not a text. For the identity a design keeps inside (I-95).
        /// </summary>
        internal static string WriteText(string designJson, string[] path, string value) => Replace(designJson, new[] { path }, value);

        private static string Replace(string designJson, IReadOnlyList<string[]> paths, string value)
        {
            var json = Utf8.GetBytes(designJson);
            var edits = EditsOf(json, paths, JsonSerializer.SerializeToUtf8Bytes(value));
            if (edits.Count == 0) return null;

            var result = new List<byte>(json.Length + 64);
            var from = 0;
            foreach (var (start, end, text) in edits)
            {
                result.AddRange(json.AsSpan(from, start - from).ToArray());
                result.AddRange(text);
                from = end;
            }

            result.AddRange(json.AsSpan(from).ToArray());
            return Utf8.GetString(result.ToArray());
        }

        /// <summary>Where the name of a design of that kind is, from its root; empty when it keeps none and null when the kind is not known.</summary>
        private static IReadOnlyList<string[]> PathsOf(string kind)
        {
            if (Is(kind, RackEmbedDocument.KindSelective)) return new[] { new[] { NameMember } };
            if (Is(kind, RackEmbedDocument.KindCantilever)) return new[] { new[] { "Cantilever", "Line", NameMember } };
            if (Is(kind, RackEmbedDocument.KindCabecera)) return CabeceraPaths;
            if (Is(kind, RackEmbedDocument.KindMezzanine)) return new[] { new[] { "Mezzanine", NameMember } };
            if (Is(kind, RackEmbedDocument.KindSteelBeam)) return new[] { new[] { "SteelBeam", NameMember } };
            if (Is(kind, RackEmbedDocument.KindSteelColumn)) return new[] { new[] { "SteelColumn", NameMember } };
            if (Is(kind, RackEmbedDocument.KindSteelFrame)) return new[] { new[] { "SteelFrame", NameMember } };
            return Is(kind, RackEmbedDocument.KindDynamic) || Is(kind, RackEmbedDocument.KindPushBack) || Is(kind, RackEmbedDocument.KindCama)
                ? Array.Empty<string[]>()
                : null;
        }

        // A cabecera is inside a project, in one of its two places; one from before the projects is the root itself, and says so by having no kind.
        private static readonly string[][] CabeceraPaths = { new[] { "Header", NameMember }, new[] { "StructuralHeader", NameMember } };
        private static readonly string[][] LooseCabeceraPaths = { new[] { NameMember } };

        private static List<(int Start, int End, byte[] Text)> EditsOf(byte[] json, IReadOnlyList<string[]> paths, byte[] name)
        {
            if (ReferenceEquals(paths, CabeceraPaths) && !HasMember(json, "kind")) paths = LooseCabeceraPaths;

            var edits = new List<(int Start, int End, byte[] Text)>();
            foreach (var path in paths)
            {
                var reader = new Utf8JsonReader(json, ReaderOptions);
                if (reader.Read() && reader.TokenType == JsonTokenType.StartObject) Collect(ref reader, path, 0, name, edits);
            }

            return edits.OrderBy(edit => edit.Start).ToList();
        }

        /// <summary>The names under that path, from the start of an object to its end; members are found as the stores read them, without looking at the case.</summary>
        private static void Collect(ref Utf8JsonReader reader, string[] path, int depth, byte[] name, List<(int Start, int End, byte[] Text)> edits)
        {
            var afterBrace = (int)reader.BytesConsumed;
            var last = depth == path.Length - 1;
            var empty = true;
            var found = false;
            var seen = false;
            while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
            {
                empty = false;
                var isMember = string.Equals(reader.GetString(), path[depth], StringComparison.OrdinalIgnoreCase);
                if (isMember && seen) throw new InvalidOperationException("El diseño dice «" + path[depth] + "» más de una vez.");
                seen |= isMember;
                reader.Read();
                if (isMember && last)
                {
                    if (reader.TokenType != JsonTokenType.String && reader.TokenType != JsonTokenType.Null) throw new InvalidOperationException("«" + path[depth] + "» del diseño no es un texto.");
                    edits.Add(((int)reader.TokenStartIndex, (int)reader.BytesConsumed, name));
                    found = true;
                }
                else if (isMember && reader.TokenType == JsonTokenType.StartObject)
                {
                    Collect(ref reader, path, depth + 1, name, edits);
                }
                else
                {
                    reader.Skip();
                }
            }

            // A design without its name — a Selectivo nobody named keeps none — gets it where it belongs.
            if (last && !found) edits.Add((afterBrace, afterBrace, Utf8.GetBytes("\"" + path[depth] + "\":").Concat(name).Concat(empty ? Array.Empty<byte>() : new[] { (byte)',' }).ToArray()));
        }

        private static bool HasMember(byte[] json, string member)
        {
            var reader = new Utf8JsonReader(json, ReaderOptions);
            if (!reader.Read() || reader.TokenType != JsonTokenType.StartObject) return false;
            while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
            {
                if (string.Equals(reader.GetString(), member, StringComparison.OrdinalIgnoreCase)) return true;
                reader.Read();
                reader.Skip();
            }

            return false;
        }

        private static bool Is(string kind, string expected) => string.Equals(kind, expected, StringComparison.OrdinalIgnoreCase);
    }
}
