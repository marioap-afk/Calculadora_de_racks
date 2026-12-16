using System.Collections.Generic;
using System.Linq;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using RackCad.Application.Catalogs;
using RackCad.Application.Drawing;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.PushBack;
using RackCad.Application.Systems.Shared;
using RackCad.Domain.Systems.PushBack;
using RackCad.Domain.Systems.Shared;
using RackCad.Plugin.Drawing;
using RackCad.Plugin.Systems.PushBack;
using RackCad.Plugin.Systems.Shared;

namespace RackCad.Plugin
{
    /// <summary>The Push Backs of a plan of variables (I-74 Lote 17, ADR-0064), in a file of their own.</summary>
    internal static partial class ProjectVariableMutationExecutor
    {
        /// <summary>
        /// PREPARE for a Push Back of the plan (I-74 Lote 17, ADR-0064): each of its views, with the design the plan gives it, as «Actualizar» of
        /// its editor redraws them (<see cref="RackPushBackWindowDrawing.Apply"/>); the lateral of a post that is gone, and a cut of a side B that
        /// is gone, leave with it. Nothing is written here. It answers why the plan cannot be executed, or null.
        /// </summary>
        private static string PreparePushBack(
            Document document, LinkedRackMutation rack, RackCatalog catalog, List<PreparedDestination> prepared, List<ObjectId> erasing,
            List<(ObjectId BlockId, string Name)> renaming)
        {
            var views = RackCommandSupport.FindRackBlocks(document, rack.RackId);
            var present = new List<string>();
            foreach (var found in views) present.Add(found.BlockId.Handle.ToString());
            var binding = MutationDestinationBinding.Bind(rack.RackId, rack.Destinations, present);
            if (!binding.IsBound) return binding.Error;

            // Each view keeps what this version does not know of its own design (I-11).
            var sources = RackCommandSupport.PreflightInnerSources(views, RackSystemKind.PushBack, null);
            if (sources.Aborted) return sources.ErrorMessage;

            var database = document.Database;
            var system = new PushBackResolver(catalog).Resolve(rack.Output.PushBack);
            system.Name = rack.Name;
            var facts = new PushBackViewAvailabilityFacts(
                new PushBackSystemLateralBuilder().Cortes(system, catalog).Select(item => item.PostIndex), system.IsComposite);
            var gone = new List<ObjectId>();
            foreach (var view in views)
            {
                var decoded = RackCommandSupport.DecodeView(view.Embed);
                if (!decoded.HasAddress || decoded.SystemKind != RackSystemKind.PushBack)
                {
                    return "El rack " + rack.RackId + " tiene una vista ligada con un descriptor de vista inválido. No se modificó ningún bloque.";
                }

                if (RackViewAvailability.Evaluate(decoded, facts).Status != RackViewAvailabilityStatus.Available)
                {
                    gone.Add(view.BlockId);
                    continue;
                }

                string Payload(string kind, int section) => RackPushBackCommands.BuildPushBackPayload(
                    rack.Output.PushBack, rack.RackId, rack.Name, kind, section, view.Embed, sources.ResolvedByBlock[view.BlockId]);

                if (decoded.Address.Kind == DimensionViewKind.Planta)
                {
                    var planta = new PushBackPlantaDrawService();
                    prepared.Add(new PreparedDestination(
                        planta.PrepareRedraw(database, view.BlockId, system, Payload(RackEmbedDocument.ViewPlanta, -1)), planta.RedrawInTransaction));
                }
                else if (decoded.Address.Kind == DimensionViewKind.Frontal)
                {
                    var posterior = decoded.Address.Variant.PushBackEnd == RackPushBackEnd.Posterior;
                    var sideB = decoded.Address.Variant.PushBackSide == RackPushBackSide.B;
                    var frontal = new PushBackFrontalDrawService();
                    // I-42: the section is written back as it came (cut and side).
                    prepared.Add(new PreparedDestination(
                        frontal.PrepareRedraw(database, view.BlockId, system, posterior ? PushBackFrontalEnd.Posterior : PushBackFrontalEnd.EntradaSalida,
                            Payload(RackEmbedDocument.ViewFrontal, view.Embed.Section), sideB ? PushBackSide.B : PushBackSide.A),
                        frontal.RedrawInTransaction));
                    // Its name says the side only in a two-way rack, and a variable may make it one.
                    renaming.Add((view.BlockId, RackViewBaseName.LinkedPushBackCut(
                        rack.Name, posterior ? RackPushBackEnd.Posterior : RackPushBackEnd.EntradaSalida,
                        sideB ? RackPushBackSide.B : RackPushBackSide.A, system.IsComposite)));
                }
                else
                {
                    var post = decoded.Address.Variant.Index;
                    var lateral = new PushBackSystemDrawService();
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
