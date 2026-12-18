using System.Collections.Generic;
using System.Linq;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.PickTower;
using RackCad.Application.VentanaRackCad;
using RackCad.Plugin.Systems.Shared;

namespace RackCad.Plugin.Drawing.PickTower
{
    /// <summary>
    /// I-79 (Lote 5, decision D-38): the drawing half of «Actualizar» of a tower. It writes the plan that
    /// <see cref="PickTowerEditRules.PlanUpdate"/> made from the views of the drawing: each view redrawn in its own block (its references keep
    /// their place), with the design and the name of the plan and an envelope composed over the one it had (its custom properties stay); a
    /// view the plan erases goes away with its references. The blocks of the pieces come in first, outside the transaction, as on insertion;
    /// everything else in ONE transaction, so one «U» undoes it, and one regen. Inside «Actualizar todo» (Lote 8) that transaction nests in the one of
    /// the set, and the blocks of the library, the purge and the regen are the ones of <see cref="RackUpdateAllScope"/>.
    /// </summary>
    internal static class PickTowerUpdateService
    {
        /// <summary>The views of the plan. Two blocks of the drawing may show the same one (the block copied by hand): it is built once.</summary>
        internal static IReadOnlyDictionary<PickTowerViewKey, PickTowerView> Build(PickTowerUpdatePlan plan, RackCatalog catalog)
        {
            var plans = new PickTowerPlans(plan.Rack, catalog);
            return plan.Views.Where(update => !update.Erases).Select(update => update.Key.Value).Distinct().ToDictionary(key => key, key => PickTowerViews.Build(plans, key));
        }

        /// <summary>One view of the plan redrawn in its block, with its data, inside the transaction of the caller; what it no longer nests is purged after its commit.</summary>
        internal static LateralHeaderDrawOutcome WriteView(Database database, Transaction transaction, string rackId, PickTowerUpdatePlan plan, PickTowerViewUpdate update,
            ObjectId blockId, RackEmbedDocument embed, IReadOnlyDictionary<PickTowerViewKey, PickTowerView> views, out IReadOnlyCollection<ObjectId> stale)
        {
            var outcome = PickTowerMaterializer.RedefineBlock(database, transaction, blockId, views[update.Key.Value], out stale);
            RackBlockData.Write(transaction, blockId, PickTowerDesign.PayloadOf(plan.DesignJson, rackId, plan.Name, update.Key.Value, embed));
            return outcome;
        }

        /// <summary>Every view of the plan, redrawn or erased, inside the transaction of the caller; <paramref name="stale"/> is what to purge after its commit.</summary>
        internal static void WriteViews(Database database, Transaction transaction, string rackId, PickTowerUpdatePlan plan, IReadOnlyList<(ObjectId BlockId, RackEmbedDocument Embed)> blocks,
            IReadOnlyDictionary<PickTowerViewKey, PickTowerView> views, HashSet<ObjectId> stale, List<LateralHeaderDrawOutcome> outcomes)
        {
            foreach (var update in plan.Views)
            {
                var (blockId, embed) = blocks[update.Index];
                if (update.Erases)
                {
                    stale.UnionWith(PickTowerMaterializer.EraseView(transaction, blockId));
                    continue;
                }

                outcomes.Add(WriteView(database, transaction, rackId, plan, update, blockId, embed, views, out var old));
                stale.UnionWith(old);
            }
        }

        /// <summary>
        /// Writes the plan. What throws comes BEFORE the commit and leaves the drawing as it was (the blocks of pieces the library copied
        /// aside); after the commit only the regen may fail. The warning it returns says that, or the blocks the library lacks; null otherwise.
        /// </summary>
        internal static string Apply(Document document, string rackId, PickTowerUpdatePlan plan, IReadOnlyList<(ObjectId BlockId, RackEmbedDocument Embed)> blocks)
        {
            var catalog = LateralHeaderDrawService.LoadCatalog();
            var views = Build(plan, catalog);
            var stale = new HashSet<ObjectId>();
            var outcomes = new List<LateralHeaderDrawOutcome>();

            using (document.LockDocument())
            {
                PickTowerMaterializer.EnsureBlocks(document.Database, views.Values);

                using (RackUpdateAllScope.ReusePieces())
                using (var transaction = document.Database.TransactionManager.StartTransaction())
                {
                    WriteViews(document.Database, transaction, rackId, plan, blocks, views, stale, outcomes);
                    transaction.Commit();
                }

                SystemBlockWriter.PurgeAfterCommit(document.Database, stale);
                var missing = PickTowerMaterializer.MissingText(catalog, outcomes);
                try
                {
                    SystemBlockWriter.ApplyRegen(document, regen: true);
                    return missing;
                }
                catch (System.Exception ex)
                {
                    // The tower IS written; only the regen failed: REGEN shows it.
                    return "AutoCAD no regeneró el dibujo (" + ex.Message + "): usa REGEN para verla." + (missing == null ? string.Empty : " " + missing);
                }
            }
        }
    }
}
