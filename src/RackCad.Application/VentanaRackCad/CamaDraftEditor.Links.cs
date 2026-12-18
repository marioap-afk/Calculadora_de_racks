using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.ProjectVariables;
using RackCad.Domain.Systems.FlowBed;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>
    /// What the draft of a loose cama answers about its fields governed by variables (I-74 Lote 20, ADR-0064). A cama read with a value its window
    /// does not accept is a valid draft, marked (question 4 of the prototype), so a change of another field does not ask that it be corrected; a
    /// write of the drawing does, also the one of a change of variables.
    /// </summary>
    public sealed partial class CamaDraftEditor
    {
        /// <summary>The bed itself: the rows of its catalogue write in it.</summary>
        internal FlowBedConfiguration Bed => _bed;

        /// <summary>What the last change made through a linkable field left to say (the pallet a Pushback takes when it becomes Dinámica); null for nothing.</summary>
        public string Notice { get; private set; }

        private protected override RackCatalog LinkCatalog => Catalog;

        private protected override bool TryGetLinked(PropertyId element, out DraftLinkedProperty row)
        {
            row = CamaLinkedProperties.TryGet(element, out var found) ? found : null;
            return row != null;
        }

        private protected override bool Has(DraftLinkedProperty row) => true; // a Pushback keeps the pallet and the brakes, which do not apply to it

        private protected override LinkedDraftEditor LinkProbe(IReadOnlyDictionary<PropertyId, string> names)
            => new CamaDraftEditor(Catalog, _bed, Name, names: names) { _palletBeforeFill = _palletBeforeFill };

        private protected override string StructuralLinkRefusal() => null;

        internal override bool ComposeLinks(out string error)
        {
            error = LinkRefusal();
            if (error != null) return false;
            _bed.ValueLinks.Clear();
            WriteLinks(LinkedRackDesign.Of(_bed));
            return true;
        }

        internal override LinkedRackDesign ComposedDesign => LinkedRackDesign.Of(Snapshot());

        internal override string ComposedReport => Notice;

        internal override string ComposedBlock => Problems().Values.FirstOrDefault();

        /// <summary>Runs a change of the bed; null, or why it was not done and the draft stays as it was.</summary>
        public string Change(Action change)
        {
            if (change == null) throw new ArgumentNullException(nameof(change));
            var (before, filled, links) = (Snapshot(), _palletBeforeFill, SnapshotLinks());
            Notice = null;
            change();
            if (ComposeLinks(out var error)) return null;
            _bed = before;
            _palletBeforeFill = filled;
            RestoreLinks(links);
            Notice = null;
            return error;
        }

        // ------------------------------------------------------------------ how a value is put

        /// <summary>Changes the type, and <see cref="Notice"/> says what the cama took with it (question 8 of the prototype).</summary>
        public void PutBedType(FlowBedType type)
        {
            SetBedType(type, out var note);
            Notice = note ?? Notice;
        }

        // The id as the catalog writes it; the text of the option when the catalog does not have it, and then the row says so.
        internal void PutRoller(string text) => _bed.RollerId = CamaDraftRules.RollerOf(text, Catalog)?.Id ?? text;

        internal void PutPalletDepth(double value)
        {
            _bed.PalletDepth = value;
            _palletBeforeFill = null; // it is of the user, as by hand
        }
    }
}
