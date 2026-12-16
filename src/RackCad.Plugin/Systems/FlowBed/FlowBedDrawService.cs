using System;
using System.Collections.Generic;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using RackCad.Application.Drawing;
using RackCad.Application.Systems.FlowBed;
using RackCad.Application.Systems.Shared;
using RackCad.Domain.Systems.FlowBed;
using RackCad.Plugin.Drawing;
using RackCad.Plugin.Systems.Shared;

namespace RackCad.Plugin.Systems.FlowBed
{
    /// <summary>
    /// AutoCAD-side orchestration for drawing one roller bed ("cama de rodamiento"): builds the pure lateral
    /// plan (rail + tope + rollers + brakes), turns it into a single block and lets the user drop it with the
    /// mouse. All pieces are loose instances, so it reuses the dynamic-system drawer. Geometry stays pure.
    /// </summary>
    public sealed class FlowBedDrawService
    {
        private readonly FlowBedLateralBuilder builder = new FlowBedLateralBuilder();
        private readonly LateralHeaderDrawer drawer = new LateralHeaderDrawer();

        public HeaderPlacementResult DrawAndPlace(Document document, FlowBedConfiguration config, string payloadJson = null, string rackName = null)
            => ViewBlockDraw.DrawAndPlace(
                document,
                config != null,
                "No hay cama para dibujar.",
                drawer,
                catalog => new HeaderRunPlan(new List<HeaderGroup>(), builder.Build(config, catalog)),
                () => BlockName(config, rackName),
                payloadJson);

        /// <summary>Redraw an existing bed's block DEFINITION in place; every copy updates on regen. The public
        /// signature keeps NO regen parameter (F3 does not add one); a bed is single-view, so it always regens
        /// once internally — passed to <see cref="ViewBlockDraw"/> as regen: true, the same as the prior default.</summary>
        public HeaderPlacementResult RedrawInPlace(Document document, ObjectId blockId, FlowBedConfiguration config, string payloadJson)
            => ViewBlockDraw.RedrawInPlace(
                document,
                blockId,
                config != null && !blockId.IsNull,
                "No hay cama para actualizar.",
                drawer,
                catalog => new HeaderRunPlan(new List<HeaderGroup>(), builder.Build(config, catalog)),
                payloadJson,
                regen: true);

        /// <summary>PREPARE of the redraw of the bed by a change of variables (I-74 Lote 20): nothing of the block is written here.</summary>
        internal PreparedViewRedraw PrepareRedraw(Database database, ObjectId blockId, FlowBedConfiguration config, string payloadJson)
            => ViewBlockDraw.PrepareRedraw(
                database,
                blockId,
                config != null && !blockId.IsNull,
                "No hay cama para actualizar.",
                drawer,
                catalog => new HeaderRunPlan(new List<HeaderGroup>(), builder.Build(config, catalog)),
                payloadJson);

        /// <summary>EXECUTE of the same redraw, inside the transaction of the caller.</summary>
        internal LateralHeaderDrawOutcome RedrawInTransaction(
            Database database, Transaction transaction, PreparedViewRedraw prepared, out IReadOnlyCollection<ObjectId> staleDefinitions)
            => ViewBlockDraw.RedrawInTransaction(database, transaction, prepared, out staleDefinitions);

        private static string BlockName(FlowBedConfiguration config, string rackName)
            => RackViewBaseName.Cama(config, rackName);
    }
}
