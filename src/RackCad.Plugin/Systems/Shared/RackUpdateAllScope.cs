using System;
using System.Collections.Generic;
using Autodesk.AutoCAD.DatabaseServices;

namespace RackCad.Plugin.Systems.Shared
{
    /// <summary>
    /// T6 at (I-64, sexta tanda; corrections of the review of c4985a2e, I-2): the state of «Actualizar todo» (RACKACTUALIZARTODO) while its
    /// ONE outer transaction is open. Two shared helpers of the redraw consult it, and only while it is active; outside the command nothing
    /// changes:
    /// <list type="bullet">
    /// <item><c>BlockLibraryImporter.EnsureForPlan</c> imports nothing inside the transaction (the importer must run «OUTSIDE the drawing
    /// transaction»): it records what the drawing lacks and the library has (<see cref="PendingImports"/>, imported after a rollback,
    /// OUTSIDE, before the set is written again) and what neither has (<see cref="DraftMissing"/>, a notice of the draft).</item>
    /// <item><c>LateralHeaderDrawer.PurgeUnreferenced</c>, meant to run «on the COMMITTED drawing», only collects its candidates
    /// (<see cref="TakePurge"/>); the command purges them once after the outer commit, in the same command (one «U»).</item>
    /// </list>
    /// I-76 (46 racks took minutes): what every rack repeated is done once for the set, and only while it is active:
    /// <list type="bullet">
    /// <item>The redraws do not regenerate the drawing: the command does it once, after it leaves the scope.</item>
    /// <item><c>RackCommandSupport.FindRackBlocks</c> scans the whole drawing once per pass and then reads again only the definitions of
    /// the rack (<see cref="ViewsOf"/>): no draft of the set inserts a view, so a rack never gains a definition inside a pass.</item>
    /// <item><c>LateralHeaderDrawer</c> configures a dynamic piece once and copies it for the pieces that are equal
    /// (<see cref="TryGetConfigured"/>).</item>
    /// </list>
    /// </summary>
    internal static class RackUpdateAllScope
    {
        private static readonly HashSet<string> Pending = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static readonly HashSet<string> DraftPendingKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static readonly HashSet<string> DraftMissingKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static readonly HashSet<ObjectId> Purge = new HashSet<ObjectId>();
        private static readonly Dictionary<string, ObjectId> ConfiguredPieces = new Dictionary<string, ObjectId>(StringComparer.Ordinal);
        private static Dictionary<string, List<ObjectId>> _viewsByRack;
        private static bool _reusingPieces;

        /// <summary>The outer transaction of «Actualizar todo» is open.</summary>
        internal static bool IsActive { get; private set; }

        internal static void Enter()
        {
            IsActive = true;
            ClearPass();
        }

        /// <summary>Leaves the scope; what it collected is forgotten. Always called when the command ends.</summary>
        internal static void Exit()
        {
            IsActive = false;
            ClearPass();
        }

        /// <summary>A pass of the set was discarded (rollback): what it observed and collected belongs to nothing now.</summary>
        internal static void ClearPass()
        {
            Pending.Clear();
            DraftPendingKeys.Clear();
            DraftMissingKeys.Clear();
            Purge.Clear();
            ConfiguredPieces.Clear();
            _viewsByRack = null;
        }

        /// <summary>
        /// The definitions of the views of a rack, in the order of the block table, from the one scan of the pass; null when the scope is not
        /// active or that scan did not see the rack (then the caller scans, as always). Only WHERE the views are is remembered: what they
        /// carry is always read from the drawing.
        /// </summary>
        internal static IReadOnlyList<ObjectId> ViewsOf(string rackId, Func<IEnumerable<RackEnvelopeScan>> scan)
        {
            if (!IsActive || string.IsNullOrEmpty(rackId)) return null;
            if (_viewsByRack == null)
            {
                var views = new Dictionary<string, List<ObjectId>>(StringComparer.OrdinalIgnoreCase);
                foreach (var envelope in scan())
                {
                    if (string.IsNullOrEmpty(envelope.Embed?.Id)) continue;
                    if (!views.TryGetValue(envelope.Embed.Id, out var ids)) views[envelope.Embed.Id] = ids = new List<ObjectId>();
                    ids.Add(envelope.DefinitionId);
                }

                _viewsByRack = views;
            }

            return _viewsByRack.TryGetValue(rackId, out var found) ? found : null;
        }

