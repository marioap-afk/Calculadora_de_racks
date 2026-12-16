using System.Collections.Generic;
using Autodesk.AutoCAD.ApplicationServices;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.RackFrames;
using RackCad.Domain.Systems.Shared;
using RackCad.Plugin.Drawing;
using RackCad.Plugin.Systems.Shared;

namespace RackCad.Plugin
{
    /// <summary>The loose cabeceras of a plan of variables (I-74 Lote 20, ADR-0064), in a file of their own.</summary>
    internal static partial class ProjectVariableMutationExecutor
    {
        /// <summary>
        /// PREPARE for a loose cabecera of the plan (I-74 Lote 20, ADR-0064): its lateral and its planta, with the design the plan gives it, as
        /// «Actualizar» of its editor redraws them (<see cref="RackCabeceraCommands.ApplyCabeceraUpdate"/>). A structural one is resolved once and
        /// whole before any view is prepared. Nothing is written here. It answers why the plan cannot be executed, or null.
        /// </summary>
        private static string PrepareCabecera(Document document, LinkedRackMutation rack, RackCatalog catalog, List<PreparedDestination> prepared)
        {
            var views = RackCommandSupport.FindRackBlocks(document, rack.RackId);
            var present = new List<string>();
            foreach (var found in views) present.Add(found.BlockId.Handle.ToString());
            var binding = MutationDestinationBinding.Bind(rack.RackId, rack.Destinations, present);
            if (!binding.IsBound) return binding.Error;

            // Each view keeps what this version does not know of its own design (I-11).
            var sources = RackCommandSupport.PreflightInnerSources(views, RackSystemKind.Selective, null);
            if (sources.Aborted) return sources.ErrorMessage;

            var cabecera = rack.Output.Cabecera;
            StructuralCabeceraModel structural = null;
            if (StructuralCabeceraDraw.IsStructural(cabecera))
            {
                var resolution = StructuralCabeceraDraw.Resolve(cabecera, catalog);
                if (!resolution.IsResolved) return "Cabecera " + rack.Name + ": " + LooseCabecera.Reason(resolution.Reasons) + " No se modificó ningún bloque.";
                structural = resolution.Model;
            }

            foreach (var view in views)
            {
                var decoded = RackCommandSupport.DecodeView(view.Embed);
                if (!decoded.HasAddress || decoded.SystemKind != RackSystemKind.Selective)
                {
                    return "La cabecera " + rack.RackId + " tiene una vista que esta versión no puede leer. No se modificó ningún bloque.";
                }

                var isPlanta = RackCommandSupport.IsPlantaView(view.Embed);
                var payload = RackCabeceraCommands.BuildCabeceraPayload(cabecera, rack.RackId, rack.Name,
                    isPlanta ? RackEmbedDocument.ViewPlanta : RackEmbedDocument.ViewLateral, view.Embed, sources.ResolvedByBlock[view.BlockId]);
                if (isPlanta)
                {
                    var planta = new PlantaHeaderDrawService();
                    prepared.Add(new PreparedDestination(
                        structural != null ? planta.PrepareStructuralRedraw(document.Database, view.BlockId, structural, payload)
                            : planta.PrepareRedraw(document.Database, view.BlockId, cabecera, payload), planta.RedrawInTransaction));
                }
                else
                {
                    var lateral = new LateralHeaderDrawService();
                    prepared.Add(new PreparedDestination(
                        structural != null ? lateral.PrepareStructuralRedraw(document.Database, view.BlockId, structural, payload)
                            : lateral.PrepareRedraw(document.Database, view.BlockId, cabecera, payload), lateral.RedrawInTransaction));
                }
            }

            return null;
        }
    }
}
