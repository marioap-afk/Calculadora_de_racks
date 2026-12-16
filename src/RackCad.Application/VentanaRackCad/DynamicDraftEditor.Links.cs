using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.RackFrames;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>What the draft of a Dinámico answers about its fields governed by variables (I-74 Lotes 15 and 16, ADR-0064).</summary>
    public sealed partial class DynamicDraftEditor
    {
        private protected override RackCatalog LinkCatalog => Catalog;

        private protected override bool TryGetLinked(PropertyId element, out DraftLinkedProperty row)
        {
            row = DynamicLinkedProperties.TryGet(element, out var found) ? found : null;
            return row != null;
        }

        private protected override bool Has(DraftLinkedProperty row)
            => DynamicLinkedProperties.HasPlace(row.Place, Matrix.Count, front => Matrix.Fronts[front].LoadLevels)
               && (((DynamicLinkedProperty)row).Safety is not { } safety || safety.Of(SafetySelections, Catalog) != null);

        // By hand, the pitch of its roller is no pitch of its own: its field always kept it as nothing, so the bed stays as before.
        private protected override double LinkedByHand(DraftLinkedProperty row, double value)
            => SelectivePlace.BaseOf(row.PropertyId) == DynamicLinkedProperties.RollerPitch && row.Place is { } at
               && Math.Abs(value - DynamicBedRules.MinimumPitch(Matrix.Fronts[at.A].RollerId, Catalog)) < 1e-9 ? row.AutomaticValue : value;

        private protected override LinkedDraftEditor LinkProbe(IReadOnlyDictionary<PropertyId, string> names)
        {
            if (Design == null) return null;
            var probe = new DynamicDraftEditor(Catalog);
            probe.LoadFrom(Design, Name, names);
            return probe;
        }

        internal override bool ComposeLinks(out string error)
        {
            var composed = Recompose();
            error = composed ? null : LastError;
            return composed;
        }

        internal override LinkedRackDesign ComposedDesign => LinkedRackDesign.Of(Design);

        internal override string ComposedReport => LastRebuildReport;

        internal override string ComposedBlock => OutputBlockReason;

        private protected override string StructuralLinkRefusal()
            => SelectiveFormedOnlyBinding.Refusal(HeaderConstruction, IsLinked(DynamicLinkedProperties.PostPeralte), IsLinked(DynamicLinkedProperties.Post));

        // ------------------------------------------------------------------ how the counts of the structure are put

        /// <summary>
        /// The type of cabecera of a variable (I-74 Lote 18): the rack takes the post a new one of that type has, with its peralte. With the type it
        /// has nothing changes, so a post chosen by hand stays.
        /// </summary>
        internal void PutHeaderType(double value)
        {
            if (HeaderTypes.Of(value) is not { } type || type == HeaderConstruction || RackHeaderPosts.Default(Catalog, type) is not { } post) return;
            HeaderConstruction = type;
            PostCatalogId = post.Id.Trim();
            PostPeralte = type == FrameConstruction.StructuralBolted ? post.Width : DefaultPostPeralte(Catalog, PostCatalogId);
        }

        /// <summary>The fronts of the rack become <paramref name="count"/>: the new ones copy the last one, and the rest leave from the end.</summary>
        internal void PutFrontCount(int count)
        {
            Matrix.SetFrontCount(count, Matrix.Count - 1);
            Matrix.NormalizeSelection();
        }

        /// <summary>The levels of a front become <paramref name="count"/>: the new ones copy the last one the front has.</summary>
        internal void PutLevels(int front, int count)
        {
            var row = Matrix.Fronts[front];
            row.EnsureCellCount(row.LoadLevels);
            if (count > row.LoadLevels) row.Cells.RemoveRange(row.LoadLevels, row.Cells.Count - row.LoadLevels); // not one it had before
            row.LoadLevels = count;
            row.EnsureCellCount(count);
            Matrix.NormalizeSelection();
        }
    }
}
