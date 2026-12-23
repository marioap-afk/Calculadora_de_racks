using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace RackCad.Application.Persistence
{
    /// <summary>
    /// Uniform envelope embedded in a drawing's block definition for EVERY rack type, so one round-trip
    /// mechanism (embed on insert → select → reopen the right editor → redefine in place) serves them all.
    /// <see cref="Kind"/> says which editor/store to use; <see cref="Design"/> is that type's own serialized
    /// design (JSON). Reusable across selective, dynamic, cabecera, cama and push back.
    /// </summary>
    public sealed class RackEmbedDocument
    {
        public const string KindSelective = "selective";
        public const string KindDynamic = "dynamic";
        public const string KindCabecera = "cabecera";
        public const string KindCama = "cama";
        public const string KindPushBack = "pushback";

        /// <summary>
        /// A Cantilever LINE (I-37D). FROZEN from the first persistence: every block ever stamped carries this
        /// text, so changing it would orphan them.
        /// </summary>
        public const string KindCantilever = "cantilever";

        /// <summary>A picking TOWER (I-79 Lote 4, ADR-0073). FROZEN from the first persistence, as <see cref="KindCantilever"/>.</summary>
        public const string KindPickTower = "picktower";

        /// <summary>A modular MEZZANINE (I-78 Lote 5, ADR-0077). FROZEN from the first persistence, as <see cref="KindCantilever"/>.</summary>
        public const string KindMezzanine = "mezzanine";

        /// <summary>A loose steel BEAM (I-88, ADR-0085). FROZEN from the first persistence, as <see cref="KindCantilever"/>.</summary>
        public const string KindSteelBeam = "viga";

        /// <summary>A loose steel COLUMN (I-88, ADR-0086). FROZEN from the first persistence, as <see cref="KindCantilever"/>.</summary>
        public const string KindSteelColumn = "columna";

        /// <summary>A rigid FRAME (I-88, ADR-0087). FROZEN from the first persistence, as <see cref="KindCantilever"/>.</summary>
        public const string KindSteelFrame = "marco";

        /// <summary>The kinds this version knows, compared without case; a rack of another one is of a later version, and only that one writes it.</summary>
        internal static bool IsKnownKind(string kind)
            => new[] { KindSelective, KindDynamic, KindCabecera, KindCama, KindPushBack, KindCantilever, KindPickTower, KindMezzanine, KindSteelBeam, KindSteelColumn, KindSteelFrame }
                .Any(known => string.Equals(known, kind, StringComparison.OrdinalIgnoreCase));

        public const string ViewFrontal = "frontal";
        public const string ViewLateral = "lateral";
        public const string ViewPlanta = "planta";

        /// <summary>Envelope schema version this build writes. Additive fields keep older builds reading it (I-11).</summary>
        public const string CurrentSchemaVersion = "1.0";

        public string SchemaVersion { get; set; } = CurrentSchemaVersion;

        /// <summary>Which rack type this is — picks the editor/store on reopen.</summary>
        public string Kind { get; set; }

        /// <summary>Which VIEW this block draws (a rack can have several view-blocks sharing <see cref="Id"/>). Null/empty = frontal.</summary>
        public string View { get; set; }

        /// <summary>
        /// For a multi-block view (the lateral is one block per post/section), which section this block is.
        /// -1 = not a sectioned view (e.g. the single frontal block). Lets an edit redraw the right section in place.
        /// </summary>
        public int Section { get; set; } = -1;

        /// <summary>Stable identity (GUID) of the rack; kept across edits.</summary>
        public string Id { get; set; }

        /// <summary>Client-facing name ("Rack A").</summary>
        public string Name { get; set; }

        /// <summary>The type-specific serialized design (JSON produced by that type's store).</summary>
        public string Design { get; set; }

        /// <summary>
        /// I-54 (ADR-0039 §4): the rack's custom properties, carried as RAW JSON. The envelope never interprets it — only
        /// <see cref="CustomPropertiesStore"/> does — so no JSON shape of this member can make a syntactically valid envelope
        /// unreadable. Omitted when null, so an envelope without properties keeps the exact bytes older builds wrote; builds
        /// I-11..I-53 keep it verbatim as extension data. It does not bump <see cref="CurrentSchemaVersion"/>: the properties
        /// document versions itself. Build envelopes through <see cref="RackEmbedComposer"/>, which never leaves an
        /// <c>Undefined</c> or <c>Null</c> element here.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public JsonElement? CustomProperties { get; set; }

        /// <summary>
        /// Envelope JSON fields this build does not know about, preserved verbatim across a deserialize/serialize — so an
        /// edit or an independent-copy re-stamp keeps metadata a newer build wrote (I-11 D3). Null/empty for envelopes this
        /// build authored (no extra keys emitted).
        /// </summary>
        [JsonExtensionData]
        public Dictionary<string, JsonElement> ExtensionData { get; set; }
    }

    /// <summary>Serializes/deserializes the <see cref="RackEmbedDocument"/> envelope (compact JSON).</summary>
    public sealed class RackEmbedStore
    {
        private static readonly JsonSerializerOptions Options = new JsonSerializerOptions
        {
            WriteIndented = false,
            PropertyNameCaseInsensitive = true
        };

        public string Serialize(RackEmbedDocument document)
        {
            if (document == null)
            {
                throw new ArgumentNullException(nameof(document));
            }

            return JsonSerializer.Serialize(document, Options);
        }

        public RackEmbedDocument Deserialize(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return null;
            }

            RackEmbedDocument document;
            try
            {
                document = JsonSerializer.Deserialize<RackEmbedDocument>(json, Options);
            }
            catch (JsonException)
            {
                return null;
            }

            if (document == null)
            {
                return null;
            }

            // Tolerant schema gate: a block written by a newer MAJOR is skipped (null), NEVER thrown — a single
            // future/foreign block must not abort the drawing-wide envelope scan (RackBlockFinder). Legacy (no version)
            // and any same-major version stay readable; the forward-compatible additive fields are preserved as extension
            // data. The library stores use the throwing SchemaGuard instead, where a clear message is wanted.
            if (!SchemaVersionPolicy.IsReadable(document.SchemaVersion, RackEmbedDocument.CurrentSchemaVersion))
            {
                return null;
            }

            return document;
        }
    }
}
