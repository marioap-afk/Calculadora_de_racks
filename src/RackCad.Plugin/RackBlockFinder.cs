using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.AutoCAD.DatabaseServices;
using RackCad.Application.Persistence;
using RackCad.Plugin.Systems.Shared;

namespace RackCad.Plugin
{
    /// <summary>
    /// Shared Plugin helper (I-09): locate block references/definitions in the drawing and scan rack envelopes.
    /// Extracted from the cross-command lookups that lived in the former <c>RackFrameCommands</c> partial (used by RACKLISTA's
    /// zoom, RACKLAYOUT's planta seed, RACKEDITAR/RACKLAYOUT's rack lookup and RACKLISTA/RACKBOMTOTAL's inventory),
    /// so definition/reference lookup lives in ONE place. The caller supplies (and owns) the transaction; returned
    /// live objects are used within that same transaction and no <c>DBObject</c> leaves it.
    /// </summary>
    internal static class RackBlockFinder
    {
        /// <summary>First model-space reference among the rack's view-blocks, frontal first (scan order otherwise).</summary>
        public static BlockReference FindFirstModelSpaceReference(Transaction transaction, Database database, List<(ObjectId BlockId, RackEmbedDocument Embed)> blocks)
        {
            var modelSpaceId = SymbolUtilityServices.GetBlockModelSpaceId(database);
            var ordered = blocks.OrderBy(block =>
                string.Equals(block.Embed.View, RackEmbedDocument.ViewFrontal, StringComparison.OrdinalIgnoreCase) ? 0 : 1);

            foreach (var block in ordered)
            {
                var record = (BlockTableRecord)transaction.GetObject(block.BlockId, OpenMode.ForRead);
                foreach (ObjectId referenceId in record.GetBlockReferenceIds(directOnly: true, forceValidity: false))
                {
                    var reference = (BlockReference)transaction.GetObject(referenceId, OpenMode.ForRead);
                    if (reference.OwnerId == modelSpaceId)
                    {
                        return reference;
                    }
                }
            }

            return null;
        }

        /// <summary>
        /// The ONE reusable BlockTable traversal for rack envelopes (I-09 F3): one pass over the block DEFINITIONS
        /// (never physical references as the entry point), skipping layouts, anonymous and xref-owned records, reading
        /// each embedded payload with <see cref="RackBlockData.Read"/> and deserializing it with
        /// <see cref="RackEmbedStore"/>. It preserves the block-table traversal order and returns plain snapshots — a
        /// definition <see cref="ObjectId"/>, its (possibly null) <see cref="RackEmbedDocument"/> and, only when
        /// <paramref name="includeReferenceCount"/> is set, the count of DIRECT references — so no BlockTableRecord or
        /// BlockReference escapes the caller's transaction.
        ///
        /// The consumer-specific policy stays with the consumer: which envelopes are valid (FindRackBlocks matches by
        /// GUID and tolerates a missing Kind; RACKLISTA/RACKBOMTOTAL require a non-blank Id and Kind), whether to keep
        /// every view or one representative, and how to aggregate copies. The reference count keeps
        /// <c>directOnly: true</c> and <c>forceValidity: false</c> (the expensive true variant is deliberately avoided
        /// on large drawings); definitions with no references still surface as snapshots with a zero count.
        /// </summary>
        public static List<RackEnvelopeScan> ScanEnvelopes(Transaction transaction, Database database, bool includeReferenceCount)
        {
            var results = new List<RackEnvelopeScan>();
            var store = new RackEmbedStore();

            var blockTable = (BlockTable)transaction.GetObject(database.BlockTableId, OpenMode.ForRead);
            foreach (ObjectId id in blockTable)
            {
                if (TryReadEnvelope(transaction, store, id, includeReferenceCount, out var envelope)) results.Add(envelope);
            }

            return results;
        }

