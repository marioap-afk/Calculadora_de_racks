using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using RackCad.Application.BomItems;
using RackCad.Domain.Systems.Shared;

namespace RackCad.Application.Persistence
{
    /// <summary>
    /// Top-level project wrapper (schema 2.0). A <c>Kind</c> discriminator selects the payload:
    /// a bare header for a selective project, or a dynamic system. Files without a <c>kind</c>
    /// (schema 1.0 bare headers) are still loadable and treated as selective.
    /// </summary>
    public sealed class RackProjectDocument
    {
        /// <summary>Schema version this build writes; a file with a higher MAJOR is rejected (see <see cref="SchemaGuard"/>).</summary>
        public const string CurrentSchemaVersion = "2.0";

        /// <summary>
        /// The line a wrapper moves to when its Dinámico or its Push Back carries structural bolted cabeceras
        /// (ADR-0054). Reading and writing stop sharing a constant here, as they already do in the Selectivo: a build that
        /// only knows <see cref="CurrentSchemaVersion"/> refuses the wrapper instead of reading those cabeceras as formed.
        /// </summary>
        public const string StructuralSchemaVersion = StructuralSystemSchema.Version;

        /// <summary>
        /// The line a wrapper moves to when its Dinámico has a field governed by a variable (ADR-0064), and the highest one this build READS.
        /// </summary>
        public const string LinkedSchemaVersion = LinkedSystemSchema.Version;

        public string SchemaVersion { get; set; } = CurrentSchemaVersion;
        public RackSystemKind Kind { get; set; } = RackSystemKind.Selective;
        public RackFrameProjectDocument Header { get; set; }

        /// <summary>
        /// A LOOSE structural bolted cabecera (ADR-0053, decision 4); <see cref="Header"/> is then absent. It has its
        /// own slot so a build without I-72 finds no <c>Header</c> and refuses the project as unusable, instead of
        /// drawing, editing or duplicating it with the rules of the formed cabecera. The wrapper major does NOT move.
        /// Never written when null: a stray member would change the bytes of every other project.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public RackFrameProjectDocument StructuralHeader { get; set; }
        public DynamicRackSystemDocument DynamicSystem { get; set; }

        /// <summary>Selective pallet-rack design (schema-versioned DTO); set when Kind is SelectiveRack.</summary>
        public SelectivePalletDesignDocument SelectiveRack { get; set; }

        /// <summary>Flow bed (cama) design (schema-versioned, flat DTO); set when Kind is Cama.</summary>
        public FlowBedDocument FlowBed { get; set; }

        /// <summary>Larguero component (schema-versioned, flat DTO); set when Kind is Larguero.</summary>
        public LargueroDocument Larguero { get; set; }

        /// <summary>Push Back design (schema-versioned, flat DTO with its own ExtensionData); set when Kind is PushBack.
        /// Additive/optional — it does NOT bump the wrapper major (I-11).</summary>
        public PushBackDesignDocument PushBack { get; set; }

        /// <summary>
        /// Cantilever LINE design (schema-versioned, flat DTO with its own ExtensionData); set when Kind is
        /// Cantilever. Additive/optional — it does NOT bump the wrapper major (I-11).
        ///
        /// The slot is the LINE, not a station: a station is not independently editable, insertable or
        /// duplicable, so registering one as a top-level payload would create an aggregate nothing owns
        /// (ADR-0028, D2).
        /// </summary>
        public CantileverLineDocument Cantilever { get; set; }

        /// <summary>
        /// A picking TOWER (I-79 Lote 4, ADR-0073): the tower (schema-versioned, flat DTO with its own ExtensionData); set when Kind is
        /// PickTower. Never written when null: the files of every other kind keep their bytes. Additive — it does NOT bump the wrapper major.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public PickTowerDocument PickTower { get; set; }

        /// <summary>
        /// A modular MEZZANINE (I-78 Lote 5, ADR-0077): schema-versioned, with its own ExtensionData; set when Kind is Mezzanine. Never written when null:
        /// the files of every other kind keep their bytes. Additive — it does NOT bump the wrapper major.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public MezzanineDocument Mezzanine { get; set; }

        /// <summary>
        /// A loose steel BEAM (I-88, ADR-0085): schema-versioned, with its own ExtensionData; set when Kind is SteelBeam. Never written when null, as the mezzanine.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public SteelBeamDocument SteelBeam { get; set; }

        /// <summary>
        /// A loose steel COLUMN (I-88, ADR-0086): schema-versioned, with its own ExtensionData; set when Kind is SteelColumn. Never written when null, as the beam.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public SteelColumnDocument SteelColumn { get; set; }

        /// <summary>
        /// A rigid FRAME (I-88, ADR-0087): schema-versioned, with its own ExtensionData; set when Kind is SteelFrame. Never written when null, as the beam.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public SteelFrameDocument SteelFrame { get; set; }

        /// <summary>
        /// The calculated items of the BOM of a Dinámico, a Push Back or a Cantilever (I-77-L02, ADR-0063), outside the design that is drawn; a
        /// Selectivo has them in its own document. In a drawing each one has its formula with the identities of its variables; in a file of the
        /// library, with their names (ADR-0057). No schema moves for them, and a rack without items writes no such member.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<BomItemDocument> BomItems { get; set; }

        /// <summary>
        /// Wrapper-level JSON fields this build does not know about, preserved verbatim across a load/save (I-11, D3).
        /// Only UNKNOWN keys land here; every known payload slot above is a typed property, so preserving this dictionary
        /// never resurrects an inactive known payload. Null/empty for freshly written projects (no extra keys emitted).
        /// </summary>
        [JsonExtensionData]
        public Dictionary<string, JsonElement> ExtensionData { get; set; }
    }
}
