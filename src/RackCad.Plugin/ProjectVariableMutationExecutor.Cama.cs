using System.Collections.Generic;
using Autodesk.AutoCAD.ApplicationServices;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Domain.Systems.Shared;
using RackCad.Plugin.Systems.FlowBed;
using RackCad.Plugin.Systems.Shared;

namespace RackCad.Plugin
{
    /// <summary>The loose camas of a plan of variables (I-74 Lote 20, ADR-0064), in a file of their own.</summary>
    internal static partial class ProjectVariableMutationExecutor
    {
        /// <summary>
        /// PREPARE for a cama of the plan (I-74 Lote 20, ADR-0064): its one view, with the design the plan gives it, as «Actualizar» of its
        /// editor redraws it (<see cref="RackCamaCommands.ApplyCamaUpdate"/>). Nothing is written here. It answers why the plan cannot be
        /// executed, or null.
        /// </summary>
        private static string PrepareCama(Document document, LinkedRackMutation rack, List<PreparedDestination> prepared)
        {
            var views = RackCommandSupport.FindRackBlocks(document, rack.RackId);
            var present = new List<string>();
            foreach (var found in views) present.Add(found.BlockId.Handle.ToString());
            var binding = MutationDestinationBinding.Bind(rack.RackId, rack.Destinations, present);
            if (!binding.IsBound) return binding.Error;

            foreach (var view in views)
            {
                // The document of the bed, with what this version does not know of it (I-11).
                var source = new FlowBedConfigurationStore().DeserializeDocument(view.Embed?.Design);
                var decoded = RackCommandSupport.DecodeView(view.Embed);
                if (source == null || !decoded.HasAddress || decoded.SystemKind != RackSystemKind.Cama)
                {
                    return "La cama " + rack.RackId + " tiene una vista que esta versión no puede leer. No se modificó ningún bloque.";
                }

                var service = new FlowBedDrawService();
                var payload = RackCamaCommands.BuildCamaPayload(rack.Output.Cama, rack.RackId, rack.Name, view.Embed, source);
                prepared.Add(new PreparedDestination(service.PrepareRedraw(document.Database, view.BlockId, rack.Output.Cama, payload), service.RedrawInTransaction));
            }

            return null;
        }
    }
}
