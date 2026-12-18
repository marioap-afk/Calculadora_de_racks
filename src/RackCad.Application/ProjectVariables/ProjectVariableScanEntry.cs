using System.Collections.Generic;
using RackCad.Application.BomItems;
using RackCad.Application.Persistence;

namespace RackCad.Application.ProjectVariables
{
    /// <summary>
    /// One block definition as the drawing-wide sweep saw it, projected PURELY so every decision about it is
    /// testable without AutoCAD. Extracting this from a real drawing belongs to a later gate; what it MEANS
    /// is decided here.
    ///
    /// <para>
    /// The shape exists to keep three failures apart that a tolerant reader collapses into one. A definition
    /// whose outer envelope cannot be interpreted has NO <see cref="RackId"/> and NO <see cref="Kind"/> — and
    /// that is not the same as being a foreign rack, and not the same as being absent. It is a block this
    /// build cannot classify, and nothing downstream may pretend otherwise.
    /// </para>
    /// <para>
    /// <see cref="DefinitionId"/> is always present, because it is physical: it is what a diagnostic can name
    /// when the identity cannot be read. <b>A RackId is never invented.</b>
    /// </para>
    /// </summary>
    public sealed class ProjectVariableScanEntry
    {
        private ProjectVariableScanEntry(
            string definitionId,
            bool outerEnvelopeInterpretable,
            string rackId,
            string kind,
            bool authoredReadable,
            SelectivePalletDesignDocument authored,
            int directReferenceCount)
        {
            DefinitionId = definitionId;
            OuterEnvelopeInterpretable = outerEnvelopeInterpretable;
            RackId = rackId;
            Kind = kind;
            AuthoredReadable = authoredReadable;
            Authored = authored;
            DirectReferenceCount = directReferenceCount;
        }

        /// <summary>The physical identifier of the block definition. Always known, even when nothing else is.</summary>
        public string DefinitionId { get; }

        /// <summary>False when the envelope carried RackCad data this build could not interpret.</summary>
        public bool OuterEnvelopeInterpretable { get; }

        /// <summary>The rack this view belongs to. NULL when the envelope could not be interpreted.</summary>
        public string RackId { get; }

        /// <summary>The rack kind. NULL when the envelope could not be interpreted.</summary>
        public string Kind { get; }

        /// <summary>False when the inner selective design could not be deserialized.</summary>
        public bool AuthoredReadable { get; }

        /// <summary>The authored design. Null unless this is a selective view whose design was readable.</summary>
        public SelectivePalletDesignDocument Authored { get; }

        /// <summary>
        /// RackCad data is PRESENT but the envelope cannot be interpreted — invalid JSON, or a MAJOR from the
        /// future. Not absent, not foreign, not negative: unclassifiable.
        /// </summary>
        public static ProjectVariableScanEntry UnreadableEnvelope(string definitionId, int directReferenceCount = 0)
            => new ProjectVariableScanEntry(definitionId, false, null, null, false, null, directReferenceCount);

        /// <summary>A rack of another kind. ID22A considers only selective racks for bindings.</summary>
        public static ProjectVariableScanEntry Foreign(
            string definitionId,
            string rackId,
            string kind,
            int directReferenceCount = 0)
            => new ProjectVariableScanEntry(definitionId, true, rackId, kind, false, null, directReferenceCount);

        /// <summary>A selective view whose authored design was read.</summary>
        public static ProjectVariableScanEntry Selective(
            string definitionId,
            string rackId,
            SelectivePalletDesignDocument authored,
            int directReferenceCount = 0)
            => new ProjectVariableScanEntry(
                definitionId,
                true,
                rackId,
                RackEmbedDocument.KindSelective,
                authored != null,
                authored,
                directReferenceCount);

        /// <summary>
        /// A selective view whose envelope was read — so the rack IS known — but whose inner design was not.
        /// It is a sibling that exists and cannot be understood, which is never the same as one that is absent.
        /// </summary>
        public static ProjectVariableScanEntry SelectiveUnreadableDesign(
            string definitionId,
            string rackId,
            int directReferenceCount = 0)
            => new ProjectVariableScanEntry(
                definitionId,
                true,
                rackId,
                RackEmbedDocument.KindSelective,
                false,
                null,
                directReferenceCount);

        /// <summary>
        /// How many DIRECT references the drawing has to this definition -- i.e. whether it is PLACED.
        ///
        /// <para>It is counted from the block table record and NEVER from the payload, so a definition whose
        /// envelope cannot be interpreted still reports honestly that it is in the drawing. Tying the two
        /// together made an unreadable-but-placed definition look like one that was not there.</para>
        /// </summary>
        public int DirectReferenceCount { get; }

        /// <summary>
        /// True when the definition carried RackCad data at all. Every entry the sweep produces does: a block
        /// with no payload is discarded before it becomes an entry, so this is never a way of saying "some
        /// block of the drawing".
        /// </summary>
        public bool RackCadDataPresent => true;

