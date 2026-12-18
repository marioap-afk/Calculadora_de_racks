using System.Collections.Generic;
using System.Linq;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.VentanaRackCad;
using RackCad.Plugin.Drawing;
using RackCad.Plugin.Drawing.PickTower;
using RackCad.Plugin.Systems.Shared;

namespace RackCad.Plugin
{
    /// <summary>The picking towers of a plan of variables (I-79 Lote 8, ADR-0078), in a file of their own.</summary>
    internal static partial class ProjectVariableMutationExecutor
    {
        /// <summary>
        /// PREPARE for a picking tower of the plan: each of its views, with the tower the plan gives it, as its «Actualizar» redraws them
        /// (<see cref="PickTowerEditRules.PlanUpdate(string, RackCad.Domain.Systems.PickTower.PickTowerRack, IReadOnlyList{RackEmbedDocument})"/>); the view of a
        /// level or a front that is gone leaves with it. The blocks of its pieces come into the drawing here, before the transaction; nothing of the tower
        /// is written. It answers why the plan cannot be executed, or null.
        /// </summary>
        private static string PreparePickTower(Document document, LinkedRackMutation rack, RackCatalog catalog, List<PreparedDestination> prepared, List<ObjectId> erasing)
        {
            var views = RackCommandSupport.FindRackBlocks(document, rack.RackId);
            var present = views.Select(found => found.BlockId.Handle.ToString()).ToList();
            var binding = MutationDestinationBinding.Bind(rack.RackId, rack.Destinations, present);
            if (!binding.IsBound) return binding.Error;

            var plan = PickTowerEditRules.PlanUpdate(rack.RackId, rack.Output.PickTower with { Name = rack.Name }, views.Select(view => view.Embed).ToList());
            if (!plan.CanWrite) return plan.Reason;

            var built = PickTowerUpdateService.Build(plan, catalog);
            PickTowerMaterializer.EnsureBlocks(document.Database, built.Values);
            foreach (var update in plan.Views)
            {
                var (blockId, embed) = views[update.Index];
                if (update.Erases)
                {
                    erasing.Add(blockId);
                    continue;
                }

                prepared.Add(new PreparedDestination(null, (Database database, Transaction transaction, PreparedViewRedraw _, out IReadOnlyCollection<ObjectId> stale) =>
                    PickTowerUpdateService.WriteView(database, transaction, rack.RackId, plan, update, blockId, embed, built, out stale)));
            }

            return null;
        }
    }
}
