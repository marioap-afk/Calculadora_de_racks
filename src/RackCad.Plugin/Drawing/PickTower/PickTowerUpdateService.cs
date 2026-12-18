using System.Collections.Generic;
using System.Linq;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.PickTower;
using RackCad.Application.VentanaRackCad;
using RackCad.Plugin.Systems.Shared;

namespace RackCad.Plugin.Drawing.PickTower
{
    /// <summary>
    /// I-79 (Lote 5, decision D-38): the drawing half of «Actualizar en el dibujo» of a tower. It writes the plan that
    /// <see cref="PickTowerEditRules.PlanUpdate"/> made from the views of the drawing: each view redrawn in its own block (its references keep
    /// their place), with the design and the name of the plan and an envelope composed over the one it had (its custom properties stay); a
    /// view the plan erases goes away with its references. The blocks of the pieces come in first, outside the transaction, as on insertion;
    /// everything else in ONE transaction, so one «U» undoes it, and one regen.
    /// </summary>
    internal static class PickTowerUpdateService
    {
        /// <summary>
        /// Writes the plan. What throws comes BEFORE the commit and leaves the drawing as it was (the blocks of pieces the library copied
        /// aside); after the commit only the regen may fail, and the warning it returns says so (null when nothing failed).
        /// </summary>
        internal static string Apply(Document document, string rackId, PickTowerUpdatePlan plan, IReadOnlyList<(ObjectId BlockId, RackEmbedDocument Embed)> views)
        {
            using (document.LockDocument())
            {
                BlockLibraryImporter.EnsureBlocks(document.Database, PickTowerMaterializer.PieceBlockNames(plan.Views.Select(view => view.Schematic)));

                using (var transaction = document.Database.TransactionManager.StartTransaction())
                {
                    foreach (var update in plan.Views)
                    {
                        var (blockId, embed) = views[update.Index];
                        if (update.Erases)
                        {
                            PickTowerMaterializer.EraseView(transaction, blockId);
                            continue;
                        }

                        PickTowerMaterializer.RedefineBlock(document.Database, transaction, blockId, update.Schematic);
                        RackBlockData.Write(transaction, blockId, PickTowerDesign.PayloadOf(plan.DesignJson, rackId, plan.Name, update.Schematic, embed));
                    }

                    transaction.Commit();
                }

                try
                {
                    SystemBlockWriter.ApplyRegen(document, regen: true);
                    return null;
                }
                catch (System.Exception ex)
                {
                    // The tower IS written; only the regen failed: REGEN shows it.
                    return "AutoCAD no regeneró el dibujo (" + ex.Message + "): usa REGEN para verla.";
                }
            }
        }
    }
}
