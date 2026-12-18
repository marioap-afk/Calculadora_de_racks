using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using RackCad.Domain.Systems.FlowBed;

namespace RackCad.Application.Persistence
{
    /// <summary>
    /// Versioned persistence document for a <see cref="FlowBedConfiguration"/> (roller flow bed / cama), used both in
    /// the library wrapper (<see cref="RackProjectDocument.FlowBed"/>) and embedded in the drawing via
    /// <see cref="FlowBedConfigurationStore"/>. It stays a FLAT object with the SAME field names and casing the domain
    /// POCO produced before (no wrapping node), so older builds keep reading it and just ignore the additive
    /// <see cref="SchemaVersion"/> and any extension data (initiative I-11, D1/D3). A legacy flat JSON with no
    /// <c>SchemaVersion</c> loads via the fallback; unknown fields survive a load/save through <see cref="ExtensionData"/>.
    /// </summary>
    public sealed class FlowBedDocument
    {
        /// <summary>Schema version this build writes; a file with a higher MAJOR is rejected (see <see cref="SchemaGuard"/>).</summary>
        public const string CurrentSchemaVersion = "1.0";

        /// <summary>
        /// The line of a cama with a field governed by a variable (I-74 Lote 20, ADR-0064 §3). A build of before does not know the links, and would
        /// keep the numbers and write over them: on this line it refuses the bed, as <see cref="LinkedSystemSchema"/> does with the wrapper of the
        /// other systems. A bed without links stays on <see cref="CurrentSchemaVersion"/>, byte for byte as before.
        /// </summary>
        public const string LinkedSchemaVersion = "2.0";

        public string SchemaVersion { get; set; } = CurrentSchemaVersion;

        /// <summary>The version a bed read as <paramref name="storedVersion"/> is written with: the line is entered by the first link and never left.</summary>
        public static string ResolveWriteVersion(string storedVersion, bool carriesLinks)
            => SchemaVersionPolicy.ResolveWriteVersion(
                storedVersion, carriesLinks || SchemaVersionPolicy.MajorOf(storedVersion) == SchemaVersionPolicy.MajorOf(LinkedSchemaVersion) ? LinkedSchemaVersion : CurrentSchemaVersion);

        // The known fields mirror FlowBedConfiguration verbatim (names, casing and defaults) so the on-disk shape is
        // unchanged apart from the additive SchemaVersion.
        public FlowBedType BedType { get; set; } = FlowBedType.Dynamic;
        public double LaneDepth { get; set; }
        public double PalletDepth { get; set; }
        public string RollerId { get; set; } = FlowBedDefaults.RollerId;
        public double? RollerPitchOverride { get; set; }

        /// <summary>
        /// T5 cm (I-64, quinta tanda; question 3 of the prototype «camas», accepted): «Freno cada N rodillos» of a bed of its own, a field
        /// the builder already reads (<see cref="FlowBedConfiguration.BrakeEveryRollers"/>, step 3 of Dinámico) and this document did not
        /// keep. A declared change of calculation: it is written ONLY when it has a value, so a bed without it is written byte for byte as
        /// before, and an older build keeps it as an unknown field (<see cref="ExtensionData"/>) without using it.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? BrakeEveryRollers { get; set; }

        /// <summary>The fields governed by a project variable (I-74 Lote 20, ADR-0064 §3), by the token of their property; null, and then not written, when there are none.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public Dictionary<string, SelectivePropertyValueDocument> PropertyValues { get; set; }

        /// <summary>
        /// Only in a design of the LIBRARY (ADR-0057): the formula of each of its links as it is typed, by the token of its field, as
        /// <see cref="DynamicRackSystemDocument.TemplateFormulas"/>.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public Dictionary<string, string> TemplateFormulas { get; set; }

        /// <summary>JSON fields this build does not know about, preserved verbatim across a load/save (I-11, D3).</summary>
        [JsonExtensionData]
        public Dictionary<string, JsonElement> ExtensionData { get; set; }

        /// <summary>True when the bed has a field governed by a variable. A method, not a property: a property would be serialized.</summary>
        public bool CarriesLinks() => PropertyValues != null && PropertyValues.Count > 0;

        public static FlowBedDocument FromDomain(FlowBedConfiguration config)
        {
            if (config == null)
            {
                return null;
            }

            var links = ValueLinksJson.ToDocument(config.ValueLinks);
            return new FlowBedDocument
            {
                SchemaVersion = ResolveWriteVersion(null, links != null),
                PropertyValues = links,
                BedType = config.BedType,
                LaneDepth = config.LaneDepth,
                PalletDepth = config.PalletDepth,
                RollerId = config.RollerId,
                RollerPitchOverride = config.RollerPitchOverride,
                BrakeEveryRollers = config.BrakeEveryRollers // T5 cm (question 3)
            };
        }

        public FlowBedConfiguration ToDomain()
        {
            var bed = new FlowBedConfiguration
            {
                BedType = BedType,
                LaneDepth = LaneDepth,
                PalletDepth = PalletDepth,
                RollerId = RollerId,
                RollerPitchOverride = RollerPitchOverride,
                BrakeEveryRollers = BrakeEveryRollers // T5 cm (question 3)
            };
            ValueLinksJson.Put(bed.ValueLinks, PropertyValues);
            return bed;
        }
    }
}
