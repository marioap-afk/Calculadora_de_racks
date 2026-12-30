using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;

namespace RackCad.Application.Persistence
{
    /// <summary>
    /// Changes one text inside the JSON of a design and nothing else: the rest stays character by character, so data of a newer version nested in the
    /// design — which a typed read and write loses, because <c>JsonExtensionData</c> is not recursive — is still there afterwards.
    ///
    /// <para>It knows no kind of rack and does not know what the text means. Who asks says where it is and reads it back with the store of the design:
    /// the name (I-81) and the identity (I-95) each keep their own rules. Pure.</para>
    /// </summary>
    internal static class RackDesignText
    {
        private static readonly JsonReaderOptions ReaderOptions = new JsonReaderOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };

        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

        /// <summary>
        /// The same design with that text in the member of each path, from its root; null when none of them has where to be. The parents have to be
        /// there; the member itself is added when it is missing. Throws when a member is said twice, since nobody can tell which one its store reads,
        /// or when it is not a text.
        /// </summary>
        public static string Replace(string designJson, IReadOnlyList<string[]> paths, string value)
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

        /// <summary>Whether the root of that design has the member, found as the stores read it, without looking at the case.</summary>
        public static bool HasMember(string designJson, string member)
        {
            var reader = new Utf8JsonReader(Utf8.GetBytes(designJson), ReaderOptions);
            if (!reader.Read() || reader.TokenType != JsonTokenType.StartObject) return false;
            while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
            {
                if (string.Equals(reader.GetString(), member, StringComparison.OrdinalIgnoreCase)) return true;
                reader.Read();
                reader.Skip();
            }

            return false;
        }

        private static List<(int Start, int End, byte[] Text)> EditsOf(byte[] json, IReadOnlyList<string[]> paths, byte[] text)
        {
            var edits = new List<(int Start, int End, byte[] Text)>();
            foreach (var path in paths)
            {
                var reader = new Utf8JsonReader(json, ReaderOptions);
                if (reader.Read() && reader.TokenType == JsonTokenType.StartObject) Collect(ref reader, path, 0, text, edits);
            }

            return edits.OrderBy(edit => edit.Start).ToList();
        }

        /// <summary>The texts under that path, from the start of an object to its end; members are found as the stores read them, without looking at the case.</summary>
        private static void Collect(ref Utf8JsonReader reader, string[] path, int depth, byte[] value, List<(int Start, int End, byte[] Text)> edits)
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
                    edits.Add(((int)reader.TokenStartIndex, (int)reader.BytesConsumed, value));
                    found = true;
                }
                else if (isMember && reader.TokenType == JsonTokenType.StartObject)
                {
                    Collect(ref reader, path, depth + 1, value, edits);
                }
                else
                {
                    reader.Skip();
                }
            }

            // A design without the member — a Selectivo nobody named keeps no name — gets it where it belongs.
            if (last && !found) edits.Add((afterBrace, afterBrace, Utf8.GetBytes("\"" + path[depth] + "\":").Concat(value).Concat(empty ? Array.Empty<byte>() : new[] { (byte)',' }).ToArray()));
        }
    }
}