        /// <summary>
        /// I-79 (Lote 7) and I-78 (Lote 5): the drawer reuses its configured pieces, inside «Actualizar todo» or inside <see cref="ReusePieces"/>.
        /// </summary>
        internal static bool RemembersPieces => IsActive || _reusingPieces;

        /// <summary>
        /// I-79 (Lote 7) and I-78 (Lote 5): one insertion or update that draws many views in ONE transaction (a picking tower: a dozen views, hundreds of equal
        /// rollers and beams) reuses its configured pieces as «Actualizar todo» does, and nothing else of this scope: the library, the purge
        /// and the regen work as always. It ends when it is disposed, after that transaction.
        /// </summary>
        internal static IDisposable ReusePieces() => new PieceReuse();

        private sealed class PieceReuse : IDisposable
        {
            private readonly bool _outer = RemembersPieces; // already inside one: it stays as it was

            internal PieceReuse()
            {
                if (_outer) return;
                ConfiguredPieces.Clear();
                _reusingPieces = true;
            }

            public void Dispose()
            {
                if (_outer) return;
                _reusingPieces = false;
                ConfiguredPieces.Clear();
            }
        }

        /// <summary>A piece of this pass that is already configured with <paramref name="key"/> (<c>ConfiguredPieceKey</c>).</summary>
        internal static bool TryGetConfigured(string key, out ObjectId pieceId)
        {
            pieceId = ObjectId.Null;
            return RemembersPieces && key != null && ConfiguredPieces.TryGetValue(key, out pieceId) && !pieceId.IsNull && !pieceId.IsErased;
        }

        internal static void RememberConfigured(string key, ObjectId pieceId)
        {
            if (RemembersPieces && key != null) ConfiguredPieces[key] = pieceId;
        }

        /// <summary>The write of the next draft starts: its own observations start empty.</summary>
        internal static void BeginDraft()
        {
            DraftPendingKeys.Clear();
            DraftMissingKeys.Clear();
        }

        /// <summary>What the importer found while the scope is active: <paramref name="toImport"/> the library has, <paramref name="missing"/> it does not.</summary>
        internal static void Observed(IEnumerable<string> toImport, IEnumerable<string> missing)
        {
            foreach (var key in toImport ?? Array.Empty<string>())
            {
                Pending.Add(key);
                DraftPendingKeys.Add(key);
            }

            foreach (var key in missing ?? Array.Empty<string>()) DraftMissingKeys.Add(key);
        }

        /// <summary>The blocks of the library the pass needs and the drawing does not have yet.</summary>
        internal static IReadOnlyCollection<string> PendingImports => new List<string>(Pending);

        /// <summary>The blocks of the library the current draft needs and the drawing does not have yet.</summary>
        internal static IReadOnlyCollection<string> DraftPending => new List<string>(DraftPendingKeys);

        /// <summary>The blocks the current draft needs that neither the drawing nor the library has: its pieces are left out, as in its «Actualizar».</summary>
        internal static IReadOnlyCollection<string> DraftMissing => new List<string>(DraftMissingKeys);

        /// <summary>The purge a helper asked for, deferred to after the outer commit.</summary>
        internal static void DeferPurge(IEnumerable<ObjectId> candidates)
        {
            if (candidates == null) return;
            foreach (var id in candidates) Purge.Add(id);
        }

        /// <summary>Takes the deferred purge (and forgets it).</summary>
        internal static IReadOnlyCollection<ObjectId> TakePurge()
        {
            var ids = new List<ObjectId>(Purge);
            Purge.Clear();
            return ids;
        }
    }
}