        /// <summary>
        /// The custom properties the view carries and the name of its rack (I-74 Lote 19, ADR-0065), of every system: what a text variable is
        /// followed with (<see cref="RackPropertyLinks"/>). Null when the envelope carries none.
        /// </summary>
        internal System.Text.Json.JsonElement? CustomProperties { get; private set; }

        /// <summary>The name of the rack in the envelope of this view, whatever its system; null when the envelope carries none.</summary>
        public string RackName { get; private set; }

        /// <summary>This entry with what every envelope carries, whatever its system (<see cref="CustomProperties"/>).</summary>
        internal ProjectVariableScanEntry Carrying(RackEmbedDocument envelope)
        {
            CustomProperties = envelope?.CustomProperties;
            RackName = envelope?.Name;
            return this;
        }

        /// <summary>The envelope of a view of a rack whose links travel in its design, to compare it with its siblings (I-74 Lote 15); null for any other kind.</summary>
        internal RackEmbedDocument Envelope { get; private init; }

        /// <summary>That design when it has fields governed by variables; null when it has none, or when it could not be read.</summary>
        public LinkedRackDesign LinkedDesign { get; private init; }

        /// <summary>A rack that has links, or items of its BOM, and whose design this version cannot read: nothing can be affirmed about what it uses.</summary>
        public bool UnreadableLinks { get; private init; }

        private IReadOnlyList<BomItemDocument> _items;

        /// <summary>The calculated items of the BOM of the rack, of any system that has them (I-77, ADR-0063); null or empty when it has none.</summary>
        internal IReadOnlyList<BomItemDocument> BomItems => Authored?.BomItems ?? _items;

        /// <summary>A view of a rack whose links travel in its design (I-74 Lotes 15, 17 and 20, ADR-0064): a Dinámico, a Push Back, a Cantilever or a loose cama.</summary>
        internal static ProjectVariableScanEntry HoldingItsLinks(
            string definitionId, RackEmbedDocument envelope, LinkedRackDesign linked, bool unreadableLinks, int directReferenceCount,
            IReadOnlyList<BomItemDocument> items = null)
            => new ProjectVariableScanEntry(definitionId, true, envelope.Id, envelope.Kind, false, null, directReferenceCount)
            {
                Envelope = envelope,
                LinkedDesign = linked,
                UnreadableLinks = unreadableLinks,
                _items = items,
            };

        /// <summary>A Dinámico, a Push Back, a Cantilever or a loose cama, with links or without them: the links of those systems travel in their design.</summary>
        public bool HoldsItsLinks => OuterEnvelopeInterpretable && KeepsLinksInTheDesign(Kind);

        internal static bool KeepsLinksInTheDesign(string kind)
            => string.Equals(kind, RackEmbedDocument.KindDynamic, System.StringComparison.OrdinalIgnoreCase)
               || string.Equals(kind, RackEmbedDocument.KindPushBack, System.StringComparison.OrdinalIgnoreCase)
               || string.Equals(kind, RackEmbedDocument.KindCantilever, System.StringComparison.OrdinalIgnoreCase) // Lote 20
               || string.Equals(kind, RackEmbedDocument.KindCama, System.StringComparison.OrdinalIgnoreCase)
               || string.Equals(kind, RackEmbedDocument.KindCabecera, System.StringComparison.OrdinalIgnoreCase)
               || string.Equals(kind, RackEmbedDocument.KindPickTower, System.StringComparison.OrdinalIgnoreCase); // I-79 Lote 8

        /// <summary>How that system is called, for what is said of the rack.</summary>
        internal string SystemName
            => string.Equals(Kind, RackEmbedDocument.KindPushBack, System.StringComparison.OrdinalIgnoreCase) ? LinkedRackDesign.PushBackName
                : string.Equals(Kind, RackEmbedDocument.KindCantilever, System.StringComparison.OrdinalIgnoreCase) ? LinkedRackDesign.CantileverName
                : string.Equals(Kind, RackEmbedDocument.KindCama, System.StringComparison.OrdinalIgnoreCase) ? LinkedRackDesign.CamaName
                : string.Equals(Kind, RackEmbedDocument.KindCabecera, System.StringComparison.OrdinalIgnoreCase) ? LinkedRackDesign.CabeceraName
                : string.Equals(Kind, RackEmbedDocument.KindPickTower, System.StringComparison.OrdinalIgnoreCase) ? LinkedRackDesign.PickTowerName
                : LinkedRackDesign.DynamicName;

        /// <summary>True when this entry is a selective view, readable or not.</summary>
        public bool IsSelective
            => OuterEnvelopeInterpretable &&
               string.Equals(Kind, RackEmbedDocument.KindSelective, System.StringComparison.OrdinalIgnoreCase);
    }
}