        /// <summary>
        /// The definitions of this drawing that have an entry of RackCad, with its text as it is (empty when it is empty), in one pass over the same
        /// definitions as <see cref="ScanEnvelopes"/> and without those of an external reference. <paramref name="blockNames"/> receives the name of
        /// every block. For RACKRENOMBRAR (I-81 §2.4), which must tell the data it cannot read from the data that is not there.
        /// </summary>
        public static List<RackPayloadScan> ScanPayloads(Transaction transaction, Database database, ICollection<string> blockNames)
        {
            var results = new List<RackPayloadScan>();
            var blockTable = (BlockTable)transaction.GetObject(database.BlockTableId, OpenMode.ForRead);
            foreach (ObjectId id in blockTable)
            {
                var record = (BlockTableRecord)transaction.GetObject(id, OpenMode.ForRead);
                blockNames.Add(record.Name);
                if (record.IsLayout || record.IsAnonymous || record.IsFromExternalReference || record.IsDependent) continue;
                if (RackBlockData.TryReadEntry(transaction, id, out var payload, out var holdsOtherData)) results.Add(new RackPayloadScan(id, record.Name, payload, holdsOtherData));
            }

            return results;
        }

        /// <summary>
        /// The envelopes of some definitions, read from the drawing exactly as <see cref="ScanEnvelopes"/> reads every one; a definition that
        /// was erased is not in the drawing. For «Actualizar todo», which already knows where the views of each rack are
        /// (<see cref="RackUpdateAllScope.ViewsOf"/>).
        /// </summary>
        public static List<RackEnvelopeScan> ReadEnvelopes(Transaction transaction, IReadOnlyList<ObjectId> definitionIds, bool includeReferenceCount)
        {
            var results = new List<RackEnvelopeScan>();
            var store = new RackEmbedStore();
            foreach (var id in definitionIds)
            {
                if (!id.IsNull && !id.IsErased && TryReadEnvelope(transaction, store, id, includeReferenceCount, out var envelope)) results.Add(envelope);
            }

            return results;
        }

        private static bool TryReadEnvelope(Transaction transaction, RackEmbedStore store, ObjectId id, bool includeReferenceCount, out RackEnvelopeScan envelope)
        {
            envelope = default;
            var record = (BlockTableRecord)transaction.GetObject(id, OpenMode.ForRead);
            if (record.IsLayout || record.IsAnonymous || record.IsFromExternalReference)
            {
                return false;
            }

            var json = RackBlockData.Read(transaction, id);
            if (string.IsNullOrEmpty(json))
            {
                return false;
            }

            var embed = store.Deserialize(json);

            // The count comes from the RECORD and never from the payload (I-47 G8). It used to be gated on
            // the envelope deserializing, which meant a definition that IS placed but whose envelope this
            // build cannot interpret reported zero references — and read downstream as "not in the
            // drawing". Whether a definition is placed is a physical fact; whether its payload can be
            // understood is a separate one, and conflating them hid the case that matters most.
            var referenceCount = includeReferenceCount
                ? record.GetBlockReferenceIds(directOnly: true, forceValidity: false).Count
                : 0;
            envelope = new RackEnvelopeScan(id, embed, referenceCount, record.Name, record.IsDependent);
            return true;
        }
    }

    /// <summary>A definition of this drawing with an entry of RackCad, the text of it as it is, and whether it has something else besides.</summary>
    internal readonly record struct RackPayloadScan(ObjectId DefinitionId, string BlockName, string Payload, bool HoldsOtherData);

    /// <summary>
    /// A plain snapshot of one scanned rack block definition (I-09 F3): its definition id, the deserialized envelope
    /// (null when the payload did not deserialize) and — only when the scan requested it — the number of direct
    /// references to the definition. Value data only; nothing here is a live AutoCAD object.
    /// </summary>
    internal readonly struct RackEnvelopeScan
    {
        public RackEnvelopeScan(ObjectId definitionId, RackEmbedDocument embed, int directReferenceCount, string blockName = null, bool isDependent = false)
        {
            DefinitionId = definitionId;
            Embed = embed;
            DirectReferenceCount = directReferenceCount;
            BlockName = blockName;
            IsDependent = isDependent;
        }

        public ObjectId DefinitionId { get; }

        public RackEmbedDocument Embed { get; }

        public int DirectReferenceCount { get; }

        /// <summary>
        /// The block definition's name. It is the only human-readable handle on a definition whose envelope
        /// cannot be interpreted -- there is no RackId to name it by, and inventing one is forbidden (I-47 G13).
        /// </summary>
        public string BlockName { get; }

        /// <summary>The definition comes with an external reference: this drawing does not own its data (ADR-0039 §8).</summary>
        public bool IsDependent { get; }
    }
}
