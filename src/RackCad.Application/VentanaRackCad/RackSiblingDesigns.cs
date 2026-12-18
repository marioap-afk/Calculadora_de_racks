using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.PickTower;
using RackCad.Application.Systems.Shared;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>One view of a rack as the drawing holds it: the identity of its block definition (unique in the drawing) and its envelope.</summary>
    public sealed record RackSiblingView(string SourceIdentity, RackEmbedDocument Envelope);

    /// <summary>What the views of one rack say about its design.</summary>
    public enum RackSiblingDesignsOutcome
    {
        /// <summary>Every view carries the same authored design, or the rack has only one view.</summary>
        Same = 1,

        /// <summary>The comparator read every view and the designs differ.</summary>
        Divergent = 2,

        /// <summary>The comparator could not read every view, so it is not demonstrated that they carry the same design.</summary>
        Unverifiable = 3,
    }

    /// <summary>The verdict on the views of one rack: <see cref="Reason"/> is what the window says when they do not coincide (null when they do).</summary>
    public sealed record RackSiblingDesignsVerdict(RackSiblingDesignsOutcome Outcome, string Reason, string Diagnostic)
    {
        public bool Coincide => Outcome == RackSiblingDesignsOutcome.Same;
    }

    /// <summary>
    /// Whether the sibling views of a rack carry the same design (I-64 A-14, line D; M-02 of the review of Selectivo). The door of the
    /// RackCad window reads the design of one view and writes the draft in all of them, so it may only do so when they coincide: otherwise
    /// it would open any of them and «Actualizar» would write it everywhere. The rule is generic and pure: it hands the envelopes to the
    /// authored comparator that already decides AUTHORED_DIVERGENT for that kind (<see cref="RackAuthoredComparatorPorts"/>; the same one
    /// the insertion of views uses) and invents no equality of its own, so what that comparator ignores (the view and section of each
    /// block, its custom properties, the documented legacy defaults) it ignores too, and what it compares (for the four AUTH-13 kinds, the
    /// name as well) counts. A kind without a demonstrated comparator, or a view it cannot read, is not equality (fail closed). One view has
    /// nothing to disagree with, so it coincides without being read here: the door reads it as it always did.
    /// </summary>
    public static class RackSiblingDesigns
    {
        /// <summary>The views were read and differ. RACKEDITAR opens the view that was picked, and its «Actualizar» redraws every view with it.</summary>
        public const string DivergentText =
            "Las vistas de este rack no tienen el mismo diseño: ábrelo con RACKEDITAR desde la vista que quieras conservar; «Actualizar» las iguala.";

        /// <summary>Some view could not be read by the comparator: it is not known whether they coincide.</summary>
        public const string UnverifiableText =
            "No se pudo comprobar que las vistas de este rack tengan el mismo diseño: ábrelo con RACKEDITAR desde la vista que quieras conservar.";

        /// <summary>I-79 Lote 8: a tower does not open while its views differ (<see cref="PickTowerEditRules.DivergentText"/>), so RACKEDITAR is no way out.</summary>
        public const string DivergentTowerText = "Las vistas de esta torre no guardan los mismos datos: borra las que sobren.";

        /// <summary>I-79 Lote 8: the same for a view of a tower that is not read.</summary>
        public const string UnverifiableTowerText = "No se pudo comprobar que las vistas de esta torre guarden los mismos datos: borra la que no se pueda leer.";

        // The caller hands every view it found by the identity of the rack, the same set it reads from and writes to.
        private const string CompletenessEvidence = "RackSiblingDesigns: every view the caller found by the identity of the rack";

        /// <summary>
        /// Compares the designs of <paramref name="views"/>, every view the caller found for <paramref name="rackId"/>. The identity is
        /// matched as the caller finds the views (FindRackBlocks), without case: a view whose envelope holds the identity in other case is
        /// the same rack (I-02 of the review of the fix). The caller hands the views it reads and writes, which leave out the definitions
        /// an xref brings, as the membership of production does (ReadOnly, outside MutableMembers; I-01 of that review). The kind is the
        /// one the envelopes declare; views of different kinds never coincide. It never throws.
        /// </summary>
        public static RackSiblingDesignsVerdict Compare(string rackId, IReadOnlyList<RackSiblingView> views)
        {
            if (views == null || views.Count <= 1)
                return new RackSiblingDesignsVerdict(RackSiblingDesignsOutcome.Same, null, null);

            RackAuthoredComparisonOutcome outcome;
            string diagnostic;
            try
            {
                (outcome, diagnostic) = Run(rackId, views);
            }
            catch (Exception ex)
            {
                (outcome, diagnostic) = (RackAuthoredComparisonOutcome.Unreadable, ex.Message);
            }

            var isTower = Is(KindOf(views), RackEmbedDocument.KindPickTower);
            switch (outcome)
            {
                case RackAuthoredComparisonOutcome.Single:
                    return new RackSiblingDesignsVerdict(RackSiblingDesignsOutcome.Same, null, diagnostic);
                case RackAuthoredComparisonOutcome.Divergent:
                    return new RackSiblingDesignsVerdict(RackSiblingDesignsOutcome.Divergent, isTower ? DivergentTowerText : DivergentText, diagnostic);
                default:
                    return new RackSiblingDesignsVerdict(RackSiblingDesignsOutcome.Unverifiable, isTower ? UnverifiableTowerText : UnverifiableText, diagnostic);
            }
        }

        private static string KindOf(IReadOnlyList<RackSiblingView> views)
            => views.Select(view => view?.Envelope?.Kind).FirstOrDefault(k => !string.IsNullOrWhiteSpace(k));

        private static (RackAuthoredComparisonOutcome, string) Run(string rackId, IReadOnlyList<RackSiblingView> views)
        {
            var kind = KindOf(views);

            if (Is(kind, RackEmbedDocument.KindSelective))
            {
                // A view of another kind projects as foreign, which the Selective authority never takes as readable.
                var entries = views.Select(view => ProjectVariableScanProjection.Project(view?.SourceIdentity, view?.Envelope, 0)).ToList();
                return From(RackAuthoredComparatorPorts.Selective().Compare(new SelectiveAuthoredComparisonInput(rackId, entries)));
            }

            var input = Input(rackId, views);
            if (Is(kind, RackEmbedDocument.KindDynamic)) return From(RackAuthoredComparatorPorts.Dynamic().Compare(input));
            if (Is(kind, RackEmbedDocument.KindPushBack)) return From(RackAuthoredComparatorPorts.PushBack().Compare(input));
            if (Is(kind, RackEmbedDocument.KindCantilever)) return From(RackAuthoredComparatorPorts.Cantilever().Compare(input));
            if (Is(kind, RackEmbedDocument.KindCabecera)) return From(RackAuthoredComparatorPorts.Cabecera().Compare(input));
            if (Is(kind, RackEmbedDocument.KindCama)) return From(RackAuthoredComparatorPorts.Cama<RackAuthoredInput, object>().Compare(input));
            if (Is(kind, RackEmbedDocument.KindPickTower)) return Towers(rackId, views);
            return (RackAuthoredComparisonOutcome.Unreadable, "No authored comparator is demonstrated for kind '" + (kind ?? "<none>") + "'.");
        }

        // The views of a picking tower are written together, with the same design word by word (PickTowerDesign), so that is what is compared.
        private static (RackAuthoredComparisonOutcome, string) Towers(string rackId, IReadOnlyList<RackSiblingView> views)
        {
            foreach (var view in views)
            {
                if (view?.Envelope == null || !Is(view.Envelope.Kind, RackEmbedDocument.KindPickTower) || !Is(view.Envelope.Id, rackId))
                    return (RackAuthoredComparisonOutcome.Unreadable, "A view is not of this tower.");
                PickTowerDesign.Read(view.Envelope.Design); // it throws, and says why, when the view does not hold a tower
            }

            return views.All(view => string.Equals(view.Envelope.Design, views[0].Envelope.Design, StringComparison.Ordinal)
                    && string.Equals(view.Envelope.Name, views[0].Envelope.Name, StringComparison.Ordinal))
                ? (RackAuthoredComparisonOutcome.Single, null)
                : (RackAuthoredComparisonOutcome.Divergent, "The views of the tower carry different designs.");
        }

        // The original evidence of each view, as the projection of views builds it (the envelope as the drawing holds it, and its design).
        private static RackAuthoredInput Input(string rackId, IReadOnlyList<RackSiblingView> views)
        {
            var store = new RackEmbedStore();
            var siblings = views
                .Select(view => view?.Envelope == null
                    ? new RackAuthoredSibling(view?.SourceIdentity, string.Empty, null, null)
                    : Sibling(store, view.SourceIdentity, AsTheRack(store, view.Envelope, rackId)))
                .ToList();
            return new RackAuthoredInput(rackId, siblings, true, CompletenessEvidence);
        }

        private static RackAuthoredSibling Sibling(RackEmbedStore store, string identity, RackEmbedDocument envelope)
            => new RackAuthoredSibling(identity, envelope.Kind ?? string.Empty, store.Serialize(envelope), envelope.Design);

        // I-02 of the review of the fix: the caller finds the views of the rack as FindRackBlocks does, matching the identity without case
        // (the list of the window groups them the same way), while the AUTH-13 comparator reads the identity of each envelope with case.
        // A view whose identity is the rack's in other case is shown to the comparator with the identity asked for, in a copy (the
        // envelope of the drawing is not changed), so only the design and the name decide. An identity of another rack stays as it is,
        // and the comparator does not take it as this rack.
        private static RackEmbedDocument AsTheRack(RackEmbedStore store, RackEmbedDocument envelope, string rackId)
        {
            if (string.Equals(envelope.Id, rackId, StringComparison.Ordinal)
                || !string.Equals(envelope.Id, rackId, StringComparison.OrdinalIgnoreCase))
                return envelope;

            var copy = store.Deserialize(store.Serialize(envelope));
            copy.Id = rackId;
            return copy;
        }

        private static (RackAuthoredComparisonOutcome, string) From<TAuthored>(RackAuthoredComparisonResult<TAuthored> result)
            => result == null ? (RackAuthoredComparisonOutcome.Unreadable, "The comparator gave no result.") : (result.Outcome, result.Diagnostic);

        private static bool Is(string kind, string expected) => string.Equals(kind, expected, StringComparison.OrdinalIgnoreCase);
    }
}
