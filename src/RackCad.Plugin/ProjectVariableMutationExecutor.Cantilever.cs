using System.Collections.Generic;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.StructuralSections;
using RackCad.Application.StructuralSections.Geometry;
using RackCad.Application.Systems.Cantilever;
using RackCad.Application.Systems.Shared;
using RackCad.Domain.Systems.Shared;
using RackCad.Plugin.Drawing;
using RackCad.Plugin.Drawing.Cantilever;
using RackCad.Plugin.Systems.Shared;

namespace RackCad.Plugin
{
    /// <summary>The Cantilevers of a plan of variables (I-74 Lote 20, ADR-0064), in a file of their own.</summary>
    internal static partial class ProjectVariableMutationExecutor
    {
        /// <summary>
        /// PREPARE for a Cantilever of the plan (I-74 Lote 20, ADR-0064): each of its views, with the design the plan gives it, as «Actualizar» of
        /// its editor redraws them (<see cref="RackCantileverCommands.ApplyCantileverEdit"/>); the lateral of a station that is gone leaves with it.
        /// Its views are curves of their own block, so there is nothing to bring into the drawing before the transaction. Nothing is written here.
        /// It answers why the plan cannot be executed, or null.
        /// </summary>
        private static string PrepareCantilever(Document document, LinkedRackMutation rack, List<PreparedDestination> prepared, List<ObjectId> erasing)
        {
            var views = RackCommandSupport.FindRackBlocks(document, rack.RackId);
            var present = new List<string>();
            foreach (var found in views) present.Add(found.BlockId.Handle.ToString());
            var binding = MutationDestinationBinding.Bind(rack.RackId, rack.Destinations, present);
            if (!binding.IsBound) return binding.Error;

            // Each view keeps what this version does not know of its own design (I-11).
            var sources = RackCommandSupport.PreflightInnerSources(views, RackSystemKind.Cantilever, null);
            if (sources.Aborted) return sources.ErrorMessage;

            var sections = StructuralSectionCatalogSource.TryLoad();
            if (!sections.Loaded) return sections.PageText;
            var design = rack.Output.Cantilever;
            var built = new CantileverLineEditorAssembler(sections.Catalog).Build(design);
            if (!built.IsValid)
            {
                return "La línea Cantilever " + rack.RackId + " no se resuelve con esos valores. No se modificó ningún bloque.";
            }

            var line = built.Line;
            var factory = new StructuralSectionGeometryFactory(sections.Catalog);
            var facts = new CantileverViewAvailabilityFacts(line.Stations.Count);
            var gone = new List<ObjectId>();
            foreach (var view in views)
            {
                var decoded = RackCommandSupport.DecodeView(view.Embed);
                if (!decoded.HasAddress || decoded.SystemKind != RackSystemKind.Cantilever)
                {
                    return "El rack " + rack.RackId + " tiene una vista ligada con un descriptor de vista inválido. No se modificó ningún bloque.";
                }

                if (RackViewAvailability.Evaluate(decoded, facts).Status != RackViewAvailabilityStatus.Available)
                {
                    gone.Add(view.BlockId);
                    continue;
                }

                var station = decoded.Address.Variant.Kind == RackViewVariantKind.Station ? decoded.Address.Variant.Index : 0;
                var kind = decoded.Address.Kind switch
                {
                    DimensionViewKind.Planta => CantileverViewKind.Planta,
                    DimensionViewKind.Lateral => CantileverViewKind.Lateral,
                    _ => CantileverViewKind.Frontal,
                };
                var plan = CantileverViewPlanBuilder.Build(line, kind, factory, station, design.PlantaVisibility);
                var payload = RackCantileverCommands.BuildCantileverPayload(
                    design, rack.RackId, rack.Name, view.Embed.View, view.Embed.Section, view.Embed, sources.ResolvedByBlock[view.BlockId]);
                var blockId = view.BlockId;
                prepared.Add(new PreparedDestination(null, (Database database, Transaction transaction, PreparedViewRedraw _, out IReadOnlyCollection<ObjectId> stale) =>
                {
                    stale = null;
                    CantileverViewMaterializer.RedefineBlock(database, transaction, blockId, plan);
                    RackBlockData.Write(transaction, blockId, payload);
                    return null;
                }));
            }

            if (gone.Count > 0 && gone.Count == views.Count) return OnlyOrphans(rack.RackId, rack.Name);
            erasing.AddRange(gone);
            return null;
        }
    }
}
