using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace RackCad.Domain.Systems.FlowBed
{
    /// <summary>
    /// Inputs for a single roller bed ("cama de rodamiento") in the lateral view: the bed type, the lane
    /// depth (rail length), the pallet depth (drives brake spacing) and the chosen roller. The assembly
    /// rule (rollers from the tope at the pitch, brakes every pallet depth) lives in the builder.
    /// </summary>
    public sealed class FlowBedConfiguration
    {
        public FlowBedType BedType { get; set; } = FlowBedType.Dynamic;

        /// <summary>Rail length = lane depth / fondo de cama (in).</summary>
        public double LaneDepth { get; set; }

        /// <summary>Pallet depth (in); a dynamic bed places a brake about every pallet depth + 1".</summary>
        public double PalletDepth { get; set; }

        /// <summary>Catalog id of the roller to use (its diameter drives the minimum pitch).</summary>
        public string RollerId { get; set; } = FlowBedDefaults.RollerId;

        /// <summary>Custom roller pitch (in); null/&lt;=0 = the minimum allowed by the roller diameter.</summary>
        public double? RollerPitchOverride { get; set; }

        /// <summary>A brake every N rollers (dynamic beds); null/&lt;=0 = a brake about every pallet depth + 1", as before.</summary>
        public int? BrakeEveryRollers { get; set; }

        /// <summary>
        /// The fields governed by a project variable (I-74 Lote 20, ADR-0064 §3), as the ones of a Dinámico: the identity of the property and the
        /// text of its link. Only a loose cama has them; its document writes them beside its fields (<c>FlowBedDocument</c>).
        /// </summary>
        [JsonIgnore]
        public IDictionary<string, string> ValueLinks { get; } = new Dictionary<string, string>(StringComparer.Ordinal);
    }
}
