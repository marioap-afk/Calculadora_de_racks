using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using RackCad.Application.Catalogs;
using RackCad.Application.Drawing;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.Shared;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.Shared;
using RackCad.Plugin.Drawing;
using RackCad.Plugin.Systems.Dynamic;
using RackCad.Plugin.Systems.Shared;

namespace RackCad.Plugin
{
    /// <summary>The Dinámicos of a plan of variables (I-74 Lote 15, ADR-0064), in a file of their own.</summary>
    internal static partial class ProjectVariableMutationExecutor
    {
        /// <summary>
        /// PREPARE for a Dinámico of the plan (I-74 Lote 15, ADR-0064): each of its views, with the design the plan gives it, as «Actualizar» of
        /// its editor redraws them (<see cref="RackDinamicoCommands.ApplyDynamicEdit"/>); the lateral of a post that is gone leaves with it.
        /// Nothing is written here. It answers why the plan cannot be executed, or null.
        /// </summary>
        private static string PrepareDynamic(
            Document document, LinkedRackMutation rack, RackCatalog catalog, List<PreparedDestination> prepared, List<ObjectId> erasing)
        {
            var views = RackCommandSupport.FindRackBlocks(document, rack.RackId);
            var present = new List<string>();
            foreach (var found in views) present.Add(found.BlockId.Handle.ToString());
            var binding = MutationDestinationBinding.Bind(rack.RackId, rack.Destinations, present);
            if (!binding.IsBound) return binding.Error;

            // Each view keeps what this version does not know of its own design (I-11).
            var sources = RackCommandSupport.PreflightInnerSources(views, RackSystemKind.PalletFlow, null);
            if (sources.Aborted) return sources.ErrorMessage;

            var database = document.Database;
            var system = new DynamicRackSystemResolver(catalog).Resolve(rack.Output.Dynamic).System;
            system.Name = rack.Name;
            var cortes = new DynamicSystemLateralBuilder().Cortes(system, catalog);
            var facts = new DynamicViewAvailabilityFacts(cortes.Select(item => item.PostIndex));
            var gone = new List<ObjectId>();
            foreach (var view in views)
            {
                string Payload(string kind, int section) => RackDinamicoCommands.BuildDynamicPayload(
                    rack.Output.Dynamic, rack.RackId, rack.Name, kind, section, view.Embed, sources.ResolvedByBlock[view.BlockId]);

                var decoded = RackCommandSupport.DecodeView(view.Embed);
                if (decoded.HasAddress && decoded.Address.Kind == DimensionViewKind.Planta)
                {
                    var planta = new DynamicPlantaDrawService();
                    prepared.Add(new PreparedDestination(
                        planta.PrepareRedraw(database, view.BlockId, system, Payload(RackEmbedDocument.ViewPlanta, -1)), planta.RedrawInTransaction));
                }
                else if (decoded.HasAddress && decoded.Address.Kind == DimensionViewKind.Frontal)
                {
                    var end = decoded.Address.Variant.FlowEnd == RackFlowEnd.Entrance ? DynamicRackEnd.Entrance : DynamicRackEnd.Exit;
                    var frontal = new DynamicFrontalDrawService();
                    prepared.Add(new PreparedDestination(
                        frontal.PrepareRedraw(database, view.BlockId, system, end, Payload(RackEmbedDocument.ViewFrontal, (int)end)), frontal.RedrawInTransaction));
                }
                else
                {
                    // A block of before the views (no View/Section) is the lateral of the first post, as the editor reads it.
                    var post = decoded.HasAddress && decoded.Address.Variant.Kind == RackViewVariantKind.Post
                        ? decoded.Address.Variant.Index
                        : Math.Max(0, view.Embed?.Section ?? -1);
                    if (RackViewAvailability.Evaluate(decoded, facts).Status != RackViewAvailabilityStatus.Available
                        || cortes.All(item => item.PostIndex != post))
                    {
                        gone.Add(view.BlockId);
                        continue;
                    }

                    var lateral = new DynamicSystemDrawService();
                    prepared.Add(new PreparedDestination(
                        lateral.PrepareRedraw(database, view.BlockId, system, Payload(RackEmbedDocument.ViewLateral, post), post), lateral.RedrawInTransaction));
                }
            }

            if (gone.Count > 0 && gone.Count == views.Count) return OnlyOrphans(rack.RackId, rack.Name);
            erasing.AddRange(gone);
            return null;
        }
    }
}
